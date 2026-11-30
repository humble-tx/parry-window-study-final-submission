// Research-mode addition (v20, the study page for the second wave; not part of the original game Sword Zen).
//
// In the browser page that is set up as the study page (config.js sets window.RESEARCH_STUDY, or the address has ?study=1):
//  - the player types a nickname; the receiving script gives the nickname one of six orders of the three window levels
//    (the order that has the fewest finished or recently active players) and tells how many study rounds are done;
//  - six study rounds of 100 attacks (two per window level, every round with the same fixed random seed for everybody),
//    red and blue lights and the quick counter on, nothing to choose; the window level is shown, not changeable;
//  - after the sixth round the options open (free play, marked as such in the log).
// ?check=1 (developer): short rounds, no upload, hold Enter to skip the tutorial or a round, ?order=A..F and ?done=0..6 set
// the order and the rounds already done. ?free=1 switches the study mode off (the developer's own free mode).
// The Windows build and a page without the setting stay in the free mode of v10.

using System;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;

public partial class ParryResearchController
{
	bool studyMode;            // the page is the study page
	bool checkMode;            // developer check (short rounds, no upload)
	bool studyFree;            // six rounds done: free play
	bool studyRoundActive;     // the block that is running is a study round
	bool studyJustFinished;    // show the thank-you text
	bool studyFlagsRead;
	string studyOrder = "";    // A..F
	int studyDone;             // completed study rounds (0..6)
	int studyRound;            // the study round being played (1..6)
	string studySource = "";   // server or fallback
	bool studyLookupRunning;
	double studyLookupStart;
	string studyLookupCode = "";
	int preferenceChoice;      // 1..3, asked after the sixth round
	double checkSkipHoldStart = -1;

	// the three levels in order, as indexes into conditionLabels (0 narrow, 1 medium, 2 wide); two rounds each
	readonly string[] orderLevels = { "012", "021", "102", "120", "201", "210" };
	// fixed random seeds of rounds 1 to 6 (the same for everybody; fixed before the first data)
	static readonly int[] studySeeds = { 1740251, 2918437, 3106529, 4271093, 5384617, 6492851 };
	const double StudyLookupTimeout = 8.0;
	const float StudyHoldSkipSeconds = 1.5f;

	void InitStudyFlags()
	{
		if (studyFlagsRead)
		{
			return;
		}
		studyFlagsRead = true;
		bool free = QueryParam("free") == "1";
		checkMode = QueryParam("check") == "1";
		studyMode = !free && (checkMode || QueryParam("study") == "1" || StudyConfigOn());
		checkMode = checkMode && studyMode;
		if (checkMode)
		{
			attacksPerBlock = 6;
		}
		if (studyMode && string.IsNullOrEmpty(codeInput))
		{
			codeInput = NickFrom(QueryParam("nick").Length > 0 ? QueryParam("nick") : StoreGet("parry_nickname"));
		}
	}

	/// <summary>The nickname of the study page: English letters, digits, - and _ only (the receiving script and the file names need that), lower case so that "Tom" and "tom" are one player.</summary>
	string NickFrom(string s)
	{
		if (!studyMode)
		{
			return SanitizeCode(s);
		}
		var sb = new System.Text.StringBuilder();
		foreach (char ch in (s ?? "").Trim())
		{
			if ((ch >= 'a' && ch <= 'z') || (ch >= 'A' && ch <= 'Z') || (ch >= '0' && ch <= '9') || ch == '-' || ch == '_')
			{
				sb.Append(char.ToLowerInvariant(ch));
			}
		}
		string r = sb.ToString();
		return r.Length > 24 ? r.Substring(0, 24) : r;
	}

	static string QueryParam(string name)
	{
		return ResearchQueryParam(name) ?? "";
	}

	static bool StudyConfigOn()
	{
		return ResearchStudyConfig() == 1;
	}

	static string StoreGet(string key)
	{
		return ResearchStoreGet(key) ?? "";
	}

	static string AppendQuery(string url, string kv)
	{
		return url + (url.Contains("?") ? "&" : "?") + kv;
	}

	// ------------------------------------------------------------------ nickname, order and progress

	string HashOrder(string code)
	{
		int h = 17;
		foreach (char c in code.ToLowerInvariant())
		{
			h = unchecked(h * 31 + c);
		}
		return ((char)('A' + (Math.Abs(h % 6)))).ToString();
	}

	void StudyBeginLookup(string code)
	{
		if (!checkMode)
		{
			ResearchStoreSet("parry_nickname", code);
		}
		string url = checkMode ? "" : UploadUrl();
		if (string.IsNullOrEmpty(url))
		{
			StudyFinishLookup(code, null);
			return;
		}
		studyLookupCode = code;
		studyLookupRunning = true;
		studyLookupStart = ResearchClock.Now;
		ResearchHttpGetStart(AppendQuery(url, "action=assign&code=" + Uri.EscapeDataString(code)));
	}

