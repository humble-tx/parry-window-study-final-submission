// Research-mode addition (v9, web build; not part of the original game Sword Zen).
// In the browser the session files live in a virtual folder; this turns them into one text file the participant saves.
// Key presses are stamped by the browser at the moment they happen (not at the next frame) and handed over here.

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

public partial class ParryResearchController
{
#if UNITY_WEBGL && !UNITY_EDITOR
	[DllImport("__Internal")]
	static extern void ResearchDownload(string name, string text);

	[DllImport("__Internal")]
	static extern string ResearchDeviceInfo();

	[DllImport("__Internal")]
	static extern void ResearchInputInit();

	[DllImport("__Internal")]
	static extern string ResearchInputPoll();

	[DllImport("__Internal")]
	static extern string ResearchUploadUrl();

	[DllImport("__Internal")]
	static extern void ResearchUploadStart(string url, string name, string text);

	[DllImport("__Internal")]
	static extern int ResearchUploadState();

	[DllImport("__Internal")]
	static extern string ResearchUploadMessage();

	[DllImport("__Internal")]
	static extern string ResearchQueryParam(string name);

	[DllImport("__Internal")]
	static extern int ResearchStudyConfig();

	[DllImport("__Internal")]
	static extern string ResearchStoreGet(string key);

	[DllImport("__Internal")]
	static extern void ResearchStoreSet(string key, string value);

	[DllImport("__Internal")]
	static extern void ResearchHttpGetStart(string url);

	[DllImport("__Internal")]
	static extern int ResearchHttpState();

	[DllImport("__Internal")]
	static extern string ResearchHttpBody();

	static string UploadUrl()
	{
		return ResearchUploadUrl();
	}

	static string DeviceInfo()
	{
		return ResearchDeviceInfo();
	}

	bool webInputReady;

