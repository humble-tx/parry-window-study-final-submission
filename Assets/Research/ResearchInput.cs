// Research-mode addition (not part of the original game *Finding*).
// High-resolution clock and a background keyboard/mouse poller for the parry study.
//
// Why: Unity's legacy Input API only reports a press once per rendered frame, so the
// time of a press is known only to the nearest frame. This poller reads the physical
// key state roughly every millisecond on a background thread and stamps each change
// with a Stopwatch time, so press offsets in the log are accurate to about 1-2 ms.
// Windows only; on other platforms the controller falls back to frame-based input.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

public static class ResearchClock
{
	static readonly long origin = Stopwatch.GetTimestamp();
	static readonly double secondsPerTick = 1.0 / Stopwatch.Frequency;

#if UNITY_WEBGL && !UNITY_EDITOR
	// v9 (web): the browser's own clock, the one that stamps key events (see ResearchWeb.jslib)
	[DllImport("__Internal")]
	static extern double ResearchPerfNow();
	static readonly double webOrigin = ResearchPerfNow();

	/// <summary>Seconds since the clock was first used (browser performance.now).</summary>
	public static double Now => (ResearchPerfNow() - webOrigin) * 0.001;
	public static double FromPerfMs(double ms) { return (ms - webOrigin) * 0.001; }
#else
	/// <summary>Seconds since the clock was first used (high resolution, thread safe).</summary>
	public static double Now => (Stopwatch.GetTimestamp() - origin) * secondsPerTick;
	public static double FromPerfMs(double ms) { return ms * 0.001; }
#endif

	public static bool IsHighResolution => Stopwatch.IsHighResolution;
}

public enum ResearchKey
{
	Guard,
	Attack
}

public struct ResearchKeyEvent
{
	public ResearchKey key;
	public bool down;
	public double time;
	public string source;
}

public sealed class RawInputPoller : IDisposable
{
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
	[DllImport("user32.dll")]
	static extern short GetAsyncKeyState(int vKey);

	[DllImport("user32.dll")]
	static extern int GetSystemMetrics(int nIndex);

	[DllImport("winmm.dll")]
	static extern uint timeBeginPeriod(uint uPeriod);

	[DllImport("winmm.dll")]
	static extern uint timeEndPeriod(uint uPeriod);
#else
	// v9 (web): no raw polling; the controller falls back to frame input (Unity's Input)
	static short GetAsyncKeyState(int vKey) { return 0; }
	static int GetSystemMetrics(int nIndex) { return 0; }
	static uint timeBeginPeriod(uint uPeriod) { return 1; }
	static uint timeEndPeriod(uint uPeriod) { return 1; }
#endif

	const int VK_LBUTTON = 0x01;
	const int VK_RBUTTON = 0x02;
	const int VK_SPACE = 0x20;
	const int SM_SWAPBUTTON = 23;

	// v8: keys the menus need. Read from the physical key state, so an open Chinese input method (which
	// swallows Enter and digits before Unity sees them) cannot hide them. Each press leaves a time stamp.
	public static readonly int[] EdgeKeys =
	{
		0x0D, 0x1B, 0x08, 0x09, 0x53, 0x43, 0x54,
		0x31, 0x32, 0x33, 0x34, 0x35, 0x61, 0x62, 0x63, 0x64, 0x65
	};
	readonly long[] edgeStamp = new long[256];
	readonly bool[] edgePrev = new bool[256];

	/// <summary>True once per physical press of vk, if the press is less than a quarter second old.</summary>
	public bool ConsumeEdge(int vk)
	{
		long stamp = Interlocked.Exchange(ref edgeStamp[vk & 255], 0);
		return stamp != 0 && (long)(ResearchClock.Now * 1000000.0) - stamp < 250000;
	}

	readonly object gate = new object();
	readonly Queue<ResearchKeyEvent> queue = new Queue<ResearchKeyEvent>();
	Thread thread;
	volatile bool running;
	bool periodRaised;
	int mouseVk = VK_LBUTTON;

