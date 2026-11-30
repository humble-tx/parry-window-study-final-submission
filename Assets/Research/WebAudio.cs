// Research-mode addition (v9, web build; not part of the original game Sword Zen).
//
// The browser build cannot run Wwise (its engine is a native Windows library), so on WebGL the calls that the game and the
// research code make to Wwise by event name are answered here with the same recordings the events contain: every
// event plays one of its sound files, picked at random like the original random containers. Looping ambience
// events loop until their Stop_ event. Music, switches and RTPCs are not reproduced.

using System.Collections.Generic;
using UnityEngine;

public class WebAudio : MonoBehaviour
{
	class Entry
	{
		public string[] ids;
		public bool loop;
	}

	static WebAudio instance;
	static Dictionary<string, Entry> map;
	static readonly Dictionary<uint, string> byId = new Dictionary<uint, string>();
	// Loudness evened out (v9.3): each recording is turned down to a common level (louder ones only, from webaudio_gain.txt,
	// made by measuring the recordings), and everything is a little below full volume so that nothing startles the player.
	static readonly Dictionary<string, float> gains = new Dictionary<string, float>();
	const float MasterVolume = 1.0f; // v9.9 (0.6 in v9.3 to v9.8 was too low overall)
	readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
	readonly Dictionary<uint, AudioSource> playing = new Dictionary<uint, AudioSource>();
	readonly Dictionary<string, List<uint>> loops = new Dictionary<string, List<uint>>();
	readonly List<AudioSource> pool = new List<AudioSource>();
	uint nextId = 1000;
	public static int posted, missing;

	static void Ensure()
	{
		if (instance != null)
		{
			return;
		}
		var go = new GameObject("WebAudio");
		DontDestroyOnLoad(go);
		instance = go.AddComponent<WebAudio>();
		map = new Dictionary<string, Entry>();
		var tg = Resources.Load<TextAsset>("webaudio_gain");
		if (tg != null)
		{
			foreach (string line in tg.text.Split('\n'))
			{
				string[] gp = line.Trim().Split('\t');
				float gv;
				if (gp.Length == 2 && float.TryParse(gp[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out gv))
				{
					gains[gp[0]] = gv;
				}
			}
		}
		var ta = Resources.Load<TextAsset>("webaudio_map");
		if (ta == null)
		{
			return;
		}
		foreach (string line in ta.text.Split('\n'))
		{
			string[] parts = line.Trim().Split('\t');
			if (parts.Length >= 3 && parts[0].Length > 0)
			{
				map[parts[0]] = new Entry { loop = parts[1] == "loop", ids = parts[2].Split(',') };
				uint eid;
				if (parts.Length >= 4 && uint.TryParse(parts[3], out eid))
				{
					byId[eid] = parts[0];
				}
			}
		}
	}

	AudioSource FreeSource()
	{
		foreach (var s in pool)
		{
			if (!s.isPlaying)
			{
				return s;
			}
		}
		var go = new GameObject("WebAudioSource" + pool.Count);
		go.transform.SetParent(transform, false);
		var a = go.AddComponent<AudioSource>();
		a.playOnAwake = false;
		a.spatialBlend = 0f;
		pool.Add(a);
		return a;
	}

	AudioClip Clip(string id)
	{
		AudioClip c;
		if (!clips.TryGetValue(id, out c))
		{
			c = Resources.Load<AudioClip>("WebAudio/" + id);
			clips[id] = c;
		}
		return c;
	}

	/// <summary>Events posted by their numeric id (the original game does this through its AK.Wwise.Event fields).</summary>
	public static uint Post(uint eventId)
	{
		Ensure();
		string name;
		return byId.TryGetValue(eventId, out name) ? Post(name) : 0u;
	}

	public static uint Post(string eventName)
	{
		Ensure();
		posted++;
		if (eventName.StartsWith("Stop_"))
		{
			instance.StopLoops("Play_" + eventName.Substring(5));
			return 0;
		}
		Entry e;
		if (!map.TryGetValue(eventName, out e) || e.ids.Length == 0)
		{
			missing++;
			Debug.Log("[WebAudio] no recording for event " + eventName);
			return 0;
		}
		string clipId = e.ids[Random.Range(0, e.ids.Length)];
		var clip = instance.Clip(clipId);
		if (clip == null)
		{
			missing++;
			Debug.Log("[WebAudio] clip " + clipId + " of " + eventName + " could not be loaded");
			return 0;
		}
		var src = instance.FreeSource();
		src.Stop();
		src.clip = clip;
		src.loop = e.loop;
		float g;
		src.volume = MasterVolume * (gains.TryGetValue(clipId, out g) ? g : 1f);
		src.time = 0f;
		src.Play();
		if (posted <= 80)
		{
			Debug.Log("[WebAudio] " + eventName + " -> " + clipId + " " + clip.length.ToString("0.0") + "s vol " + src.volume.ToString("0.00") + " state " + clip.loadState);
		}
		uint id = instance.nextId++;
		instance.playing[id] = src;
		if (e.loop)
		{
			List<uint> l;
			if (!instance.loops.TryGetValue(eventName, out l))
			{
				instance.loops[eventName] = l = new List<uint>();
			}
			l.Add(id);
		}
		return id;
	}

	void StopLoops(string playEvent)
	{
		List<uint> l;
		if (loops.TryGetValue(playEvent, out l))
		{
			foreach (uint id in l)
			{
				AudioSource s;
				if (playing.TryGetValue(id, out s) && s != null)
				{
					s.Stop();
				}
			}
			l.Clear();
		}
	}

	public static void Seek(uint id, int ms)
	{
		AudioSource s;
		if (instance != null && instance.playing.TryGetValue(id, out s) && s != null && s.clip != null)
		{
			s.time = Mathf.Clamp(ms / 1000f, 0f, Mathf.Max(0f, s.clip.length - 0.02f));
		}
	}

	public static void Stop(uint id)
	{
		AudioSource s;
		if (instance != null && instance.playing.TryGetValue(id, out s) && s != null)
		{
			s.Stop();
		}
	}
}