	/// <summary>Moves the key events the browser has stamped since the last frame into the list. Always true in the browser build.</summary>
	bool DrainWebInput(List<ResearchKeyEvent> into)
	{
		if (!webInputReady)
		{
			ResearchInputInit();
			webInputReady = true;
		}
		PollUpload();
		PollStudyLookup();
		string s = ResearchInputPoll();
		if (string.IsNullOrEmpty(s) || !Application.isFocused)
		{
			return true;
		}
		foreach (string item in s.Split(';'))
		{
			string[] f = item.Split(',');
			double ms;
			if (f.Length == 3 && double.TryParse(f[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out ms))
			{
				into.Add(new ResearchKeyEvent
				{
					key = f[0] == "0" ? ResearchKey.Guard : ResearchKey.Attack,
					down = f[1] == "1",
					time = ResearchClock.FromPerfMs(ms),
					source = "web"
				});
			}
		}
		return true;
	}
#else
	static void ResearchDownload(string name, string text)
	{
		Debug.Log("download " + name + " (" + text.Length + " chars)");
	}

	static string UploadUrl()
	{
		return "";
	}

	static string ResearchQueryParam(string name)
	{
		return "";
	}

	static int ResearchStudyConfig()
	{
		return 0;
	}

	static string ResearchStoreGet(string key)
	{
		return "";
	}

	static void ResearchStoreSet(string key, string value)
	{
	}

	static void ResearchHttpGetStart(string url)
	{
	}

	static int ResearchHttpState()
	{
		return -1;
	}

	static string ResearchHttpBody()
	{
		return "";
	}

	static void ResearchUploadStart(string url, string name, string text)
	{
	}

	static int ResearchUploadState()
	{
		return -1;
	}

	static string ResearchUploadMessage()
	{
		return "";
	}

	static string DeviceInfo()
	{
		return SystemInfo.operatingSystem;
	}

	bool DrainWebInput(List<ResearchKeyEvent> into)
	{
		return false;
	}
#endif

	// v10.0: automatic saving. When the page was given the address of the researcher's receiving script (config.js), the whole
	// session text is sent after every round or quit (event block_end) and again when the next one ends; the receiving
	// script keeps one file per session, so sending again only updates it. The player sees one line. Without an address
	// nothing is sent and the player saves the data with D as before.
	string uploadUrl;
	bool uploadChecked, uploadDue, uploadRunning;
	int uploadRows = -1;
	double uploadLastTry = -1000, uploadStartedAt, uploadGap = 5.0;
	string uploadNote = "";
	int uploadFails;
	const double UploadWatchdogSeconds = 35.0; // the page gives up after 25 s; this is a second net

	void MarkUploadDue(string evt)
	{
		// the ratings are typed after block_end, so they need their own trigger (v10.1; v10.0 left the last round's ratings out)
		if (evt == "block_end" || evt == "ratings")
		{
			uploadDue = true;
			if (!string.IsNullOrEmpty(uploadUrl) && !checkMode)
			{
				// v20.1: the line on the screen must not say "saved" while newer data are still waiting
				uploadNote = "資料保存中…  Saving your data…";
			}
		}
	}

	const string UploadFailedNote = "資料沒能自動保存，請按 D 下載並傳給研究者\nData was not saved automatically: press D and send the file to the researcher";

	void PollUpload()
	{
		if (log == null)
		{
			return;
		}
		if (!uploadChecked)
		{
			uploadChecked = true;
			uploadUrl = UploadUrl();
		}
		if (string.IsNullOrEmpty(uploadUrl) || checkMode)
		{
			return;
		}
		double now = ResearchClock.Now;
		if (uploadRunning)
		{
			int st = ResearchUploadState();
			if (st == 0 && now - uploadStartedAt < UploadWatchdogSeconds)
			{
				return;
			}
			uploadRunning = false;
			if (st == 1)
			{
				uploadNote = uploadDue ? "資料保存中…  Saving your data…" : "資料已自動保存  Data saved";
				uploadFails = 0;
				uploadGap = 5.0;
				LogEvent(now, "upload", "ok;attacks=" + uploadRows);
			}
			else
			{
				uploadFails++;
				uploadNote = UploadFailedNote;
				uploadDue = true; // v20.1: tried again by itself, not only after the next round
				uploadGap = Math.Min(60.0, 15.0 * uploadFails);
				string why = st == 0 ? "no answer" : ResearchUploadMessage();
				LogEvent(now, "upload", "failed;" + why.Replace(',', ' ').Replace('\n', ' ') + ";tries=" + uploadFails);
				Debug.LogWarning("[upload] " + why);
			}
			return;
		}
		if (uploadDue && now - uploadLastTry > uploadGap && phase != Phase.Running)
		{
			uploadDue = false;
			uploadLastTry = now;
			uploadStartedAt = now;
			uploadRows = log.PlayAttackRows;
			string text = "=== device ===\n" + DeviceInfo() + "\n" + log.ReadAll();
			string target = studyMode
				? AppendQuery(uploadUrl, "code=" + Uri.EscapeDataString(participantCode) + "&order=" + studyOrder + "&done=" + studyDone)
				: uploadUrl;
			ResearchUploadStart(target, System.IO.Path.GetFileName(log.Folder) + ".txt", text);
			uploadRunning = true;
		}
	}

	// v9.9: the player is told only whether it worked; the details go to the log (event "download") and the browser console.
	// A new file is saved only when there is enough new play since the last one (MinNewAttacks), and not more often than
	// MinSecondsBetween, so that pressing the item again and again does not produce copies of the same data.
	const int MinNewAttacks = 30;
	const double MinSecondsBetween = 20.0;
	string downloadNote = "";
	double downloadNoteUntil;
	int lastSavedAttackRows;
	double lastSavedAt = -1000;

	void DownloadData()
	{
		if (log == null)
		{
			return;
		}
		double now = ResearchClock.Now;
		int fresh = log.PlayAttackRows - lastSavedAttackRows;
		if (fresh < MinNewAttacks || now - lastSavedAt < MinSecondsBetween)
		{
			downloadNote = "沒有新的資料需要保存  No new data to save";
			LogEvent(now, "download", "skipped;new_attacks=" + fresh + ";since_last_s=" + (now - lastSavedAt).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
			downloadNoteUntil = now + 6.0;
			return;
		}
		try
		{
			string text = "=== device ===\n" + DeviceInfo() + "\n" + log.ReadAll();
			string name = System.IO.Path.GetFileName(log.Folder) + "_saved" + System.DateTime.Now.ToString("HHmmss", System.Globalization.CultureInfo.InvariantCulture) + ".txt";
			ResearchDownload(name, text);
			lastSavedAttackRows = log.PlayAttackRows;
			lastSavedAt = now;
			downloadNote = "已下載  Downloaded";
			LogEvent(now, "download", "ok;file=" + name + ";kb=" + (text.Length / 1024) + ";attacks=" + log.PlayAttackRows);
		}
		catch (System.Exception e)
		{
			downloadNote = "下載失敗，請再按一次  Download failed, please try again";
			LogEvent(now, "download", "failed;" + e.GetType().Name + ";" + e.Message.Replace(',', ' ').Replace('\n', ' '));
			Debug.LogError("[download] " + e);
		}
		downloadNoteUntil = now + 6.0;
	}
}