	void PollStudyLookup()
	{
		if (!studyLookupRunning)
		{
			return;
		}
		int st = ResearchHttpState();
		if (st == 0 && ResearchClock.Now - studyLookupStart < StudyLookupTimeout)
		{
			return;
		}
		studyLookupRunning = false;
		StudyFinishLookup(studyLookupCode, st == 1 ? ResearchHttpBody() : null);
	}

	void StudyFinishLookup(string code, string body)
	{
		string order = null;
		int done = -1;
		if (body != null)
		{
			var m1 = Regex.Match(body, "\"order\"\\s*:\\s*\"([A-F])\"");
			var m2 = Regex.Match(body, "\"done\"\\s*:\\s*(\\d+)");
			if (m1.Success && m2.Success)
			{
				order = m1.Groups[1].Value;
				done = int.Parse(m2.Groups[1].Value, CultureInfo.InvariantCulture);
			}
		}
		if (order != null)
		{
			studySource = "server";
		}
		else
		{
			studySource = checkMode ? "check" : "fallback";
			string asked = QueryParam("order");
			order = checkMode && asked.Length == 1 && asked[0] >= 'A' && asked[0] <= 'F' ? asked : HashOrder(code);
			int stored;
			string doneParam = QueryParam("done");
			if (checkMode && int.TryParse(doneParam, out stored))
			{
				done = stored;
			}
			else if (!checkMode && int.TryParse(StoreGet("parry_done_" + code), out stored))
			{
				done = stored;
			}
			else
			{
				done = 0;
			}
		}
		studyOrder = order;
		studyDone = Mathf.Clamp(done, 0, 6);
		studyFree = studyDone >= 6;
		OpenSession(code);
	}

	void StudyOnSessionOpen()
	{
		if (!studyMode)
		{
			return;
		}
		LogEvent(ResearchClock.Now, "consent_shown", "text=continue_means_agree_v1");
		LogEvent(ResearchClock.Now, "study_start", "order=" + studyOrder + ";rounds_done=" + studyDone + ";source=" + studySource + ";check=" + (checkMode ? 1 : 0) + ";free=" + (studyFree ? 1 : 0));
	}

	int LevelOfStudyRound(int round)
	{
		int oi = Mathf.Clamp(studyOrder.Length > 0 ? studyOrder[0] - 'A' : 0, 0, 5);
		return orderLevels[oi][Mathf.Clamp((round - 1) / 2, 0, 2)] - '0';
	}

	string NextLevelText()
	{
		int lv = LevelOfStudyRound(studyDone + 1);
		string[] cn = { "窄", "中", "寛" };
		return cn[lv] + " " + conditionLabels[lv] + "  ±" + preciseHalfWindowMs[lv] + " ms";
	}

	/// <summary>Starts the next study round: the level, the switches and the fixed seed are set from the order.</summary>
	void StudyStartRound(double now)
	{
		studyRound = studyDone + 1;
		condition = LevelOfStudyRound(studyRound);
		specialsEnabled = true;
		counterEnabled = true;
		studyRoundActive = true;
		studyJustFinished = false;
		StartBlock(now);
	}

	string StudyParams()
	{
		if (!studyMode)
		{
			return "";
		}
		string mode = tutorialActive ? "tutorial" : studyRoundActive ? "study" : "free";
		return ";mode=" + mode + (studyRoundActive ? ";study_round=" + studyRound + ";order=" + studyOrder + ";told_window=1" : "") + (checkMode ? ";check=1" : "");
	}

	string StudyModeLabel()
	{
		return !studyMode ? "" : tutorialActive ? "tutorial" : studyRoundActive ? "study" : "free";
	}

	/// <summary>After a rating: a completed study round counts; the sixth one opens the free play.</summary>
	void StudyAfterRating(double now)
	{
		if (studyRoundActive && lastEndReason == "completed")
		{
			studyDone = studyRound;
			if (!checkMode)
			{
				ResearchStoreSet("parry_done_" + participantCode, studyDone.ToString(CultureInfo.InvariantCulture));
			}
			LogEvent(now, "study_round_done", "round=" + studyRound + ";level=" + LabelOf(condition) + ";order=" + studyOrder);
			if (studyDone >= 6)
			{
				studyFree = true;
				studyJustFinished = true;
			}
		}
		studyRoundActive = false;
	}

	/// <summary>Developer check: hold Enter to skip the current study round.</summary>
	void StudyCheckSkip(double now)
	{
		if (!checkMode || phase != Phase.Running || tutorialActive || !studyRoundActive)
		{
			checkSkipHoldStart = -1;
			return;
		}
		if (!Application.isFocused || !(Input.GetKey(KeyCode.Return) || Input.GetKey(KeyCode.KeypadEnter)))
		{
			checkSkipHoldStart = -1;
			return;
		}
		if (checkSkipHoldStart < 0)
		{
			checkSkipHoldStart = now;
		}
		if (now - checkSkipHoldStart >= StudyHoldSkipSeconds)
		{
			checkSkipHoldStart = -1;
			LogEvent(now, "check_skipped", "round=" + studyRound);
			EndBlock(now, "completed");
		}
	}