	/// <summary>Set from the main thread; presses are dropped while the game window is not focused.</summary>
	public volatile bool acceptInput = true;

	long pollCount;
	long maxGapMicro;
	double startTime;

	public bool Active { get; private set; }

	public double MeanPollIntervalMs
	{
		get
		{
			long n = Interlocked.Read(ref pollCount);
			return n > 1 ? (ResearchClock.Now - startTime) * 1000.0 / n : double.NaN;
		}
	}

	public double MaxPollGapMs => Interlocked.Read(ref maxGapMicro) / 1000.0;

	public bool Start()
	{
#if !(UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN)
		Active = false;
		return false;
#endif
#pragma warning disable 0162
		try
		{
			mouseVk = GetSystemMetrics(SM_SWAPBUTTON) != 0 ? VK_RBUTTON : VK_LBUTTON;
			periodRaised = timeBeginPeriod(1) == 0;
			running = true;
			startTime = ResearchClock.Now;
			thread = new Thread(Loop)
			{
				IsBackground = true,
				Priority = ThreadPriority.AboveNormal,
				Name = "ParryRawInput"
			};
			thread.Start();
			Active = true;
		}
		catch (Exception e)
		{
			UnityEngine.Debug.LogWarning("Raw input poller unavailable, falling back to frame input: " + e.Message);
			running = false;
			Active = false;
		}
		return Active;
#pragma warning restore 0162
	}

	/// <summary>Physical key state right now (Windows), independent of an input method.</summary>
	public static bool IsKeyHeld(int vk)
	{
		try
		{
			return (GetAsyncKeyState(vk) & 0x8000) != 0;
		}
		catch (Exception)
		{
			return false;
		}
	}

	static bool IsDown(int vk)
	{
		return (GetAsyncKeyState(vk) & 0x8000) != 0;
	}

	void Loop()
	{
		bool guardPrev = IsDown(VK_SPACE);
		bool attackPrev = IsDown(mouseVk);
		double last = ResearchClock.Now;
		while (running)
		{
			double t = ResearchClock.Now;
			bool g = IsDown(VK_SPACE);
			bool a = IsDown(mouseVk);
			if (acceptInput)
			{
				foreach (int vk in EdgeKeys)
				{
					bool d = IsDown(vk);
					if (d && !edgePrev[vk])
					{
						Interlocked.Exchange(ref edgeStamp[vk], (long)(t * 1000000.0) + 1);
					}
					edgePrev[vk] = d;
				}
			}
			if (g != guardPrev)
			{
				guardPrev = g;
				Push(ResearchKey.Guard, g, t);
			}
			if (a != attackPrev)
			{
				attackPrev = a;
				Push(ResearchKey.Attack, a, t);
			}
			long gap = (long)((t - last) * 1000000.0);
			if (gap > Interlocked.Read(ref maxGapMicro))
			{
				Interlocked.Exchange(ref maxGapMicro, gap);
			}
			last = t;
			Interlocked.Increment(ref pollCount);
			Thread.Sleep(1);
		}
	}

	void Push(ResearchKey key, bool down, double t)
	{
		if (!acceptInput)
		{
			return;
		}
		lock (gate)
		{
			queue.Enqueue(new ResearchKeyEvent { key = key, down = down, time = t, source = "raw" });
		}
	}

	public void Drain(List<ResearchKeyEvent> into)
	{
		lock (gate)
		{
			while (queue.Count > 0)
			{
				into.Add(queue.Dequeue());
			}
		}
	}

	public void ResetStats()
	{
		Interlocked.Exchange(ref pollCount, 0);
		Interlocked.Exchange(ref maxGapMicro, 0);
		startTime = ResearchClock.Now;
	}

	public void Dispose()
	{
		running = false;
		if (thread != null)
		{
			thread.Join(200);
			thread = null;
		}
		if (periodRaised)
		{
			timeEndPeriod(1);
			periodRaised = false;
		}
		Active = false;
	}
}
