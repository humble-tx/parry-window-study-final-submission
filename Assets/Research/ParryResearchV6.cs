// Research-mode addition (not part of the original game Sword Zen; working title Finding).
//
// Presentation, menus and developer tour, kept in this partial class so the main controller stays readable:
//  - ring path as in the original (v8: same start position, InCirc ease, impact when the ring reaches the
//    circle through the player shape's vertices);
//  - participant code and version in the log folder name;
//  - ratings after each round, before the results; no pause during a round (v8);
//  - menu (window level, red and blue lights) and the researcher's settings, in Chinese and English;
//  - sound audition to choose distinct normal and precise parry sounds;
//  - screenshot tour for checking the screens without a person (developer only).

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using DG.Tweening;
using UnityEngine;

public partial class ParryResearchController
{
	public const string ResearchVersion = "v20.1";

	[Header("v8 player shape and ring")]
	[Tooltip("The original's centre square has corners 1.41 from the centre; the triangle (vertex radius 0.55) is scaled up to a similar size.")]
	public float shapeScale = 1.8f;

	[Header("v6 presentation")]
	public Color hitParticleColor = new Color(0.95f, 0.95f, 0.95f, 1f);
	public Color staggerFlashColor = new Color(0.38f, 0.03f, 0.03f, 1f);
	public float staggerFlashSeconds = 0.45f;
	public int targetFrameRate = 0; // 0 = follow vSync

	// Ring path (computed in InitV6)
	float ringR0 = 10f;        // ring prefab radius x scale (the same start for every attack)
	float ringREnd;            // circle through the player shape's vertices: impact is when the ring reaches it

	string logRoot;
	string participantCode = "";
	string codeInput = "";
	bool settingsOpen;
	bool auditionOpen;

	// Ratings after a round
	// v20: a fourth item in the study page (how forgiving the timing felt); every item runs from "none" (1) to "a lot" (5)
	readonly string[] ratingNames = { "Satisfaction", "Frustration", "Engagement", "Forgiving timing" };
	readonly string[] ratingNamesCn = { "滿意", "挫敗", "投入", "判定寛鬆" };
	readonly string[] ratingKeys = { "satisfaction", "frustration", "engagement", "forgiving" };
	readonly string[][] ratingAnchors =
	{
		new[] { "not at all 完全沒有", "so-so 一般", "very satisfying 很滿足" },
		new[] { "not at all 完全沒有", "somewhat 有一點", "I wanted to throw the keyboard 想摔鍵盤" },
		new[] { "bored, mind wandering 無聊走神", "half there 一半", "fully absorbed, time flew 完全投入" },
		new[] { "very strict 很嚴格", "so-so 一般", "very forgiving 很寛鬆" },
	};
	int[] ratings = new int[5];

	/// <summary>Rating items asked after a round: three in the free mode, four in the study page.</summary>
	int RatingItems()
	{
		return studyMode ? 4 : 3;
	}

	/// <summary>The sixth study round ends with one more question: which window felt best.</summary>
	bool AsksPreference()
	{
		return studyMode && studyRoundActive && studyDone + 1 >= 6 && lastEndReason == "completed";
	}

	int RatingTotalSteps()
	{
		return RatingItems() + (AsksPreference() ? 1 : 0);
	}
	int ratingStep;
	string pendingResults = "";
	string lastEndReason = "";

	// Frame rate
	float fpsAccum;
	int fpsFrames;
	float fpsShown;

	// Sounds
	SoundSettings sound = new SoundSettings();
	GameObject normalEmitter;
	GameObject preciseEmitter;
	string soundSettingsPath;

	static readonly string[] AuditionEvents =
	{
		"Play_SZ_SFX_Foley_Player_Block_Sword",
		"Play_SZ_SFX_Foley_Player_Block_Arrow",
		"Play_SZ_SFX_Foley_Enemy_Attack_Sword_Whoosh",
		"Play_SZ_SFX_Foley_Player_DrawSword",
		"Play_SZ_SFX_Foley_Player_DrawSword_FIN",
		"Play_SZ_SFX_Foley_Player_Attack_Impact",
		"Play_SZ_SFX_Foley_Player_Attack_Whoosh",
		"Play_SZ_SFX_Foley_Player_Attack_FIN",
		"Play_SZ_SFX_Foley_Enemy_Attack_Sword_Impact",
		"Play_SZ_SFX_Foley_Enemy_Attack_Arrow_Impact",
		"Play_SZ_SFX_UI_TEXT_01",
		"Play_SZ_SFX_UI_TEXT_02",
		"Play_SZ_SFX_UI_SceneTrans",
		"Play_SZ_SFX_UI_BreatheIn",
		"Play_SZ_SFX_UI_BreatheOut",
	};

	[Serializable]
	public class SoundSettings
	{
		[Tooltip("Play the original type-dependent block sound (sword: block + whoosh; arrow: block).")]
		public bool normalOriginal = true;
		public bool preciseOriginal = true;
		public List<string> normalExtra = new List<string>();
		// v8 default: a precise parry is the original block sound with a bright sword-draw finish laid on top,
		// so the two differ without auditioning first (a guess; the audition can change it).
		public List<string> preciseExtra = new List<string> { "Play_SZ_SFX_Foley_Player_DrawSword_FIN" };
		[Tooltip("BreathRate parameter on the emitter (original game: 0 = clear, 4 = muffled if the sound uses it); -1 = not set.")]
		public float normalBreathRate = -1f;
		public float preciseBreathRate = -1f;
	}

	// ------------------------------------------------------------------ setup

	bool unzippedWarning;

	static bool CanWriteFolder(string dir)
	{
		try
		{
			Directory.CreateDirectory(dir);
			string probe = Path.Combine(dir, ".write_test");
			File.WriteAllText(probe, "ok");
			File.Delete(probe);
			return true;
		}
		catch (Exception)
		{
			return false;
		}
	}