	// ------------------------------------------------------------------ keys of the study menu

	/// <summary>The menu while the six rounds are not done: Enter starts the next round, T redoes the tutorial, D saves the data.</summary>
	bool StudyMenuKeys(double now)
	{
		if (Pressed(KeyCode.Escape, 0x1B))
		{
			if (menuQuitAskUntil > now)
			{
				Application.Quit();
			}
			else
			{
				menuQuitAskUntil = now + 3.0;
			}
			return true;
		}
		if (Pressed(KeyCode.T, 0x54))
		{
			StartTutorial(now);
			return true;
		}
		if (Application.platform == RuntimePlatform.WebGLPlayer && Pressed(KeyCode.D, 0x44))
		{
			DownloadData();
			return true;
		}
		if (EnterPressed())
		{
			StudyStartRound(now);
		}
		return true;
	}

	// ------------------------------------------------------------------ drawing

	/// <summary>The menu between study rounds, laid out like the free menu: what is on is shown, nothing can be changed.</summary>
	void DrawStudyMenu(float w, float h)
	{
		float s = h / 1080f;
		float row = 46 * s;
		if (!string.IsNullOrEmpty(resultsCard))
		{
			DrawResultsCard(w, h);
		}
		float y = h * 0.45f;
		GUI.Label(new Rect(0, y, w, 34 * s), "精準窗口   Precise window", smallStyle);
		y += 36 * s;
		GUI.Label(new Rect(0, y, w, row), "·  " + NextLevelText() + "  ·", linkOnStyle);
		y += row + 14 * s;
		GUI.Label(new Rect(0, y, w, 34 * s), "已開   On", smallStyle);
		y += 36 * s;
		GUI.Label(new Rect(0, y, w, row), "紅藍光 Red and blue lights    ·    精準彈反後的反擊 Quick counter", linkStyle);
		y += row + 20 * s;
		if (Link(new Rect(0, y, w, row + 8 * s), "Enter   ·   開始第 " + (studyDone + 1) + " 輪 start round " + (studyDone + 1) + " / 6", true))
		{
			StudyStartRound(ResearchClock.Now);
		}
		y += row + 14 * s;
		if (Link(new Rect(0, y, w, row), "T   ·   重做教程 redo the tutorial"))
		{
			StartTutorial(ResearchClock.Now);
			return;
		}
		if (Application.platform == RuntimePlatform.WebGLPlayer)
		{
			y += row + 6 * s;
			if (Link(new Rect(0, y, w, row), "D   ·   下載資料 download my data"))
			{
				DownloadData();
			}
		}
		DrawMenuFooter(w, h, s, false);
	}

	/// <summary>The lines under the menu: notes, the keys and the nickname line.</summary>
	void DrawMenuFooter(float w, float h, float s, bool withSettings)
	{
		if (menuQuitAskUntil > ResearchClock.Now)
		{
			GUI.Label(new Rect(0, h * 0.86f, w, 34 * s), "再按一次 Esc 退出遊戲   ·   Press Esc again to quit the game", smallStyle);
		}
		if (menuQuitAskUntil <= ResearchClock.Now && (ResearchClock.Now < downloadNoteUntil || uploadNote.Length > 0))
		{
			GUI.Label(new Rect(w * 0.05f, h * 0.855f, w * 0.9f, 60 * s), ResearchClock.Now < downloadNoteUntil ? downloadNote : uploadNote, smallStyle);
		}
		GUI.Label(new Rect(0, h * 0.90f, w, 34 * s),
			"空格 彈反  Space: parry   ·   左鍵 攻擊  Left button: attack   ·   " + (withSettings ? "Tab 設定 settings (researcher)   ·   " : "") + "Esc 退出 quit", smallStyle);
		GUI.Label(new Rect(0, h * 0.93f, w, 34 * s),
			participantCode + "   ·   " + ResearchVersion + "   ·   " + fpsShown.ToString("0") + " fps" + (LowFps() ? "  (low 偏低)" : "") +
			(studyMode ? "   ·   已完成 " + studyDone + " 輪 completed" : ""), smallStyle);
		if (checkMode)
		{
			GUI.Label(new Rect(0, 4 * s, w, 30 * s), "check · order " + studyOrder + " · next round " + (studyDone + 1) + " · " + (studyDone < 6 ? NextLevelText() : "free") + " · hold Enter to skip a round", smallStyle);
		}
	}

	/// <summary>Thank-you text after the sixth round, in the place of the credit line.</summary>
	void DrawStudyThanks(float w, float h)
	{
		float s = h / 1080f;
		GUI.Label(new Rect(0, h * 0.372f, w, 34 * s), "你已完成必要的六輪，謝謝！現在可以自由選擇模式繼續玩。", smallStyle);
		GUI.Label(new Rect(0, h * 0.402f, w, 34 * s), "You have completed the six required rounds. Thank you! You can now choose the modes freely and keep playing.", smallStyle);
	}
}
