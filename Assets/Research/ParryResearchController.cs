// Research-mode addition (not part of the original game *Finding*).
//
// Runs only in the scene "ParryResearch" (a copy of the original scene). It switches off the
// original breathing and timeline scripts and replaces them with a parry practice loop:
//  - the enemy attacks in strings (combos) of 1-4 hits with randomly varying intervals,
//    mixing arrows (2 s wind-up) and sword strikes (1 s wind-up), reusing the original rings
//    and sounds; several rings can be in flight at once;
//  - Space = guard, active at once for guardActive seconds (normal parry if an attack lands
//    while it is up);
//  - a press within +/- the precise half-window of an impact = precise parry (the study
//    variable). As in Sekiro (Fextralife, Deflection page), pressing again soon after a
//    previous press shrinks the precise window; the penalty clears after mashWindow seconds
//    without a press, or at once after a precise parry;
//  - parrying every hit of a string precisely staggers the enemy for staggerDuration seconds;
//  - energy (0-30) is both the attack resource and health; holding the left mouse button
//    charges an attack that releases full groups of 10 energy as damage;
//  - every key press, attack and game event is written to CSV (see ResearchLogger).
//
// All timings use ResearchClock and the raw input poller, not Unity frame time.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using DG.Tweening;
using Shapes;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public partial class ParryResearchController : MonoBehaviour
{
	public const string SceneName = "ParryResearch";

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	static void Boot()
	{
		if (SceneManager.GetActiveScene().name != SceneName)
		{
			return;
		}
		if (FindObjectOfType<ParryResearchController>() != null)
		{
			return;
		}
		new GameObject("ParryResearchController").AddComponent<ParryResearchController>();
	}

	[Header("Conditions: precise parry half-window (ms each side of impact)")]
	public float[] preciseHalfWindowMs = { 30f, 60f, 120f };
	public string[] conditionLabels = { "narrow", "medium", "wide" };

	[Header("Guard")]
	public float guardActive = 0.5f;
	[Tooltip("Presses within this many seconds of the previous press count as repeated presses.")]
	public float mashWindow = 0.5f;
	[Tooltip("Precise window multiplier by number of recent presses (0, 1, 2, 3+).")]
	public float[] mashFactors = { 1f, 2f / 3f, 1f / 3f, 0f };

	[Header("Enemy strings (combos)")]
	public float arrowStartup = 2f;
	public float swordStartup = 1f;
	[Range(0f, 1f)]
	public float swordProbability = 0.5f;
	[Tooltip("Off: the original wind-ups (sword 1 s, arrow 2 s, chosen with swordProbability). On: every attack draws its " +
		"wind-up from U(windupMin, windupMax); wind-ups up to swordStartup use the sword sound and longer ones the arrow " +
		"sound, started part-way so that the sound still ends at the impact.")]
	public bool continuousWindup = true; // default from v6
	public float windupMin = 0.5f;
	public float windupMax = 2f;
	public int comboMin = 2;
	public int comboMax = 6;
	[Tooltip("Time between impacts inside a string, uniform random in [min, max].")]
	public float hitIntervalMin = 0.35f;
	public float hitIntervalMax = 0.9f;
	[Tooltip("Pause after the last impact of a string before the next string starts its wind-up.")]
	public float stringPauseMin = 0.3f;
	public float stringPauseMax = 1f;
	public float staggerDuration = 3f;
	[Tooltip("A string must have at least this many hits for a perfect parry of it to stagger the enemy.")]
	public int staggerMinHits = 2;
	public float firstAttackDelay = 1.5f;
	public int attacksPerBlock = 100;
	public int enemyMaxHP = 100;

	[Header("Player")]
	public int startEnergy = 10;
	public int maxEnergy = 30;
	public int preciseGain = 2;
	public int normalGain = 0;
	public int hitLoss = 5;
	public int attackUnit = 10;
	public float chargeMin = 2f;
	public float chargeFull = 3f;
	public float deathPause = 2f;

	[Header("Presentation")]
	public float rotateDegPerSec = 12f;
	public float bossDiscLerpPerSec = 0.6f;
	public float bossDiscColorTween = 4f;
	public float breathRateRtpc = 0.5f;
	public string musicState = "S04_BossCombat";
	[Tooltip("Particle lifetimes in seconds. The original prefabs last 10 s (precise, attack) and 5 s (hit); " +
		"their own colour-over-lifetime fade is kept, only compressed into the shorter time.")]
	public float preciseParticleSeconds = 1.2f;
	public float hitParticleSeconds = 0.8f;
	public float attackParticleSeconds = 2.5f;
	public bool useRawInput = true;
	public bool vSync = true;

	enum Phase
	{
		CodeEntry,
		Title,
		Menu,
		Running,
		Rating,
		Ended
	}

	enum AttackType
	{
		Arrow,
		Sword
	}

	enum Outcome
	{
		Pending,
		Precise,
		Normal,
		Hit
	}

	class EnemyAttack
	{
		public int index;
		public int stringId;
		public int stringPos;
		public int stringLen;
		public AttackType type;
		public double startup;
		public int cueSeekMs;
		public uint cuePlayingId;
		public AttackKind kind;
		public bool afterStagger;
		public double spawnT;
		public double landT;
		public double prevLandT = double.NaN;
		public bool spawned;
		public bool landChecked;
		public GameObject ring;
		public Vector3 ringScale0;
		public Outcome outcome = Outcome.Pending;
		public double resolveT = double.NaN;
		public double acceptedPressT = double.NaN;
		public double acceptedHalf = double.NaN;
		public double firstPressT = double.NaN;
		public int guardPresses;
		public string stateAtLand = "";
	}

	// Original scene objects
	TickTimeline tick;
	BreathManager breath;
	VisualManager vm;
	Text infoText;
	Disc bossDisc;
	Material bossMat;
	EnergyTriangle triangle;
	GameObject audioObject;

	RawInputPoller raw;
	ResearchLogger log;
	readonly List<ResearchKeyEvent> pending = new List<ResearchKeyEvent>();
	readonly List<EnemyAttack> queue = new List<EnemyAttack>();
	readonly List<EnemyAttack> liveRings = new List<EnemyAttack>();
	readonly List<double> recentPresses = new List<double>();

	// Block state
	Phase phase = Phase.Menu;
	int condition = 1;
	bool pilot = true;
	int blockId;
	int seed;
	System.Random rng;
	double preciseHalf;
	int scheduledCount;
	int resolvedCount;
	EnemyAttack previous;
	double lastScheduledLand = double.NaN;
	double blockStartT;
	int frameCount;
	double sumDt;
	double maxDt;
	int[] outcomeCounts = new int[4];

	// String state
	int stringId;
	int stringLen;
	int stringResolved;
	bool stringAllPrecise;
	double stringLastLand;
	int staggers;

	// Player state
	int energy;
	bool alive = true;
	int life = 1;
	double respawnAt = double.NaN;
	double lastGuardPress = double.NegativeInfinity;
	double guardUntil = double.NegativeInfinity;
	bool charging;
	double chargeStart;
	bool attackHeld;
	bool needRelease;

	// Enemy state
	int enemyHP;
	int enemyRound = 1;
	int deaths;
	int enemyDefeats;

	void Awake()
	{
		tick = FindObjectOfType<TickTimeline>();
		breath = FindObjectOfType<BreathManager>();
		vm = FindObjectOfType<VisualManager>();

		GameObject square = null;
		if (tick != null)
		{
			infoText = tick.textInfo;
			square = tick.line;
			audioObject = tick.gameObject;
			tick.enabled = false;
		}
		if (breath != null)
		{
			bossDisc = breath.target;
			bossMat = breath.m;
			breath.enabled = false;
			if (bossDisc != null)
			{
				// The disc and the player shape both sat at z = 0, so a full-size disc could hide the
				// triangle. Push the disc slightly behind so the triangle and rings always draw on top.
				Vector3 p = bossDisc.transform.position;
				bossDisc.transform.position = new Vector3(p.x, p.y, p.z + 1f);
			}
		}
		if (audioObject == null)
		{
			audioObject = gameObject;
		}
		if (vm != null)
		{
			vm.SetOffHeadponeText();
		}

		var triGo = new GameObject("EnergyTriangle");
		if (square != null)
		{
			triGo.transform.position = square.transform.position;
			square.SetActive(false);
		}
		triangle = triGo.AddComponent<EnergyTriangle>();
		triangle.Build();
		// v8: the original's centre figure is a square of side 2 (corners 1.41 from the centre); the
		// triangle is enlarged to a similar visual size.
		triGo.transform.localScale = Vector3.one * shapeScale;

		Cursor.visible = false;
		QualitySettings.vSyncCount = vSync ? 1 : 0;
		Application.targetFrameRate = vSync ? -1 : 1000;

		AkSoundEngine.SetRTPCValue("BreathRate", breathRateRtpc);
		// v8: the same start as the original's intro: drone and rain; music joins when the tutorial begins.
		AkSoundEngine.PostEvent("Play_SZ_SFX_Intro_AMB_Drone", audioObject);
		AkSoundEngine.PostEvent("Play_SZ_SFX_P1_AMB_Rain", audioObject);
		AkSoundEngine.SetState("Music_State", "S01_ThunderRain");

		autotest = Array.IndexOf(Environment.GetCommandLineArgs(), "-researchAutotest") >= 0;
		tour = Array.IndexOf(Environment.GetCommandLineArgs(), "-researchTour") >= 0;
		autotest |= tour;
		tourFail = Array.IndexOf(Environment.GetCommandLineArgs(), "-researchTourFail") >= 0;
		tourSpecials = Array.IndexOf(Environment.GetCommandLineArgs(), "-researchTourSpecials") >= 0;
		tour |= tourSpecials;
		autotest |= tourSpecials;
		if (Array.IndexOf(Environment.GetCommandLineArgs(), "-researchContinuousWindup") >= 0)
		{
			continuousWindup = true;
		}
		raw = new RawInputPoller();
		bool windows = Application.platform == RuntimePlatform.WindowsPlayer || Application.platform == RuntimePlatform.WindowsEditor;
		if (useRawInput && windows)
		{
			raw.Start();
		}

		energy = startEnergy;
		enemyHP = enemyMaxHP;
		InitV6();
		InitSfx();
		if (Array.IndexOf(Environment.GetCommandLineArgs(), "-researchRingCompare") >= 0)
		{
			BeginRingCompare();
			return;
		}
		ApplyBossDiscColor(true);
		if (autotest && !tour)
		{
			OpenSession("autotest");
		}
		else
		{
			BeginCodeEntry();
		}
	}

	void OnDestroy()
	{
		if (phase == Phase.Running)
		{
			EndBlock(ResearchClock.Now, "quit");
		}
		if (log != null)
		{
			LogEvent(ResearchClock.Now, "session_end", "");
			log.Dispose();
			log = null;
		}
		if (raw != null)
		{
			raw.Dispose();
			raw = null;
		}
	}

	// ------------------------------------------------------------------ main loop

	void Update()
	{
		raw.acceptInput = Application.isFocused && !autotest;
		pending.Clear();
		if (raw.Active)
		{
			raw.Drain(pending);
		}
		else if (!DrainWebInput(pending))
		{
			double ft = ResearchClock.Now;
			AddFrameEvent(Input.GetKeyDown(KeyCode.Space), ResearchKey.Guard, true, ft);
			AddFrameEvent(Input.GetKeyUp(KeyCode.Space), ResearchKey.Guard, false, ft);
			AddFrameEvent(Input.GetMouseButtonDown(0), ResearchKey.Attack, true, ft);
			AddFrameEvent(Input.GetMouseButtonUp(0), ResearchKey.Attack, false, ft);
		}
		double now = ResearchClock.Now;
		MeasureFps();
		Cursor.visible = phase != Phase.Running && !autotest;
		if (autotest)
		{
			AutotestStep(now);
		}
		pending.Sort((a, b) => a.time.CompareTo(b.time));

		HandleMenuKeys(now);
		TitleTick(now);
		TutorialTick(now);
		TutorialSkipCheck(now);
		StudyCheckSkip(now);

		foreach (var e in pending)
		{
			if (phase == Phase.Running)
			{
				Advance(e.time);
			}
			lastInputT = Math.Max(lastInputT, e.time);
			HandleKey(e, now);
		}
		if (phase == Phase.Running)
		{
			IdleCheck(now);
			Advance(now);
			frameCount++;
			sumDt += Time.unscaledDeltaTime;
			maxDt = Math.Max(maxDt, Time.unscaledDeltaTime);
		}

		UpdateVisuals(now);
	}

	// ------------------------------------------------------------------ autotest (developer check only)
	// Started with the command-line flag -researchAutotest. A simple bot presses guard around each
	// impact (sometimes early, sometimes not at all, sometimes mashing) and charges an attack during
	// staggers, so that scheduling, stagger, death and logging can be checked without a person.
	// Logs from autotest runs are marked pilot and are never study data.

	bool autotest;
	bool autotestStarted;
	double botChargeAfter;
	System.Random botRng;
	readonly HashSet<int> botPlanned = new HashSet<int>();
	readonly List<ResearchKeyEvent> botEvents = new List<ResearchKeyEvent>();

	void AutotestStep(double now)
	{
		if (tour && !TourStep(now))
		{
			return;
		}
		if (!autotestStarted)
		{
			autotestStarted = true;
			pilot = true;
			attacksPerBlock = 80;
			botRng = new System.Random(12345);
			StartBlock(now);
			return;
		}
		if (phase == Phase.Ended && !tour)
		{
			Application.Quit();
			return;
		}
		foreach (var a in queue)
		{
			if (!a.spawned || botPlanned.Contains(a.index))
			{
				continue;
			}
			botPlanned.Add(a.index);
			double r = botRng.NextDouble();
			if (a.kind == AttackKind.Blue)
			{
				// v7: both keys; the guard key is the second one down
				double tb = a.landT + Gauss(0.03);
				botEvents.Add(new ResearchKeyEvent { key = ResearchKey.Attack, down = true, time = tb - 0.06, source = "bot" });
				botEvents.Add(new ResearchKeyEvent { key = ResearchKey.Guard, down = true, time = tb, source = "bot" });
				botEvents.Add(new ResearchKeyEvent { key = ResearchKey.Guard, down = false, time = tb + 0.08, source = "bot" });
				botEvents.Add(new ResearchKeyEvent { key = ResearchKey.Attack, down = false, time = tb + 0.1, source = "bot" });
				if (tutorialActive)
				{
					BotPress(ResearchKey.Attack, tb + 0.2);
				}
				continue;
			}
			if (a.kind == AttackKind.Red)
			{
				double tr = a.landT + Gauss(0.03);
				if (tour && tourHoldShots < 2)
				{
					tourHoldShots++;
					TourShotSoon(ResearchClock.Now, Math.Max(0.1, tr - 0.3 - ResearchClock.Now), "red_hold");
					TourShotSoon(ResearchClock.Now, Math.Max(0.2, tr + 0.12 - ResearchClock.Now), "red_burst");
				}
				botEvents.Add(new ResearchKeyEvent { key = ResearchKey.Guard, down = true, time = tr - 1.3, source = "bot" });
				botEvents.Add(new ResearchKeyEvent { key = ResearchKey.Guard, down = false, time = tr, source = "bot" });
				if (tutorialActive)
				{
					BotPress(ResearchKey.Attack, tr + 0.15);
				}
				continue;
			}
			if (tutorialActive)
			{
				BotPress(ResearchKey.Guard, a.landT + Gauss(0.02));
				BotPress(ResearchKey.Attack, a.landT + 0.15);
				continue;
			}
			if (r < 0.70)
			{
				BotPress(ResearchKey.Guard, a.landT + Gauss(0.035));
				if (counterEnabled && botRng.NextDouble() < 0.4)
				{
					BotPress(ResearchKey.Attack, a.landT + 0.15);
				}
			}
			else if (r < 0.80)
			{
				BotPress(ResearchKey.Guard, a.landT - 0.3);
			}
			else if (r < 0.85)
			{
				BotPress(ResearchKey.Guard, a.landT - 0.25);
				BotPress(ResearchKey.Guard, a.landT - 0.12);
				BotPress(ResearchKey.Guard, a.landT);
			}
		}
		if (tutorialActive && CurrentStep.type == "attack" && !charging && energy >= attackUnit && now >= botChargeAfter && now >= stepStartT + 1.0)
		{
			// hold long enough for exactly the number of groups the step asks for
			double hold = CurrentStep.groups == 1 ? 2.3 : 3.3;
			if (tourFail && !tourFailDone && tutorialStep == 1)
			{
				hold = 3.3; // developer check of the death picture: a wrong strike in the first attack module
				tourFailDone = true;
			}
			BotCharge(now + 0.05, hold);
			botChargeAfter = now + hold + 1.5;
		}
		botEvents.Sort((x, y) => x.time.CompareTo(y.time));
		while (botEvents.Count > 0 && botEvents[0].time <= now)
		{
			pending.Add(botEvents[0]);
			botEvents.RemoveAt(0);
		}
	}

	void BotPress(ResearchKey key, double t)
	{
		botEvents.Add(new ResearchKeyEvent { key = key, down = true, time = t, source = "bot" });
		botEvents.Add(new ResearchKeyEvent { key = key, down = false, time = t + 0.08, source = "bot" });
	}

	void BotCharge(double start, double hold)
	{
		botEvents.Add(new ResearchKeyEvent { key = ResearchKey.Attack, down = true, time = start, source = "bot" });
		botEvents.Add(new ResearchKeyEvent { key = ResearchKey.Attack, down = false, time = start + hold, source = "bot" });
	}

	double Gauss(double sd)
	{
		double u1 = 1.0 - botRng.NextDouble();
		double u2 = botRng.NextDouble();
		return sd * Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Sin(2.0 * Math.PI * u2);
	}

	void AddFrameEvent(bool happened, ResearchKey key, bool down, double t)
	{
		if (happened)
		{
			pending.Add(new ResearchKeyEvent { key = key, down = down, time = t, source = "frame" });
		}
	}

	void HandleMenuKeys(double now)
	{
		if (phase == Phase.Running)
		{
			// v8: no pause and no settings during a round. Esc twice ends the round (data are kept).
			if (Pressed(KeyCode.Escape, 0x1B) && !tutorialActive)
			{
				if (quitAskUntil > now)
				{
					EndBlock(now, "quit_midround");
					quitAskUntil = 0;
				}
				else
				{
					quitAskUntil = now + 3.0;
				}
			}
			return;
		}
		if (phase == Phase.Rating)
		{
			HandleRatingKeys(now);
			return;
		}
		if (phase == Phase.CodeEntry)
		{
			if (EnterPressed())
			{
				TryConfirmCode(); // v8: also read from the physical key, because an input method can swallow Enter
			}
			return;
		}
		if (phase != Phase.Menu && phase != Phase.Ended)
		{
			return;
		}
		if (studyMode && !studyFree && StudyMenuKeys(now))
		{
			return; // v20: the study menu has nothing to choose
		}
		if (Pressed(KeyCode.Tab, 0x09))
		{
			settingsOpen = !settingsOpen;
			researcherOpen = false;
			return;
		}
		if (Pressed(KeyCode.Escape, 0x1B))
		{
			// v8.1: Tab opens settings; Esc goes back one level, and from the menu it leaves the game (asked once)
			if (researcherOpen)
			{
				researcherOpen = false;
			}
			else if (settingsOpen)
			{
				settingsOpen = false;
			}
			else if (menuQuitAskUntil > now)
			{
				Application.Quit();
			}
			else
			{
				menuQuitAskUntil = now + 3.0;
			}
			return;
		}
		if (settingsOpen)
		{
			return;
		}
		if (Pressed(KeyCode.T, 0x54))
		{
			StartTutorial(now);
			return;
		}
		if (Application.platform == RuntimePlatform.WebGLPlayer && Pressed(KeyCode.D, 0x44))
		{
			DownloadData();
			return;
		}
		for (int i = 0; i < preciseHalfWindowMs.Length && i < 3; i++)
		{
			if (Pressed(KeyCode.Alpha1 + i, 0x31 + i) | Pressed(KeyCode.Keypad1 + i, 0x61 + i))
			{
				condition = i;
			}
		}
		if (Pressed(KeyCode.S, 0x53))
		{
			specialsEnabled = !specialsEnabled;
		}
		if (Pressed(KeyCode.C, 0x43))
		{
			counterEnabled = !counterEnabled;
		}
		if (EnterPressed())
		{
			StartBlock(now);
		}
	}

	// ------------------------------------------------------------------ v8 key helpers

	readonly double[] keyAcceptT = new double[256];

	/// <summary>
	/// A key press seen either by the physical key poller (works under an input method) or by Unity.
	/// A second sighting of the same press within 0.2 s is ignored.
	/// </summary>
	bool Pressed(KeyCode kc, int vk)
	{
		bool hit = Input.GetKeyDown(kc);
		if (raw != null && raw.Active && raw.ConsumeEdge(vk))
		{
			hit = true;
		}
		if (!hit)
		{
			return false;
		}
		double n = ResearchClock.Now;
		if (n - keyAcceptT[vk & 255] < 0.2)
		{
			return false;
		}
		keyAcceptT[vk & 255] = n;
		return true;
	}

	bool EnterPressed()
	{
		bool a = Pressed(KeyCode.Return, 0x0D);
		bool b = Input.GetKeyDown(KeyCode.KeypadEnter);
		return a || b;
	}

	void HandleRatingKeys(double now)
	{
		int items = RatingItems();
		int total = RatingTotalSteps();
		for (int v = 1; v <= 5; v++)
		{
			if (Pressed(KeyCode.Alpha0 + v, 0x30 + v) | Pressed(KeyCode.Keypad0 + v, 0x60 + v))
			{
				if (ratingStep >= items)
				{
					// the last question of the study (which window felt best) takes 1 to 3
					if (v <= 3)
					{
						preferenceChoice = v;
						ratingStep++;
					}
				}
				else
				{
					ratings[ratingStep] = v;
					ratingStep++;
				}
				break;
			}
		}
		if (Pressed(KeyCode.Backspace, 0x08) && ratingStep > 0)
		{
			ratingStep--;
		}
		if (ratingStep >= total)
		{
			CompleteRating(now);
		}
	}

	// ------------------------------------------------------------------ v8 idle log and quit prompt

	// v8.2: blue needs both keys pressed together: the first key may have been down at most this long. A key held longer is an
	// ordinary guard or a charge, so Space still guards while the attack key charges.
	public float blueSimultaneity = 0.15f;
	double attackDownT = double.NegativeInfinity;
	double lastInputT;
	double quitAskUntil;
	double menuQuitAskUntil;
	public float idleSeconds = 15f;

	void IdleCheck(double now)
	{
		if (autotest)
		{
			return;
		}
		double since = Math.Max(lastInputT, blockStartT);
		if (since > idleSince)
		{
			if (idleLogged > 0)
			{
				LogEvent(since, "idle_end", "silent_s=" + F(since - idleSince) + ";idle_logs=" + idleLogged);
			}
			idleSince = since;
			idleLogged = 0;
		}
		if (now >= idleSince + idleSeconds * (idleLogged + 1))
		{
			idleLogged++;
			LogEvent(now, "idle", "no_input_s=" + F(now - idleSince) + ";count=" + idleLogged);
		}
	}

	double idleSince;
	int idleLogged;

	// ------------------------------------------------------------------ timeline

	/// <summary>Process every scheduled thing that is due at or before time t, in time order.</summary>
	void Advance(double t)
	{
		for (int step = 0; step < 10000 && phase == Phase.Running; step++)
		{
			double next = double.PositiveInfinity;
			int which = -1;
			EnemyAttack target = null;
			if (!alive && respawnAt <= t && respawnAt < next)
			{
				next = respawnAt;
				which = 0;
			}
			if (alive)
			{
				foreach (var a in queue)
				{
					if (!a.spawned)
					{
						if (a.spawnT <= t && a.spawnT < next)
						{
							next = a.spawnT;
							which = 1;
							target = a;
						}
						continue;
					}
					if (!a.landChecked && a.landT <= t && a.landT < next)
					{
						next = a.landT;
						which = 2;
						target = a;
					}
					double deadline = a.landT + preciseHalf;
					if (deadline <= t && deadline < next)
					{
						next = deadline;
						which = 3;
						target = a;
					}
				}
			}
			if (charging && chargeStart + chargeFull <= t && chargeStart + chargeFull < next)
			{
				next = chargeStart + chargeFull;
				which = 4;
			}
			if (which < 0)
			{
				return;
			}
			switch (which)
			{
			case 0:
				Respawn(next);
				break;
			case 1:
				Spawn(target, next);
				break;
			case 2:
				LandCheck(target, next);
				break;
			case 3:
				Resolve(target, Outcome.Hit, next);
				break;
			case 4:
				Fire(GroupsAvailable(), next, "auto");
				break;
			}
		}
	}

	/// <summary>
	/// Schedule a new string. No wind-up of the string starts before earliestSpawn, so nothing
	/// appears during a pause or a stagger; the first impact is as early as that allows.
	/// </summary>
	void ScheduleString(double earliestSpawn, bool afterStagger)
	{
		int remaining = attacksPerBlock - scheduledCount;
		if (remaining <= 0 || tutorialActive && !tutorialAttacksOn)
		{
			return;
		}
		if (tutorialActive && earliestSpawn < tutorialHoldUntil)
		{
			earliestSpawn = tutorialHoldUntil; // v8.2: time to read the new text before anything attacks
		}
		stringId++;
		stringLen = Math.Min(remaining, rng.Next(comboMin, comboMax + 1));
		if (tutorialActive)
		{
			stringLen = 1;
		}
		stringResolved = 0;
		stringAllPrecise = true;
		stringPreciseCount = 0;
		var kinds = DrawKinds(stringLen);

		var types = new AttackType[stringLen];
		var startups = new double[stringLen];
		var offsets = new double[stringLen];
		double firstLand = double.NegativeInfinity;
		for (int i = 0; i < stringLen; i++)
		{
			DrawAttack(out types[i], out startups[i]);
			if (kinds[i] == AttackKind.Red)
			{
				startups[i] = RedWindup();
			}
			else if (kinds[i] == AttackKind.Blue)
			{
				startups[i] = blueWindupMin + rng.NextDouble() * (blueWindupMax - blueWindupMin); // v8.10
			}
			double gap = hitIntervalMin + rng.NextDouble() * (hitIntervalMax - hitIntervalMin);
			if (i > 0 && kinds[i] == AttackKind.Red)
			{
				// v8: a red attack needs Space held for redHoldSeconds first, so it must come late enough after the
				// previous hit for the player to react to its ring and start holding.
				gap = Math.Max(gap, redHoldSeconds + redReactionSeconds);
				// v8.7: nothing else is on screen while a red attack is: it appears only after the previous hit has landed
				gap = Math.Max(gap, startups[i] + redIsolationMargin);
			}
			if (i > 0 && kinds[i - 1] == AttackKind.Red)
			{
				// v8.7: and the next attack appears only after the red one has landed
				gap = Math.Max(gap, startups[i]);
			}
			offsets[i] = i == 0 ? 0.0 : offsets[i - 1] + gap;
			firstLand = Math.Max(firstLand, earliestSpawn + startups[i] - offsets[i]);
		}

		double prev = lastScheduledLand;
		for (int i = 0; i < stringLen; i++)
		{
			var a = new EnemyAttack();
			a.index = ++scheduledCount;
			a.stringId = stringId;
			a.stringPos = i + 1;
			a.stringLen = stringLen;
			a.type = types[i];
			a.startup = startups[i];
			a.kind = kinds[i];
			a.afterStagger = afterStagger && i == 0;
			a.landT = firstLand + offsets[i];
			a.spawnT = a.landT - a.startup;
			a.prevLandT = prev;
			prev = a.landT;
			queue.Add(a);
		}
		lastScheduledLand = prev;
		stringLastLand = prev;
		queue.Sort((x, y) => x.landT.CompareTo(y.landT));
	}

	/// <summary>
	/// Choose one attack's type and wind-up. Fixed mode: the original pair (sword 1 s / arrow 2 s).
	/// Continuous mode: wind-up uniform in [windupMin, windupMax]; the type only decides which original
	/// sound family is used (short wind-ups sound like the sword, long ones like the arrow).
	/// </summary>
	void DrawAttack(out AttackType type, out double startup)
	{
		if (continuousWindup)
		{
			startup = windupMin + rng.NextDouble() * (windupMax - windupMin);
			type = startup <= swordStartup ? AttackType.Sword : AttackType.Arrow;
			return;
		}
		type = rng.NextDouble() < swordProbability ? AttackType.Sword : AttackType.Arrow;
		startup = type == AttackType.Sword ? swordStartup : arrowStartup;
	}

	void Spawn(EnemyAttack a, double t)
	{
		a.spawned = true;
		if (vm != null && vm.arrow != null)
		{
			a.ring = Instantiate(vm.arrow, vm.transform.position, Quaternion.identity);
			a.ringScale0 = a.ring.transform.localScale;
			var disc = a.ring.GetComponent<Disc>();
			if (disc != null)
			{
				disc.Color = RingColorFor(a, new Color(vm.originalColor.r, vm.originalColor.g, vm.originalColor.b, 1f));
			}
			liveRings.Add(a);
		}
		PostWindupCue(a);
	}

	/// <summary>
	/// Play the original wind-up sound so that it ends at the impact. The recorded sounds are made for
	/// 1 s (sword) and 2 s (arrow) wind-ups; a shorter wind-up starts the sound part-way through, so the
	/// part that leads into the impact is kept and only the beginning is cut. In fixed mode the cut is 0
	/// (as in the original). The cut also absorbs the delay between the scheduled spawn time and the frame
	/// that actually plays it. The sound's own length and its end are logged as "cue" events for checking.
	/// </summary>
	void PostWindupCue(EnemyAttack a)
	{
		if (a.kind == AttackKind.Red)
		{
			PlaySpecialCue(a); // v8.4: only red has its own sound; blue sounds like a normal attack again
			return;
		}
		// v8.2: every attack's cue plays on its own emitter. On one shared game object the engine can drop a new
		// instance of the same event while an earlier one is still playing (combos had a cue on the first hit only).
		GameObject emitter = NextCueEmitter();
		string evt = a.type == AttackType.Sword
			? "Play_SZ_SFX_Foley_Enemy_Attack_Sword_Pre_1s"
			: "Play_SZ_SFX_Foley_Enemy_Attack_Arrow_Pre_2s";
		double nominal = a.type == AttackType.Sword ? swordStartup : arrowStartup;
		double lateBy = Math.Max(0.0, ResearchClock.Now - a.spawnT);
		a.cueSeekMs = (int)Math.Round(Math.Max(0.0, nominal - a.startup + lateBy) * 1000.0);
		uint flags = (uint)AkCallbackType.AK_EndOfEvent | (uint)AkCallbackType.AK_Duration;
		uint playing = AkSoundEngine.PostEvent(evt, emitter, flags, OnCueCallback, a);
		a.cuePlayingId = playing;
		if (playing == 0)
		{
			LogEvent(ResearchClock.Now, "cue_failed", "attack=" + a.index + ";event=" + evt);
		}
		if (playing != 0 && a.cueSeekMs > 0)
		{
			AkSoundEngine.SeekOnEvent(evt, emitter, a.cueSeekMs, false, playing);
		}
	}

	readonly GameObject[] cueEmitters = new GameObject[8];
	int cueEmitterNext;

	GameObject NextCueEmitter()
	{
		int i = cueEmitterNext++ % cueEmitters.Length;
		if (cueEmitters[i] == null)
		{
			cueEmitters[i] = new GameObject("CueEmitter" + i);
			if (audioObject != null)
			{
				cueEmitters[i].transform.position = audioObject.transform.position;
			}
		}
		return cueEmitters[i];
	}

	void OnCueCallback(object cookie, AkCallbackType type, AkCallbackInfo info)
	{
		var a = cookie as EnemyAttack;
		if (a == null || log == null)
		{
			return;
		}
		if (type == AkCallbackType.AK_Duration)
		{
			var d = info as AkDurationCallbackInfo;
			if (d != null)
			{
				LogEvent(ResearchClock.Now, "cue_duration", "attack=" + a.index + ";windup_ms=" + F(a.startup * 1000.0) +
					";seek_ms=" + a.cueSeekMs + ";sound_ms=" + F(d.fDuration));
			}
		}
		else if (type == AkCallbackType.AK_EndOfEvent)
		{
			LogEvent(ResearchClock.Now, "cue_end", "attack=" + a.index + ";windup_ms=" + F(a.startup * 1000.0) +
				";seek_ms=" + a.cueSeekMs + ";end_minus_impact_ms=" + F((ResearchClock.Now - a.landT) * 1000.0));
		}
	}

	void LandCheck(EnemyAttack a, double t)
	{
		a.landChecked = true;
		bool guardUp = t >= lastGuardPress && t < guardUntil;
		if (guardUp)
		{
			a.stateAtLand = charging ? "guard_charging" : "guard";
		}
		else if (charging)
		{
			a.stateAtLand = "charging";
		}
		else
		{
			a.stateAtLand = "idle";
		}
		if (guardUp && a.kind == AttackKind.Normal)
		{
			a.acceptedPressT = lastGuardPress;
			Resolve(a, Outcome.Normal, t);
		}
	}

	void Resolve(EnemyAttack a, Outcome outcome, double t)
	{
		a.outcome = outcome;
		a.resolveT = t;
		queue.Remove(a);
		int before = energy;
		switch (outcome)
		{
		case Outcome.Precise:
			energy = Mathf.Min(maxEnergy, energy + PreciseGainFor(a));
			lastPreciseT = t;
			lastPreciseKind = a.kind;
			counterUsed = false;
			stringPreciseCount++;
			PlayParrySound(a, true);
			if (vm != null)
			{
				SpawnParticle(vm.defenseParticle, preciseParticleSeconds);
			}
			break;
		case Outcome.Normal:
			energy = Mathf.Clamp(energy + normalGain, 0, maxEnergy);
			PlayParrySound(a, false);
			break;
		case Outcome.Hit:
			AkSoundEngine.PostEvent(a.type == AttackType.Sword
				? "Play_SZ_SFX_Foley_Enemy_Attack_Sword_Impact"
				: "Play_SZ_SFX_Foley_Enemy_Attack_Arrow_Impact", audioObject);
			SpawnHitParticle();
			if (charging)
			{
				InterruptCharge(t);
			}
			if (energy > 0)
			{
				energy = Mathf.Max(0, energy - HitLossFor(a));
			}
			else
			{
				Die(t);
			}
			break;
		}
		outcomeCounts[(int)outcome]++;
		kindOutcomes[(int)a.kind, (int)outcome]++;

		log.Attack(blockId, Label(), preciseHalf * 1000.0, pilot, a.index, a.stringId, a.stringPos, a.stringLen, life, enemyRound,
			a.type.ToString().ToLowerInvariant(), a.kind.ToString().ToLowerInvariant(), a.startup, WindupLabel(), a.cueSeekMs,
			double.IsNaN(a.prevLandT) ? double.NaN : a.landT - a.prevLandT, a.afterStagger,
			a.spawnT - blockStartT, a.landT - blockStartT,
			outcome.ToString().ToLowerInvariant(), a.resolveT - blockStartT,
			double.IsNaN(a.acceptedPressT) ? double.NaN : a.acceptedPressT - blockStartT,
			double.IsNaN(a.acceptedPressT) ? double.NaN : (a.acceptedPressT - a.landT) * 1000.0,
			double.IsNaN(a.acceptedHalf) ? double.NaN : a.acceptedHalf * 1000.0,
			double.IsNaN(a.firstPressT) ? double.NaN : (a.firstPressT - a.landT) * 1000.0,
			a.guardPresses, a.stateAtLand, before, energy, enemyHP);

		TutorialProgress(t, a, outcome, false);
		if (phase != Phase.Running)
		{
			return;
		}

		previous = a;
		resolvedCount++;
		if (resolvedCount >= attacksPerBlock)
		{
			EndBlock(t, "completed");
			return;
		}
		if (!alive)
		{
			return;
		}
		if (a.stringId == stringId)
		{
			stringResolved++;
			if (outcome != Outcome.Precise)
			{
				stringAllPrecise = false;
			}
			if (stringResolved >= stringLen)
			{
				EndString(t);
			}
		}
	}

	void EndString(double t)
	{
		bool stagger = !tutorialActive && StaggerEarned();
		LogEvent(t, "string_end", "string=" + stringId + ";len=" + stringLen + ";all_precise=" + (stagger ? 1 : 0));
		double from = Math.Max(t, stringLastLand);
		if (stagger)
		{
			staggers++;
			LogEvent(t, "enemy_stagger", "seconds=" + F(staggerDuration));
			if (autotest && energy >= attackUnit)
			{
				BotCharge(t + 0.05, botRng.NextDouble() < 0.5 ? 2.2 : 3.5);
			}
			FlashStagger();
			ScheduleString(from + staggerDuration, true);
		}
		else
		{
			double pause = stringPauseMin + rng.NextDouble() * (stringPauseMax - stringPauseMin);
			if (tutorialActive)
			{
				pause = 1.2 + rng.NextDouble() * 0.8;
			}
			ScheduleString(from + pause, false);
		}
	}

	void PostBlockSound(EnemyAttack a)
	{
		if (a.type == AttackType.Sword)
		{
			AkSoundEngine.PostEvent("Play_SZ_SFX_Foley_Player_Block_Sword", audioObject);
			AkSoundEngine.PostEvent("Play_SZ_SFX_Foley_Enemy_Attack_Sword_Whoosh", audioObject);
		}
		else
		{
			AkSoundEngine.PostEvent("Play_SZ_SFX_Foley_Player_Block_Arrow", audioObject);
		}
	}

	void Die(double t)
	{
		alive = false;
		deaths++;
		respawnAt = t + deathPause;
		LogEvent(t, "death", "life=" + life + ";enemy_hp=" + enemyHP + ";enemy_round=" + enemyRound);
		if (tutorialActive)
		{
			SetInfo("你倒下了　這一部分重來\nYou fell: this part starts over");
		}
		// The rest of the current string is cancelled; those attacks are not counted.
		foreach (var a in queue)
		{
			scheduledCount--;
			if (a.ring != null)
			{
				Destroy(a.ring);
			}
		}
		queue.Clear();
	}

	void Respawn(double t)
	{
		if (tutorialActive)
		{
			// v8.1: back to the start of the module the player fell in
			alive = true;
			respawnAt = double.NaN;
			life++;
			lastGuardPress = double.NegativeInfinity;
			guardUntil = double.NegativeInfinity;
			recentPresses.Clear();
			needRelease = attackHeld;
			LogEvent(t, "tutorial_module_restart", "life=" + life);
			TutorialRestartModule(t);
			return;
		}
		alive = true;
		respawnAt = double.NaN;
		life++;
		energy = startEnergy;
		enemyHP = enemyMaxHP;
		enemyRound++;
		lastGuardPress = double.NegativeInfinity;
		guardUntil = double.NegativeInfinity;
		recentPresses.Clear();
		needRelease = attackHeld;
		ApplyBossDiscColor(false);
		LogEvent(t, "new_life", "life=" + life + ";enemy_round=" + enemyRound);
		ScheduleString(t + firstAttackDelay, false);
	}

	// ------------------------------------------------------------------ input

	void HandleKey(ResearchKeyEvent e, double frameT)
	{
		if (e.key == ResearchKey.Attack)
		{
			attackHeld = e.down;
			if (e.down)
			{
				attackDownT = e.time;
			}
		}
		if (e.key == ResearchKey.Guard)
		{
			if (e.down)
			{
				guardHeld = true;
				guardDownT = e.time;
				redHoldPulsed = false;
			}
		}
		if (phase != Phase.Running)
		{
			return;
		}
		string status;
		int mashK = -1;
		double effHalf = double.NaN;
		if (e.key == ResearchKey.Guard)
		{
			if (!e.down)
			{
				status = GuardUp(e.time);
			}
			else if (specialsEnabled && attackHeld && alive && (e.time - attackDownT <= blueSimultaneity || BlueNear(e.time)))
			{
				status = BothKeysDown(e.time, out mashK, out effHalf);
			}
			else
			{
				status = GuardDown(e.time, out mashK, out effHalf);
			}
		}
		else if (e.down)
		{
			if (alive && TryCounter(e.time))
			{
				status = "counter"; // v8: checked first, so a held Space after a blue parry cannot hide the counter
			}
			else if (specialsEnabled && guardHeld && alive && (e.time - guardDownT <= blueSimultaneity || BlueNear(e.time)))
			{
				status = BothKeysDown(e.time, out mashK, out effHalf);
			}
			else
			{
				status = AttackDown(e.time);
			}
		}
		else
		{
			status = AttackUp(e.time);
		}

		EnemyAttack refA = NearestAttack(e.time, false);
		log.Press(blockId, Label(), preciseHalf * 1000.0, pilot, e.time - blockStartT, frameT - blockStartT, e.source,
			e.key == ResearchKey.Guard ? "guard" : "attack", e.down ? "down" : "up", status,
			mashK >= 0 ? (object)mashK : "", double.IsNaN(effHalf) ? double.NaN : effHalf * 1000.0,
			refA != null ? refA.index : 0, refA != null ? refA.type.ToString().ToLowerInvariant() : "",
			refA != null ? (e.time - refA.landT) * 1000.0 : double.NaN, energy, charging, life);
	}

	string GuardDown(double t, out int mashK, out double effHalf)
	{
		mashK = -1;
		effHalf = double.NaN;
		if (!alive)
		{
			return "ignored_dead";
		}
		EnemyAttack near = NearestOfKind(t, AttackKind.Normal); // v7: blue and red attacks are not parried by an ordinary guard
		if (near != null)
		{
			near.guardPresses++;
			if (double.IsNaN(near.firstPressT))
			{
				near.firstPressT = t;
			}
		}
		recentPresses.RemoveAll(p => t - p >= mashWindow);
		mashK = recentPresses.Count;
		float factor = mashK < mashFactors.Length ? mashFactors[mashK] : 0f;
		effHalf = preciseHalf * factor;
		recentPresses.Add(t);
		lastGuardPress = t;
		guardUntil = t + guardActive + preciseHalf; // v8.2: the normal band is guardActive long beyond the precise window, whatever its size

		if (near != null && Math.Abs(t - near.landT) <= effHalf)
		{
			near.acceptedPressT = t;
			near.acceptedHalf = effHalf;
			recentPresses.Clear();
			Resolve(near, Outcome.Precise, t);
			return "precise";
		}
		return "guard";
	}

	string AttackDown(double t)
	{
		if (!alive)
		{
			return "ignored_dead";
		}
		if (needRelease)
		{
			return "ignored_need_release";
		}
		if (energy < attackUnit)
		{
			return "ignored_no_energy";
		}
		charging = true;
		chargeStart = t;
		AkSoundEngine.PostEvent("Play_SZ_SFX_Foley_Player_DrawSword", audioObject);
		return "charge_start";
	}

	string AttackUp(double t)
	{
		needRelease = false;
		if (!charging)
		{
			return "release";
		}
		int groups = EnergyTriangle.GroupsComplete(t - chargeStart, GroupsAvailable(), chargeMin, chargeFull);
		if (groups == 0)
		{
			charging = false;
			LogEvent(t, "charge_cancel", "held_s=" + F(t - chargeStart));
			return "charge_cancel";
		}
		Fire(groups, t, "release");
		return "fire";
	}

	int GroupsAvailable()
	{
		return attackUnit > 0 ? energy / attackUnit : 0;
	}

	void Fire(int groups, double t, string how)
	{
		double held = t - chargeStart;
		charging = false;
		needRelease = how == "auto" && attackHeld;
		int spent = groups * attackUnit;
		energy -= spent;
		enemyHP -= spent;
		AkSoundEngine.PostEvent("Play_SZ_SFX_Foley_Player_Attack_Impact", audioObject);
		if (vm != null)
		{
			SpawnParticle(vm.attackParticle, attackParticleSeconds);
		}
		LogEvent(t, "attack_fire", how + ";held_s=" + F(held) + ";damage=" + spent + ";energy_after=" + energy + ";enemy_hp=" + Mathf.Max(0, enemyHP));
		lastFireSpent = spent;
		TutorialProgress(t, null, Outcome.Pending, true);
		if (enemyHP <= 0)
		{
			enemyDefeats++;
			LogEvent(t, "enemy_defeated", "enemy_round=" + enemyRound);
			enemyRound++;
			enemyHP = enemyMaxHP;
		}
		ApplyBossDiscColor(false);
	}

	void InterruptCharge(double t)
	{
		LogEvent(t, "charge_interrupted", "held_s=" + F(t - chargeStart));
		charging = false;
		needRelease = attackHeld;
	}

	/// <summary>Attack whose impact is closest to t: among spawned, unresolved attacks only, or also the last resolved one.</summary>
	EnemyAttack NearestAttack(double t, bool pendingOnly)
	{
		EnemyAttack best = null;
		double bestD = double.PositiveInfinity;
		foreach (var a in queue)
		{
			if (!a.spawned)
			{
				continue;
			}
			double d = Math.Abs(t - a.landT);
			if (d < bestD)
			{
				best = a;
				bestD = d;
			}
		}
		if (!pendingOnly && previous != null && Math.Abs(t - previous.landT) < bestD)
		{
			best = previous;
		}
		return best;
	}

	// ------------------------------------------------------------------ blocks

	void StartBlock(double now)
	{
		blockId++;
		// v20: a study round has a fixed seed, the same for everybody
		seed = studyRoundActive ? studySeeds[Mathf.Clamp(studyRound - 1, 0, 5)] : Environment.TickCount & int.MaxValue;
		rng = new System.Random(seed);
		preciseHalf = EffectiveHalfWindow();
		if (tutorialActive)
		{
			preciseHalf = preciseHalfWindowMs[1] / 1000.0; // tutorial always uses the medium window
		}
		Array.Clear(kindOutcomes, 0, kindOutcomes.Length);
		counters = 0;
		lastPreciseT = double.NegativeInfinity;
		counterUsed = true;
		stringPreciseCount = 0;
		blockStartT = now;
		scheduledCount = 0;
		resolvedCount = 0;
		previous = null;
		lastScheduledLand = double.NaN;
		stringId = 0;
		botPlanned.Clear();
		staggers = 0;
		ClearQueue();
		energy = startEnergy;
		enemyHP = enemyMaxHP;
		alive = true;
		life = 1;
		enemyRound = 1;
		deaths = 0;
		enemyDefeats = 0;
		respawnAt = double.NaN;
		lastGuardPress = double.NegativeInfinity;
		guardUntil = double.NegativeInfinity;
		recentPresses.Clear();
		charging = false;
		needRelease = attackHeld;
		frameCount = 0;
		sumDt = 0;
		maxDt = 0;
		outcomeCounts = new int[4];
		if (raw.Active)
		{
			raw.ResetStats();
		}
		phase = Phase.Running;
		idleSince = now;
		idleLogged = 0;
		quitAskUntil = 0;
		if (!tutorialActive)
		{
			StartRoundMusic();
		}
		ApplyBossDiscColor(true);
		SetInfo("");
		LogEvent(now, "block_start", "precise_half_ms=" + preciseHalfWindowMs[condition] + ";seed=" + seed + ";attacks=" + attacksPerBlock +
			";windup=" + WindupLabel());
		LogEvent(now, "params", ParamsLine());
		ScheduleString(now + firstAttackDelay, false);
	}

	void EndBlock(double t, string reason)
	{
		if (phase != Phase.Running)
		{
			return;
		}
		phase = Phase.Ended;
		charging = false;
		ClearQueue();
		double meanFps = sumDt > 0 ? frameCount / sumDt : 0;
		string detail = reason + ";resolved=" + resolvedCount +
			";precise=" + outcomeCounts[(int)Outcome.Precise] +
			";normal=" + outcomeCounts[(int)Outcome.Normal] +
			";hit=" + outcomeCounts[(int)Outcome.Hit] +
			";strings=" + stringId + ";staggers=" + staggers +
			";deaths=" + deaths + ";enemy_defeats=" + enemyDefeats +
			";mean_fps=" + F(meanFps) + ";max_frame_ms=" + F(maxDt * 1000.0) +
			";poll_mean_ms=" + (raw.Active ? F(raw.MeanPollIntervalMs) : "") +
			";poll_max_ms=" + (raw.Active ? F(raw.MaxPollGapMs) : "");
		detail += ";idle_logs=" + idleLogged;
		detail += ";counters=" + counters + ";blue_precise=" + kindOutcomes[1, 1] + ";blue_hit=" + kindOutcomes[1, 3] + ";red_precise=" + kindOutcomes[2, 1] + ";red_hit=" + kindOutcomes[2, 3];
		LogEvent(t, "block_end", detail);
		if (tutorialActive)
		{
			FinishTutorial(t);
			return;
		}
		string results = ResultsText(reason);
		if (autotest && !tour)
		{
			resultsCard = results;
			ShowMenu("");
		}
		else if (reason == "quit_midround")
		{
			resultsCard = results;
			studyRoundActive = false; // v20: a round left early does not count
			phase = Phase.Ended; // v8: someone who stops mid-round is not asked to rate it
			ShowMenu("");
		}
		else
		{
			BeginRating(results, reason); // ratings first, results after (protocol)
		}
	}

	void ClearQueue()
	{
		queue.Clear();
		foreach (var a in liveRings)
		{
			if (a.ring != null)
			{
				Destroy(a.ring);
			}
		}
		liveRings.Clear();
	}

	// ------------------------------------------------------------------ visuals

	void UpdateVisuals(double now)
	{
		float dt = Time.unscaledDeltaTime;
		if (triangle != null)
		{
			triangle.transform.Rotate(0f, 0f, -(rotateDegPerSec + RedSpinExtra(now)) * dt);
			triangle.Render(energy, attackUnit, charging, charging ? now - chargeStart : 0, chargeMin, chargeFull, alive);
		}

		UpdateRedHoldCue(now);
		UpdateChargeParticles(now);
		double ringNow = now;
		for (int i = liveRings.Count - 1; i >= 0; i--)
		{
			var a = liveRings[i];
			// v6: the ring keeps moving inward after impact until the precise window closes.
			if (a.ring == null || ringNow >= a.landT + Math.Max(0.01, preciseHalf))
			{
				if (a.ring != null)
				{
					Destroy(a.ring);
				}
				liveRings.RemoveAt(i);
				continue;
			}
			UpdateRing(a, ringNow);
		}

		if (bossDisc != null)
		{
			float target = 10f * Mathf.Clamp01((float)enemyHP / enemyMaxHP);
			discBase = Mathf.Lerp(discBase, target, 1f - Mathf.Exp(-bossDiscLerpPerSec * dt));
			discKick = Mathf.MoveTowards(discKick, 0f, dt * 2.2f);
			bossDisc.Radius = discBase + discKick;
			if (bossMat != null)
			{
				bossDisc.Color = bossMat.color;
			}
		}
	}

	/// <summary>
	/// Spawn one of the original particle prefabs with a shorter lifetime. The prefab's own
	/// colour-over-lifetime gradient still applies, so particles fade the same way, only faster.
	/// </summary>
	GameObject SpawnParticle(GameObject prefab, float seconds, Color? tint = null)
	{
		if (prefab == null || vm == null)
		{
			return null;
		}
		GameObject go = Instantiate(prefab, vm.transform.position, Quaternion.identity);
		float longest = 0f;
		var systems = go.GetComponentsInChildren<ParticleSystem>();
		foreach (var ps in systems)
		{
			ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
		}
		foreach (var ps in systems)
		{
			var main = ps.main;
			float original = Mathf.Max(0.01f, main.startLifetime.constantMax);
			float scale = seconds / original;
			main.startLifetimeMultiplier *= scale;
			if (tint.HasValue)
			{
				main.startColor = tint.Value;
			}
			longest = Mathf.Max(longest, original * scale / Mathf.Max(0.01f, main.simulationSpeed));
		}
		foreach (var ps in systems)
		{
			ps.Play(false);
		}
		Destroy(go, longest + 0.5f);
		return go;
	}

	/// <summary>Same curve as DOTween Ease.InCirc, used by the original rings.</summary>
	static float InCirc(float t)
	{
		return -(Mathf.Sqrt(1f - t * t) - 1f);
	}

	/// <summary>The original disc showed breathing error; here the same mapping shows enemy health.</summary>
	void ApplyBossDiscColor(bool instant)
	{
		if (bossMat == null)
		{
			return;
		}
		// v8: back to the original's behaviour (v5): grey level follows health, as it followed breath error in the
		// original (black at full health, lighter as it falls), with the original's slow colour tween.
		var c = DiscHpColor();
		bossMat.DOKill();
		if (instant)
		{
			bossMat.color = c;
		}
		else
		{
			bossMat.DOColor(c, bossDiscColorTween);
		}
	}

	float discBase = 10f;
	float discKick;

	/// <summary>Grey level of the enemy disc for the current health (the original's mapping: 1 minus the ratio).</summary>
	Color DiscHpColor()
	{
		float g = 1f - Mathf.Clamp01((float)enemyHP / enemyMaxHP);
		return new Color(g, g, g);
	}

	/// <summary>The menu is drawn in OnGUI (v8); the original text object is kept empty outside the tutorial.</summary>
	void ShowMenu(string header)
	{
		SetInfo("");
	}

	void RefreshMenu()
	{
	}

	bool LowFps()
	{
		int target = targetFrameRate > 0 ? targetFrameRate : Screen.currentResolution.refreshRate;
		return target > 0 && fpsShown > 0 && fpsShown < target * 0.9f;
	}

	void SetInfo(string s)
	{
		if (infoText != null)
		{
			infoText.text = s;
		}
	}

	// ------------------------------------------------------------------ logging helpers

	string Label()
	{
		if (tutorialActive)
		{
			return "tutorial";
		}
		if (customHalfWindowMs > 0f)
		{
			return "custom";
		}
		return LabelOf(condition);
	}

	string WindupLabel()
	{
		return continuousWindup ? "continuous" : "fixed";
	}

	string LabelOf(int i)
	{
		return i < conditionLabels.Length ? conditionLabels[i] : "c" + (i + 1);
	}

	void LogEvent(double t, string evt, string detail)
	{
		if (log == null)
		{
			return;
		}
		bool inBlock = phase != Phase.Menu;
		log.Event(blockId, inBlock ? Label() : "", pilot, inBlock ? t - blockStartT : t, evt, detail);
		MarkUploadDue(evt);
	}

	static string F(double v)
	{
		return v.ToString("0.###", CultureInfo.InvariantCulture);
	}

	string BuildMeta()
	{
		var sb = new StringBuilder();
		sb.AppendLine("Parry study session (research mode added to a reconstruction of the game Sword Zen; working title Finding)");
		sb.AppendLine("started_local: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
		sb.AppendLine("started_utc: " + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "  utc_offset_of_the_computer: " + DateTimeOffset.Now.Offset.ToString());
		sb.AppendLine("build_info: " + ReadBuildInfo());
		sb.AppendLine("unity: " + Application.unityVersion + "  platform: " + Application.platform);
		sb.AppendLine("screen: " + Screen.currentResolution.width + "x" + Screen.currentResolution.height + " @ " + Screen.currentResolution.refreshRate + " Hz, fullscreen=" + Screen.fullScreen);
		sb.AppendLine("vsync: " + QualitySettings.vSyncCount + "  targetFrameRate: " + Application.targetFrameRate);
		sb.AppendLine("input: " + (Application.platform == RuntimePlatform.WebGLPlayer ? "browser key events stamped with performance.now (source column 'web')" : raw.Active ? "raw poller (GetAsyncKeyState, ~1 ms)" : "Unity frame input"));
		sb.AppendLine("clock_high_resolution: " + ResearchClock.IsHighResolution);
		sb.AppendLine("time columns: seconds since block start; offsets in ms = press time - impact time (negative = early)");
		sb.AppendLine();
		sb.AppendLine("precise_half_window_ms: " + string.Join(", ", Array.ConvertAll(preciseHalfWindowMs, x => x.ToString(CultureInfo.InvariantCulture))));
		sb.AppendLine("guard_active_s: " + guardActive + "  (no cooldown)");
		sb.AppendLine("mash_window_s: " + mashWindow + "  mash_factors (0,1,2,3+ recent presses): " + string.Join(", ", Array.ConvertAll(mashFactors, x => x.ToString("0.###", CultureInfo.InvariantCulture))) + "; reset after a precise parry");
		sb.AppendLine("arrow_startup_s: " + arrowStartup + "  sword_startup_s: " + swordStartup + "  sword_probability: " + swordProbability + " (fixed wind-up mode)");
		sb.AppendLine("continuous wind-up mode (menu key W, per block, logged in column windup_mode): U(" + windupMin + ", " + windupMax +
			") s; up to " + swordStartup + " s uses the sword sound, longer the arrow sound; the sound starts part-way (cue_seek_ms) so that it ends at impact");
		sb.AppendLine("cue events: cue_duration (length of the sound variant played) and cue_end (when Wwise reported its end, frame resolution)");
		sb.AppendLine("strings: " + comboMin + "-" + comboMax + " hits, interval U(" + hitIntervalMin + ", " + hitIntervalMax + ") s; pause before next wind-up U(" + stringPauseMin + ", " + stringPauseMax + ") s");
		sb.AppendLine("stagger: " + staggerDuration + " s when every hit of a string of " + staggerMinHits + "+ hits is parried precisely");
		sb.AppendLine("attacks_per_block: " + attacksPerBlock + "  enemy_hp: " + enemyMaxHP);
		sb.AppendLine("energy: start " + startEnergy + ", max " + maxEnergy + ", precise +" + preciseGain + ", normal +" + normalGain + ", hit -" + hitLoss + " (hit at 0 = death)");
		sb.AppendLine("attack: unit " + attackUnit + ", charge " + chargeMin + "-" + chargeFull + " s, releases completed groups; auto-release at " + chargeFull + " s");
		sb.AppendLine("death_pause_s: " + deathPause + " (rest of the current string is cancelled and not counted)");
		sb.AppendLine();
		sb.AppendLine("version: " + ResearchVersion + "  participant: " + participantCode);
		sb.AppendLine("ring_path (v8, as in the original): every ring appears at the same place (prefab radius " + F(ringR0) + ", off screen) and shrinks with the original's InCirc ease over its own wind-up, " +
			"r(p) = R_end + (R0 - R_end) * (1 - InCirc(p)), p = time since spawn / wind-up; R_end = " + F(ringREnd) + " = distance from the centre to the player shape's vertices; impact (p = 1) is when the ring reaches R_end. " +
			"The judged moment is the impact time; a shorter wind-up therefore moves faster, and a given number of ms before impact the ring is at a different radius for different wind-ups");
		sb.AppendLine("player_shape: triangle, vertex radius " + F(ringREnd) + " (scale " + shapeScale + "); the original's square has corners 1.41 from the centre");
		sb.AppendLine("enemy_disc: grey level = 1 - health ratio, radius = 10 * health ratio (as the original showed breath error); stagger flash " + staggerFlashSeconds + " s");
		sb.AppendLine("tutorial (v8.1, changed in v8.x): every launch; hold Enter 1.5 s skips it; redo from the menu (T); 8 modules (attack 1, attack 2, precise parry, blue, red, counter after normal, blue, red); each module starts with the enemy at full health, modules 3-8 with 10 energy; falling restarts the module; logged as block label 'tutorial'");
		sb.AppendLine("hit particle colour: 1 - grey level of what is behind it, flipped to black or white between grey 0.25 and 0.75; energy slots at radius 1.1 x shape scale");
		sb.AppendLine("round: no pause; Esc twice ends the round (event block_end reason quit_midround); idle events every " + idleSeconds + " s without any key");
		sb.AppendLine("v8.2: special cue sounds: " + SfxSummary() + "; each attack cue on its own emitter; normal band = guard_active_s beyond the precise window (guard lasts guard_active_s + precise half-window); guard works while charging; blue = Space and attack both pressed, either order, while a blue attack lands within 0.5 s (v8.9; the v8.2 rule of both keys within " + blueSimultaneity + " s is only the first half of the test); red = hold Space at least " + redHoldSeconds + " s and release at the landing (v8.7); blue startup " + blueWindupMin + "-" + blueWindupMax + " s; red startup " + redWindupMin + "-" + redWindupMax + " s; counter window " + counterWindowSeconds + " s; tutorial step gap " + tutorialStepGap + " s");
		sb.AppendLine("red attack: gap to the previous hit at least " + (redHoldSeconds + redReactionSeconds) + " s");
		sb.AppendLine("frame_rate_target: " + (targetFrameRate > 0 ? targetFrameRate.ToString() : "vsync"));
		sb.AppendLine("parry_sounds: " + SoundSummary());
		sb.AppendLine("hit_particles: original prefab drawn " + hitParticleColor + " (v7)");
		sb.AppendLine("ratings.csv: satisfaction, frustration, engagement (1-5) typed after each round, before results are shown; the study page (v20) adds forgiving (1 very strict - 5 very forgiving) and, after the sixth study round, preference (1 narrow, 2 medium, 3 wide); every item runs from none (1) to a lot (5)");
		return sb.ToString();
	}

	static string ReadBuildInfo()
	{
		try
		{
			string p = Path.Combine(Application.streamingAssetsPath, "research_build_info.txt");
			if (File.Exists(p))
			{
				return File.ReadAllText(p).Trim();
			}
		}
		catch (Exception)
		{
		}
		return Application.isEditor ? "editor (uncommitted changes possible)" : "unknown";
	}
}