	void InitV6()
	{
#if UNITY_WEBGL && !UNITY_EDITOR
		logRoot = Path.Combine(Application.persistentDataPath, "ParryLogs"); // browser: a virtual folder; the participant downloads it from the menu
		soundSettingsPath = Path.Combine(Application.persistentDataPath, "research_sound_settings.json");
#else
		string exeDir = Directory.GetParent(Application.dataPath).FullName;
		logRoot = Path.Combine(exeDir, "ParryLogs");
		soundSettingsPath = Path.Combine(exeDir, "research_sound_settings.json");
		// v8.14: a tester reported no ParryLogs folder. Likely causes: the game was started from inside the zip (Windows then
		// runs it from a temporary folder that is deleted afterwards) or the folder cannot be written. Warn in the first case,
		// fall back to Documents in the second.
		unzippedWarning = exeDir.IndexOf("\\Temp\\", StringComparison.OrdinalIgnoreCase) >= 0 ||
			exeDir.IndexOf(".zip", StringComparison.OrdinalIgnoreCase) >= 0;
		if (!CanWriteFolder(logRoot))
		{
			logRoot = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "ParryLogs");
			soundSettingsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "research_sound_settings.json");
		}
#endif
		LoadSoundSettings();
		normalEmitter = new GameObject("NormalParryEmitter");
		preciseEmitter = new GameObject("PreciseParryEmitter");
		if (audioObject != null)
		{
			normalEmitter.transform.position = audioObject.transform.position;
			preciseEmitter.transform.position = audioObject.transform.position;
		}
		ApplyEmitterRtpc();

		if (vm != null && vm.arrow != null)
		{
			var disc = vm.arrow.GetComponent<Shapes.Disc>();
			float s = vm.arrow.transform.localScale.x;
			if (disc != null)
			{
				ringR0 = disc.Radius * s;
			}
		}
		ringREnd = triangle != null ? triangle.FarthestVertexRadius : 0.55f;
		ApplyFrameRate();
	}

	// ------------------------------------------------------------------ ring path (v8)
	//
	// The original ring: a prefab of radius 10 that DOScale shrinks over the wind-up with Ease.InCirc.
	// Here the ring starts at the same place with the same ease, but ends at the circle through the player
	// shape's vertices instead of at the centre; the moment it arrives there is the impact:
	//   r(p) = R_end + (R0 - R_end) * (1 - InCirc(p)) = R_end + (R0 - R_end) * sqrt(1 - p^2),  p = (t - spawn) / wind-up.
	// Nothing about the path depends on the study, except the wind-up length, as in the original.
	// After the impact the ring closes into the centre within 40 ms, so it never lingers.

	double RingRadius(EnemyAttack a, double now)
	{
		double w = Math.Max(0.05, a.landT - a.spawnT);
		double p = (now - a.spawnT) / w;
		if (p < 0.0)
		{
			return ringR0;
		}
		if (p <= 1.0)
		{
			return ringREnd + (ringR0 - ringREnd) * Math.Sqrt(1.0 - p * p);
		}
		return Math.Max(0.0, ringREnd * (1.0 - (now - a.landT) / 0.04));
	}

	void UpdateRing(EnemyAttack a, double now)
	{
		double r = RingRadius(a, now);
		float k = ringR0 > 0 ? (float)(r / ringR0) : 0f;
		a.ring.transform.localScale = a.ringScale0 * k;
		a.ring.SetActive(r > 0.005);
	}

	// ------------------------------------------------------------------ session and participant code

	void BeginCodeEntry()
	{
		phase = Phase.CodeEntry;
		SetInfo("");
		Input.imeCompositionMode = IMECompositionMode.Off; // an open Chinese input method swallows Enter
		InitStudyFlags();
	}

	static string SanitizeCode(string s)
	{
		var sb = new StringBuilder();
		foreach (char ch in s.Trim())
		{
			if (char.IsLetterOrDigit(ch) || ch == '-' || ch == '_')
			{
				sb.Append(ch);
			}
		}
		string r = sb.ToString();
		return r.Length > 24 ? r.Substring(0, 24) : r;
	}

	void OpenSession(string code)
	{
		participantCode = code;
		Input.imeCompositionMode = IMECompositionMode.Auto;
		log = new ResearchLogger(logRoot, "_" + code + "_" + ResearchVersion);
		log.WriteMeta(BuildMeta());
		LogEvent(ResearchClock.Now, "session_start", "input=" + (raw.Active ? "raw" : "frame") + ";participant=" + code + ";version=" + ResearchVersion);
		StudyOnSessionOpen();
		phase = Phase.Menu;
		if (!autotest || tour)
		{
			StartTutorial(ResearchClock.Now); // v8: every launch, not skippable
			if (checkMode && QueryParam("tut") == "0")
			{
				EndBlock(ResearchClock.Now, "tutorial_skipped"); // developer check: ?tut=0 goes straight on
			}
		}
	}

	// ------------------------------------------------------------------ ratings (before results)

	void BeginRating(string results, string reason)
	{
		pendingResults = results;
		lastEndReason = reason;
		ratings = new int[5];
		preferenceChoice = 0;
		ratingStep = 0;
		phase = Phase.Rating;
		SetInfo("");
	}

	string ResultsText(string reason)
	{
		var sb = new StringBuilder();
		string how = reason == "completed" ? "completed 完成" : reason == "quit_midround" ? "left early 中途退出" : "ended early 提前結束";
		sb.AppendLine(Spaced("End") + "   " + Spaced("結束"));
		sb.AppendLine("round " + (studyRoundActive ? studyRound + " / 6" : blockId.ToString()) + "   ·   " + how + "   ·   " + Label() + "  ±" + F(preciseHalf * 1000.0) + " ms");
		sb.AppendLine("precise 精準 " + outcomeCounts[(int)Outcome.Precise] + "      normal 普通 " + outcomeCounts[(int)Outcome.Normal] +
			"      hits taken 受擊 " + outcomeCounts[(int)Outcome.Hit]);
		sb.AppendLine("deaths 死亡 " + deaths + "      enemies defeated 擊敗 " + enemyDefeats + "      staggers 硬直 " + staggers + (counterEnabled ? "      counters 反擊 " + counters : "") + KindResults());
		return sb.ToString().TrimEnd();
	}

	// ------------------------------------------------------------------ feedback

	void PlayParrySound(EnemyAttack a, bool precise)
	{
		if (precise && PlayPreciseFile(a.type))
		{
			return; // v8.3: a file replaces every precise-parry sound
		}
		bool original = precise ? sound.preciseOriginal : sound.normalOriginal;
		var extra = precise ? sound.preciseExtra : sound.normalExtra;
		GameObject emitter = precise ? preciseEmitter : normalEmitter;
		if (original)
		{
			if (a.type == AttackType.Sword)
			{
				AkSoundEngine.PostEvent("Play_SZ_SFX_Foley_Player_Block_Sword", emitter);
				AkSoundEngine.PostEvent("Play_SZ_SFX_Foley_Enemy_Attack_Sword_Whoosh", emitter);
			}
			else
			{
				AkSoundEngine.PostEvent("Play_SZ_SFX_Foley_Player_Block_Arrow", emitter);
			}
		}
		foreach (var e in extra)
		{
			AkSoundEngine.PostEvent(e, emitter);
		}
	}

	void ApplyEmitterRtpc()
	{
		if (sound.normalBreathRate >= 0f && normalEmitter != null)
		{
			AkSoundEngine.SetRTPCValue("BreathRate", sound.normalBreathRate, normalEmitter);
		}
		if (sound.preciseBreathRate >= 0f && preciseEmitter != null)
		{
			AkSoundEngine.SetRTPCValue("BreathRate", sound.preciseBreathRate, preciseEmitter);
		}
	}

	void LoadSoundSettings()
	{
		try
		{
			if (File.Exists(soundSettingsPath))
			{
				sound = JsonUtility.FromJson<SoundSettings>(File.ReadAllText(soundSettingsPath)) ?? new SoundSettings();
			}
		}
		catch (Exception)
		{
			sound = new SoundSettings();
		}
	}

	void SaveSoundSettings()
	{
		try
		{
			File.WriteAllText(soundSettingsPath, JsonUtility.ToJson(sound, true), new UTF8Encoding(false));
		}
		catch (Exception)
		{
		}
	}

	string SoundSummary()
	{
		return "normal: original=" + sound.normalOriginal + " extra=[" + string.Join("|", sound.normalExtra.ToArray()) + "] breathRate=" + sound.normalBreathRate +
			"; precise: original=" + sound.preciseOriginal + " extra=[" + string.Join("|", sound.preciseExtra.ToArray()) + "] breathRate=" + sound.preciseBreathRate;
	}

	void SpawnHitParticle()
	{
		TourFeedbackShot(ResearchClock.Now, "hit_taken");
		if (vm == null || vm.hurtParticle == null)
		{
			return;
		}
		// The original black hit particles vanished on the dark disc (v7); drawn white they show on the dark disc
		// and on the grey background and differ from the gold precise particles.
		// v8.1: the particle's colour follows what is behind it, as y = 1 - x on the grey scale (black on white,
		// white on black); between grey 0.25 and 0.75 that would vanish into the background, so it flips to black or white.
		float bg = (bossDisc != null && enemyHP > 0 && bossMat != null) ? bossMat.color.grayscale
			: (Camera.main != null ? Camera.main.backgroundColor.grayscale : 0f);
		float y = 1f - bg;
		if (Mathf.Abs(y - bg) < 0.5f)
		{
			y = bg < 0.5f ? 1f : 0f;
		}
		SpawnParticle(vm.hurtParticle, hitParticleSeconds, new Color(y, y, y, 1f));
	}

	void FlashStagger()
	{
		TourFeedbackShot(ResearchClock.Now, "stagger_flash");
		if (bossMat == null)
		{
			return;
		}
		// v8: flash dark red and come back to the grey level of the current health.
		bossMat.DOKill();
		bossMat.color = DiscHpColor();
		bossMat.DOColor(staggerFlashColor, staggerFlashSeconds * 0.35f).SetLoops(2, LoopType.Yoyo);
		var cam = Camera.main;
		if (cam != null)
		{
			Color bg = cam.backgroundColor;
			cam.DOKill();
			cam.DOColor(Color.Lerp(bg, staggerFlashColor, 0.6f), staggerFlashSeconds * 0.35f).SetLoops(2, LoopType.Yoyo);
		}
	}

	// ------------------------------------------------------------------ frame rate

	void ApplyFrameRate()
	{
		if (targetFrameRate <= 0)
		{
			QualitySettings.vSyncCount = vSync ? 1 : 0;
			Application.targetFrameRate = vSync ? -1 : 1000;
		}
		else
		{
			QualitySettings.vSyncCount = 0;
			Application.targetFrameRate = targetFrameRate;
		}
	}

	void MeasureFps()
	{
		fpsAccum += Time.unscaledDeltaTime;
		fpsFrames++;
		if (fpsAccum >= 0.5f)
		{
			fpsShown = fpsFrames / fpsAccum;
			fpsAccum = 0f;
			fpsFrames = 0;
		}
	}

	string FpsLine()
	{
		int hz = Screen.currentResolution.refreshRate;
		int target = targetFrameRate > 0 ? targetFrameRate : hz;
		string warn = target > 0 && fpsShown > 0 && fpsShown < target * 0.9f ? "   ·   low frame rate 幀率偏低: plug in the laptop 接上電源" : "";
		return fpsShown.ToString("0") + " fps   ·   target " + (targetFrameRate > 0 ? targetFrameRate + " fps" : "vsync") + "   ·   display " + hz + " Hz" + warn;
	}

	// ------------------------------------------------------------------ IMGUI (Chinese and English, styled after the original)
	//
	// The original shows only centred text in Kozuka Mincho, light grey, no frames or buttons. The
	// overlays follow that: text-only links (dim, brighter on hover, a dot marks the chosen one), thin
	// slider lines, a plain underline under the code field, letter-spaced headings, a dark veil.

	GUIStyle titleStyle, headStyle, textStyle, smallStyle, linkStyle, linkOnStyle, fieldStyle, veilStyle, sliderStyle, thumbStyle;
	Texture2D lineTex;
	int stylesForHeight;
	static readonly Color UiText = new Color(0.88f, 0.88f, 0.88f, 1f);
	static readonly Color UiDim = new Color(0.55f, 0.55f, 0.55f, 1f);

	static Texture2D Solid(Color c)
	{
		var t = new Texture2D(1, 1);
		t.SetPixel(0, 0, c);
		t.Apply();
		return t;
	}

	void EnsureStyles()
	{
		if (textStyle != null && stylesForHeight == Screen.height)
		{
			return;
		}
		stylesForHeight = Screen.height;
		float s = Screen.height / 1080f;
		Font font = infoText != null ? infoText.font : null;
		textStyle = new GUIStyle(GUI.skin.label) { font = font, fontSize = Mathf.RoundToInt(30 * s), alignment = TextAnchor.MiddleCenter, wordWrap = true, richText = false };
		textStyle.normal.textColor = UiText;
		headStyle = new GUIStyle(textStyle) { fontSize = Mathf.RoundToInt(44 * s), fontStyle = FontStyle.Bold };
		titleStyle = new GUIStyle(textStyle) { fontSize = Mathf.RoundToInt(110 * s), fontStyle = FontStyle.Bold };
		smallStyle = new GUIStyle(textStyle) { fontSize = Mathf.RoundToInt(22 * s) };
		smallStyle.normal.textColor = UiDim;
		linkStyle = new GUIStyle(textStyle) { fontSize = Mathf.RoundToInt(26 * s) };
		linkStyle.wordWrap = false;
		linkStyle.clipping = TextClipping.Overflow;
		linkStyle.normal.background = null;
		linkStyle.hover.background = null;
		linkStyle.active.background = null;
		linkStyle.normal.textColor = UiDim;
		linkStyle.hover.textColor = Color.white;
		linkStyle.active.textColor = Color.white;
		linkOnStyle = new GUIStyle(linkStyle);
		linkOnStyle.normal.textColor = UiText;
		fieldStyle = new GUIStyle(textStyle) { fontSize = Mathf.RoundToInt(48 * s) };
		fieldStyle.normal.background = null;
		fieldStyle.focused.background = null;
		fieldStyle.hover.background = null;
		fieldStyle.focused.textColor = Color.white;
		veilStyle = new GUIStyle();
		veilStyle.normal.background = Solid(new Color(0f, 0f, 0f, 0.8f));
		lineTex = Solid(new Color(0.88f, 0.88f, 0.88f, 0.5f));
		sliderStyle = new GUIStyle { fixedHeight = 2, margin = new RectOffset(0, 0, 9, 9) };
		sliderStyle.normal.background = lineTex;
		float th = Mathf.Max(8f, 10f * s);
		thumbStyle = new GUIStyle { fixedWidth = th, fixedHeight = th };
		thumbStyle.normal.background = Solid(UiText);
		thumbStyle.hover.background = Solid(Color.white);
		thumbStyle.active.background = Solid(Color.white);
	}

	static string Spaced(string s)
	{
		var sb = new StringBuilder();
		foreach (char c in s.ToUpperInvariant())
		{
			sb.Append(c == ' ' ? "   " : c + " ");
		}
		return sb.ToString().TrimEnd();
	}

	bool Link(Rect r, string text, bool on = false)
	{
		return GUI.Button(r, on ? "·  " + text + "  ·" : text, on ? linkOnStyle : linkStyle);
	}

	void Veil(float w, float h)
	{
		GUI.Box(new Rect(0, 0, w, h), GUIContent.none, veilStyle);
	}

	/// <summary>Chinese heading with the English one under it.</summary>
	void Heading(float y, float w, float s, string cn, string en)
	{
		GUI.Label(new Rect(0, y, w, 64 * s), Spaced(cn), headStyle);
		GUI.Label(new Rect(0, y + 62 * s, w, 34 * s), en, smallStyle);
	}

	void OnGUI()
	{
		if (ringCompare)
		{
			return;
		}
		if (autotest && !tour)
		{
			return;
		}
		EnsureStyles();
		GUI.skin.settings.cursorColor = Color.white;
		GUI.skin.settings.selectionColor = new Color(1f, 1f, 1f, 0.12f);
		float w = Screen.width, h = Screen.height, s = h / 1080f;
		if (phase == Phase.CodeEntry)
		{
			Veil(w, h);
			// v8: Enter is read before the text field can swallow it
			var ev = Event.current;
			if (ev.type == EventType.KeyDown && (ev.keyCode == KeyCode.Return || ev.keyCode == KeyCode.KeypadEnter || ev.character == '\n'))
			{
				ev.Use();
				if (Time.unscaledTime - lastEnterGuiT > 0.2f)
				{
					lastEnterGuiT = Time.unscaledTime;
					TryConfirmCode();
				}
				return;
			}
			Heading(h * 0.26f, w, s, studyMode ? "輸入代稱" : "輸入代號", studyMode ? "Enter a nickname" : "Enter your code");
			if (unzippedWarning)
			{
				GUI.Label(new Rect(w * 0.05f, h * 0.84f, w * 0.9f, 90 * s),
					"你好像是在壓縮包裡直接開的遊戲，資料會丟失。請先把整個資料夾解壓縮，再開 exe\nIt looks like the game was started from inside the zip, and your data would be lost. Unzip the whole folder first, then start the exe", smallStyle);
			}
			GUI.Label(new Rect(0, h * 0.93f, w, 34 * s), ResearchVersion, smallStyle);
			if (studyMode)
			{
				GUI.Label(new Rect(0, h * 0.26f + 106 * s, w, 110 * s), "請輸入一個你記得住的代稱（英文字母或數字），不要用真名，請起得特別一點\nA nickname you will remember (letters or digits), not your real name, and a distinctive one", smallStyle);
				GUI.Label(new Rect(0, h * 0.80f, w, 110 * s), "繼續即表示你同意把你的遊戲資料用於研究。資料不含姓名。\nBy continuing you agree that your game data are used for research. No names are collected.", smallStyle);
			}
			else
			{
				GUI.Label(new Rect(0, h * 0.26f + 106 * s, w, 70 * s), "例 e.g. P01   ·   字母、數字、-、_ letters, digits, - or _   ·   不要寫姓名 not your name", smallStyle);
			}
			GUI.SetNextControlName("code");
			var field = new Rect(w * 0.5f - 220 * s, h * 0.47f, 440 * s, 70 * s);
			codeInput = GUI.TextField(field, codeInput, 24, fieldStyle);
			GUI.DrawTexture(new Rect(field.x, field.yMax, field.width, 1), lineTex);
			GUI.FocusControl("code");
			bool ready = NickFrom(codeInput).Length > 0;
			if (studyLookupRunning)
			{
				GUI.Label(new Rect(0, h * 0.47f + 100 * s, w, 44 * s), "連線中…   Connecting…", smallStyle);
			}
			else if (Link(new Rect(0, h * 0.47f + 100 * s, w, 44 * s), ready ? "Enter   ·   繼續 continue" : (studyMode ? "輸入代稱後按 Enter   type a nickname, then press Enter" : "輸入代號後按 Enter   type a code, then press Enter"), ready))
			{
				TryConfirmCode();
			}
			return;
		}
		if (phase == Phase.Running)
		{
			if (tutorialActive)
			{
				int dots = Mathf.RoundToInt(SkipProgress(ResearchClock.Now) * 8f);
				GUI.Label(new Rect(w * 0.1f, h * 0.94f, w * 0.8f, 34 * s),
					"長按 Enter 跳過教程   Hold Enter to skip the tutorial" + (dots > 0 ? "   " + new string((char)0x00B7, dots) : ""), smallStyle);
			}
			if (quitAskUntil > ResearchClock.Now)
			{
				GUI.Label(new Rect(w * 0.1f, h * 0.88f, w * 0.8f, 90 * s),
					"再按一次 Esc 結束本輪，已測的資料會保存\nPress Esc again to end this round; your data are kept", smallStyle);
			}
			if (checkMode)
			{
				GUI.Label(new Rect(0, 4 * s, w, 30 * s), "check · order " + studyOrder + " · round " + studyRound + " · " + (studyRoundActive ? conditionLabels[condition] + " ±" + preciseHalfWindowMs[condition] + " ms" : "tutorial") + " · hold Enter to skip", smallStyle);
			}
			return;
		}
		if (phase == Phase.Rating)
		{
			Veil(w, h);
			int items = RatingItems();
			int i = Mathf.Min(ratingStep, items - 1);
			bool pref = ratingStep >= items;
			GUI.Label(new Rect(0, h * 0.16f, w, 50 * s), "本輪結束，先打分，再看結果   ·   Round finished: rate it before you see the results", smallStyle);
			if (pref)
			{
				GUI.Label(new Rect(0, h * 0.26f, w, 80 * s), Spaced("三個窗口裡，玩起來最好的是？") + "   " + (items + 1) + " / " + RatingTotalSteps(), headStyle);
				GUI.Label(new Rect(0, h * 0.34f, w, 40 * s), "Which window felt best?", smallStyle);
				GUI.Label(new Rect(w * 0.05f, h * 0.42f, w * 0.9f, 110 * s),
					"1  窄 narrow ±" + preciseHalfWindowMs[0] + " ms        2  中 medium ±" + preciseHalfWindowMs[1] + " ms        3  寛 wide ±" + preciseHalfWindowMs[2] + " ms", textStyle);
				GUI.Label(new Rect(0, h * 0.54f, w, 40 * s), "按 1 – 3   ·   press 1 – 3     Backspace 返回 goes back", smallStyle);
			}
			else
			{
				GUI.Label(new Rect(0, h * 0.26f, w, 80 * s), Spaced(ratingNamesCn[i]) + "   " + Spaced(ratingNames[i]) + "        " + (i + 1) + " / " + RatingTotalSteps(), headStyle);
				GUI.Label(new Rect(w * 0.05f, h * 0.40f, w * 0.9f, 110 * s),
					"1  " + ratingAnchors[i][0] + "        3  " + ratingAnchors[i][1] + "        5  " + ratingAnchors[i][2], textStyle);
				GUI.Label(new Rect(0, h * 0.54f, w, 40 * s), "按 1 – 5   ·   press 1 – 5     Backspace 返回 goes back", smallStyle);
			}
			var done = new StringBuilder();
			for (int k = 0; k < ratingStep && k < items; k++)
			{
				done.Append(ratingNamesCn[k] + " " + ratingNames[k].ToLowerInvariant() + "  " + ratings[k] + "        ");
			}
			GUI.Label(new Rect(0, h * 0.62f, w, 40 * s), done.ToString(), textStyle);
			if (!studyMode)
			{
				GUI.Label(new Rect(0, h * 0.74f, w, 40 * s), "之後請在試玩記錄裡寫一句原因   ·   Afterwards, write one sentence on why, in the playtest notes", smallStyle);
			}
			return;
		}
		if (phase == Phase.Menu || phase == Phase.Ended)
		{
			Veil(w, h);
			if (settingsOpen)
			{
				if (researcherOpen)
				{
					DrawResearcherPanel(w, h);
				}
				else
				{
					DrawSettings(w, h);
				}
			}
			else
			{
				DrawMenu(w, h);
			}
		}
	}

	float lastEnterGuiT = -10f;

	void TryConfirmCode()
	{
		string code = NickFrom(codeInput);
		if (code.Length > 0 && phase == Phase.CodeEntry)
		{
			if (studyMode)
			{
				if (!studyLookupRunning)
				{
					StudyBeginLookup(code);
				}
				return;
			}
			OpenSession(code);
		}
	}

	string resultsCard = "";

	/// <summary>The menu: only what a player may choose (v8). Everything else is in the researcher's settings.</summary>
	void DrawMenu(float w, float h)
	{
		if (studyMode && !studyFree)
		{
			DrawStudyMenu(w, h);
			return;
		}
		float s = h / 1080f;
		float row = 46 * s, bw = 1000 * s, x = w * 0.5f - bw * 0.5f;
		if (!string.IsNullOrEmpty(resultsCard))
		{
			DrawResultsCard(w, h);
		}
		if (studyJustFinished)
		{
			DrawStudyThanks(w, h);
		}
		float y = h * 0.45f;
		GUI.Label(new Rect(0, y, w, 34 * s), "精準窗口   Precise window", smallStyle);
		y += 36 * s;
		string[] cn = { "窄", "中", "寛" };
		for (int i = 0; i < preciseHalfWindowMs.Length; i++)
		{
			if (Link(new Rect(x + i * bw / 3, y, bw / 3, row), (i + 1) + "  " + (i < 3 ? cn[i] : "") + " " + LabelOf(i) + "  ±" + preciseHalfWindowMs[i] + " ms", i == condition))
			{
				condition = i;
			}
		}
		y += row + 14 * s;
		GUI.Label(new Rect(0, y, w, 34 * s), "紅藍光   Red and blue lights", smallStyle);
		y += 36 * s;
		if (Link(new Rect(x + bw * 0.25f, y, bw * 0.25f, row), "S   開 on", specialsEnabled))
		{
			specialsEnabled = true;
		}
		if (Link(new Rect(x + bw * 0.5f, y, bw * 0.25f, row), "關 off", !specialsEnabled))
		{
			specialsEnabled = false;
		}
		y += row + 14 * s;
		GUI.Label(new Rect(0, y, w, 34 * s), "精準彈反後的反擊   Quick counter after a precise parry", smallStyle);
		y += 36 * s;
		if (Link(new Rect(x + bw * 0.25f, y, bw * 0.25f, row), "C   開 on", counterEnabled))
		{
			counterEnabled = true;
		}
		if (Link(new Rect(x + bw * 0.5f, y, bw * 0.25f, row), "關 off", !counterEnabled))
		{
			counterEnabled = false;
		}
		y += row + 20 * s;
		if (Link(new Rect(0, y, w, row + 8 * s), "Enter   ·   開始 start", true))
		{
			StartBlock(ResearchClock.Now);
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
		if (menuQuitAskUntil > ResearchClock.Now)
		{
			GUI.Label(new Rect(0, h * 0.86f, w, 34 * s), "再按一次 Esc 退出遊戲   ·   Press Esc again to quit the game", smallStyle);
		}
		if (menuQuitAskUntil <= ResearchClock.Now && (ResearchClock.Now < downloadNoteUntil || uploadNote.Length > 0))
		{
			GUI.Label(new Rect(w * 0.05f, h * 0.855f, w * 0.9f, 60 * s), ResearchClock.Now < downloadNoteUntil ? downloadNote : uploadNote, smallStyle);
		}
		GUI.Label(new Rect(0, h * 0.90f, w, 34 * s),
			"空格 彈反  Space: parry   ·   左鍵 攻擊  Left button: attack   ·   Tab 設定 settings (researcher)   ·   Esc 退出 quit", smallStyle);
		GUI.Label(new Rect(0, h * 0.93f, w, 34 * s),
			participantCode + "   ·   " + ResearchVersion + "   ·   " + fpsShown.ToString("0") + " fps" + (LowFps() ? "  (low 偏低)" : "") +
			(studyMode ? "   ·   已完成 " + studyDone + " 輪 completed" : ""), smallStyle);
		if (Application.platform != RuntimePlatform.WebGLPlayer)
		{
			GUI.Label(new Rect(0, h * 0.96f, w, 34 * s), "資料保存在 data saved in:  " + logRoot, smallStyle);
		}
	}

	/// <summary>End card in the style of the original's ending, above the menu.</summary>
	void DrawResultsCard(float w, float h)
	{
		float s = h / 1080f;
		string[] lines = resultsCard.Split(new[] { (char)10 }, 2);
		GUI.Label(new Rect(0, h * 0.04f, w, 80 * s), lines[0].Trim(), headStyle);
		if (lines.Length > 1)
		{
			var body = new GUIStyle(textStyle) { alignment = TextAnchor.UpperCenter };
			GUI.Label(new Rect(w * 0.08f, h * 0.04f + 86 * s, w * 0.84f, h * 0.32f), lines[1].Trim(), body);
		}
		// v8.1: the credit line in the same size and grey as the menu's small labels
		if (!studyJustFinished)
		{
			GUI.Label(new Rect(0, h * 0.40f, w, 34 * s), "after Sword Zen by Zitao Ye and Xichen Shen", smallStyle);
		}
	}

	Vector2 auditionScroll;

	/// <summary>Researcher's settings: only what the menu does not offer.</summary>
	void DrawSettings(float w, float h)
	{
		float s = h / 1080f;
		float row = 46 * s, x = w * 0.5f - 450 * s, bw = 900 * s, y = h * 0.04f;
		Heading(y, w, s, "設定", "Settings   ·   for the researcher");
		y += 108 * s;
		if (Link(new Rect(x, y, bw / 2, row), "起手 startup   " + (continuousWindup ? "連續 continuous " + windupMin + "–" + windupMax + " s" : "固定 fixed (1 s / 2 s)")))
		{
			continuousWindup = !continuousWindup;
		}
		if (Link(new Rect(x + bw / 2, y, bw / 2, row), "試玩標記 pilot flag   " + (pilot ? "開 on" : "關 off")))
		{
			pilot = !pilot;
		}
		y += row;
		GUI.Label(new Rect(0, y, w, 30 * s),
			"試玩標記　開：這次的資料標為試玩，分析時排除    pilot flag on: this session's rows are marked as pilot and left out of the analysis", smallStyle);
		y += 36 * s;
		GUI.Label(new Rect(0, y, w, 34 * s), FpsLine(), smallStyle);
		y += 34 * s;
		int[] options = { 0, 60, 120, 144, 165 };
		for (int i = 0; i < options.Length; i++)
		{
			if (Link(new Rect(x + i * bw / 5, y, bw / 5, row), options[i] == 0 ? "vsync" : options[i] + " fps", targetFrameRate == options[i]))
			{
				targetFrameRate = options[i];
				ApplyFrameRate();
			}
		}
		y += row + 6 * s;
		// v8.7: the quick counter switch is in the menu only
		if (Link(new Rect(x, y, bw / 2, row), "研究者滑桿 sliders"))
		{
			researcherOpen = true;
			return;
		}
		if (Link(new Rect(x + bw / 2, y, bw / 2, row), "退出 quit"))
		{
			Application.Quit();
		}
		y += row + 6 * s;
		if (Link(new Rect(x, y, bw, row), auditionOpen ? "彈反音效 parry sounds   −" : "彈反音效 parry sounds   +", auditionOpen))
		{
			auditionOpen = !auditionOpen;
		}
		y += row;
		if (auditionOpen)
		{
			DrawAudition(new Rect(x - 60 * s, y, bw + 120 * s, h - y - 50 * s), s);
		}
		GUI.Label(new Rect(0, h - 44 * s, w, 34 * s), "Tab / Esc   ·   返回 back", smallStyle);
	}

	void DrawAudition(Rect area, float s)
	{
		float rowH = 38 * s;
		float y = area.y;
		GUI.Label(new Rect(area.x, y, area.width, 30 * s), "› 試聽 plays a sound   ·   normal / precise 疊加到該彈反   ·   saved and logged 已保存並記錄", smallStyle);
		y += 42 * s;
		if (Link(new Rect(area.x, y, area.width * 0.3f, rowH), "› 原版彈反 original"))
		{
			AkSoundEngine.PostEvent("Play_SZ_SFX_Foley_Player_Block_Sword", audioObject);
			AkSoundEngine.PostEvent("Play_SZ_SFX_Foley_Enemy_Attack_Sword_Whoosh", audioObject);
		}
		if (Link(new Rect(area.x + area.width * 0.3f, y, area.width * 0.35f, rowH), "普通含原版 normal: original", sound.normalOriginal))
		{
			sound.normalOriginal = !sound.normalOriginal;
			SaveSoundSettings();
		}
		if (Link(new Rect(area.x + area.width * 0.65f, y, area.width * 0.35f, rowH), "精準含原版 precise: original", sound.preciseOriginal))
		{
			sound.preciseOriginal = !sound.preciseOriginal;
			SaveSoundSettings();
		}
		y += rowH;
		float listH = area.height - (y - area.y) - 2 * rowH - 10 * s;
		auditionScroll = GUI.BeginScrollView(new Rect(area.x, y, area.width, Mathf.Max(rowH, listH)), auditionScroll,
			new Rect(0, 0, area.width - 4, AuditionEvents.Length * rowH), false, false, GUIStyle.none, GUIStyle.none);
		for (int i = 0; i < AuditionEvents.Length; i++)
		{
			string e = AuditionEvents[i];
			string shortName = e.Replace("Play_SZ_SFX_Foley_", "").Replace("Play_SZ_SFX_", "").Replace("_", " ").ToLowerInvariant();
			if (Link(new Rect(0, i * rowH, area.width * 0.6f, rowH), "› " + shortName))
			{
				AkSoundEngine.PostEvent(e, audioObject);
			}
			bool inN = sound.normalExtra.Contains(e);
			bool inP = sound.preciseExtra.Contains(e);
			if (Link(new Rect(area.width * 0.6f, i * rowH, area.width * 0.2f, rowH), "普通 normal", inN))
			{
				if (inN) sound.normalExtra.Remove(e); else sound.normalExtra.Add(e);
				SaveSoundSettings();
			}
			if (Link(new Rect(area.width * 0.8f, i * rowH, area.width * 0.2f, rowH), "精準 precise", inP))
			{
				if (inP) sound.preciseExtra.Remove(e); else sound.preciseExtra.Add(e);
				SaveSoundSettings();
			}
		}
		GUI.EndScrollView();
		y = area.yMax - 2 * rowH;
		GUI.Label(new Rect(area.x, y, area.width * 0.35f, rowH), "普通彈反悶一點 muffle the normal parry", smallStyle);
		float nb = GUI.HorizontalSlider(new Rect(area.x + area.width * 0.36f, y + rowH * 0.45f, area.width * 0.4f, 12), Mathf.Max(0f, sound.normalBreathRate), 0f, 4f, sliderStyle, thumbStyle);
		if (Mathf.Abs(nb - Mathf.Max(0f, sound.normalBreathRate)) > 0.01f)
		{
			sound.normalBreathRate = nb;
			ApplyEmitterRtpc();
			SaveSoundSettings();
		}
		y += rowH;
		if (Link(new Rect(area.x, y, area.width * 0.5f, rowH), "› 聽普通彈反 hear the normal parry"))
		{
			PlayParrySound(new EnemyAttack { type = AttackType.Sword }, false);
		}
		if (Link(new Rect(area.x + area.width * 0.5f, y, area.width * 0.5f, rowH), "› 聽精準彈反 hear the precise parry"))
		{
			PlayParrySound(new EnemyAttack { type = AttackType.Sword }, true);
		}
	}

	void CompleteRating(double now)
	{
		bool pref = AsksPreference();
		log.Rating(blockId, Label(), preciseHalf * 1000.0, pilot, participantCode, WindupLabel(), lastEndReason,
			ratings[0], ratings[1], ratings[2], DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
			studyMode ? ratings[3].ToString(CultureInfo.InvariantCulture) : "", pref ? preferenceChoice.ToString(CultureInfo.InvariantCulture) : "",
			studyRoundActive ? studyRound.ToString(CultureInfo.InvariantCulture) : "", studyMode ? studyOrder : "", StudyModeLabel());
		LogEvent(now, "ratings", "satisfaction=" + ratings[0] + ";frustration=" + ratings[1] + ";engagement=" + ratings[2] +
			(studyMode ? ";forgiving=" + ratings[3] : "") + (pref ? ";preference=" + preferenceChoice : ""));
		StudyAfterRating(now);
		phase = Phase.Ended;
		resultsCard = pendingResults;
		ShowMenu("");
	}

	// ------------------------------------------------------------------ screenshot tour (developer check)
	// Started with -researchTour. Walks through every screen by itself: code entry, the whole tutorial (the bot
	// plays it), the title, the menu, settings, a short round and the rating; saves screenshots to <log folder>/tour/.
	// Pilot data only. The tour bypasses the real keyboard, so key handling must be checked by a person.

	bool tour;
	int tourHoldShots;
	bool tourFail;
	bool tourFailDone;
	bool tourSpecials;
	int tourStage;
	double tourNext;
	double tourStarted;
	string tourDir;
	int shotIndex;
	int tourHitShots;
	readonly List<KeyValuePair<double, string>> tourShots = new List<KeyValuePair<double, string>>();

	void Shot(string name)
	{
		if (!tour || tourDir == null)
		{
			return;
		}
		Directory.CreateDirectory(tourDir);
		ScreenCapture.CaptureScreenshot(Path.Combine(tourDir, (++shotIndex).ToString("00") + "_" + name + ".png"));
	}

	void TourShotSoon(double now, double delay, string name)
	{
		if (!tour)
		{
			return;
		}
		tourShots.Add(new KeyValuePair<double, string>(now + delay, name));
	}

	/// <summary>Drives the tour. Returns true when the bot may run (start or continue the round).</summary>
	bool TourStep(double now)
	{
		for (int i = tourShots.Count - 1; i >= 0; i--)
		{
			if (now >= tourShots[i].Key)
			{
				Shot(tourShots[i].Value);
				tourShots.RemoveAt(i);
			}
		}
		if (tourStage > 0 && now - tourStarted > 900.0)
		{
			Application.Quit();
		}
		switch (tourStage)
		{
		case 0:
			phase = Phase.CodeEntry;
			codeInput = "P01";
			tourStarted = now;
			tourDir = Path.Combine(logRoot, "_tour_code_entry");
			TourShotSoon(now, 0.8, "code_entry");
			tourNext = now + 1.8;
			tourStage = 1;
			return false;
		case 1:
			if (now < tourNext) return false;
			autotestStarted = true;
			pilot = true;
			botRng = new System.Random(12345);
			OpenSession("tour");
			tourDir = Path.Combine(log.Folder, "tour");
			tourStage = 2;
			return true;
		case 2:
			// the bot plays the tutorial; wait for the title
			if (phase == Phase.Title)
			{
				TourShotSoon(now, 3.0, "title_1");
				TourShotSoon(now, 4.4, "title_2");
				TourShotSoon(now, 6.5, "title_3");
				tourStage = 3;
			}
			return true;
		case 3:
			if (phase == Phase.Menu)
			{
				tourNext = now + 0.8;
				tourStage = 4;
			}
			return true;
		case 4:
			if (now < tourNext) return true;
			TourShotSoon(now, 0.2, "menu");
			tourNext = now + 0.8;
			tourStage = 41;
			return true;
		case 41:
			if (now < tourNext) return true;
			settingsOpen = true;
			auditionOpen = true;
			TourShotSoon(now, 0.5, "settings_and_audition");
			tourNext = now + 1.0;
			tourStage = 5;
			return true;
		case 5:
			if (now < tourNext) return true;
			auditionOpen = false;
			researcherOpen = true;
			TourShotSoon(now, 0.5, "researcher_panel");
			tourNext = now + 1.0;
			tourStage = 6;
			return true;
		case 6:
			if (now < tourNext) return true;
			settingsOpen = false;
			researcherOpen = false;
			specialsEnabled = tourSpecials;
			counterEnabled = tourSpecials;
			attacksPerBlock = 40;
			StartBlock(now);
			tourStage = 7;
			return true;
		case 7:
			if (phase != Phase.Running) return true;
			tourNext = now;
			foreach (double sec in new[] { 2.5, 4.5, 6.5 })
			{
				TourShotSoon(now, sec, "round_" + sec.ToString("0.0", CultureInfo.InvariantCulture) + "s");
			}
			tourStage = 8;
			return true;
		case 8:
			if (phase == Phase.Running && now - tourNext >= 8.0)
			{
				quitAskUntil = now + 2.0;
				TourShotSoon(now, 0.3, "quit_prompt");
				tourStage = 9;
			}
			return true;
		case 9:
			if (phase == Phase.Rating)
			{
				TourShotSoon(now, 0.5, "rating");
				tourNext = now + 1.2;
				tourStage = 10;
			}
			return true;
		case 10:
			if (now < tourNext) return true;
			ratings = new[] { 4, 2, 5 };
			ratingStep = 3;
			CompleteRating(now);
			TourShotSoon(now, 0.6, "results");
			tourNext = now + 1.5;
			tourStage = 11;
			return true;
		case 11:
			if (now >= tourNext)
			{
				Application.Quit();
			}
			return true;
		}
		return true;
	}

	/// <summary>Called on a hit and on a stagger so the tour photographs the feedback.</summary>
	void TourFeedbackShot(double now, string what)
	{
		if (!tour || tourHitShots >= 4)
		{
			return;
		}
		tourHitShots++;
		TourShotSoon(now, 0.12, what);
	}
}
