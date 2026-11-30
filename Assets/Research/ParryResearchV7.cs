// Research-mode addition (v7, v8; not part of the original game Sword Zen).
//
// Optional mechanics, all switchable and logged:
//  - special attacks (menu switch "red and blue lights"):
//      blue: parried only by having guard AND attack down together; the moment the second key
//            goes down is judged with the same precise window; Space alone fails; there is no
//            normal parry; a both-keys press is never an ordinary guard and cancels a charge;
//      red:  wind-up 1.5-2 s; hold Space at least redHoldSeconds, then release: the release is
//            judged with the same precise window; no normal parry; a soft white pulse on the
//            energy triangle shows when the hold is long enough; v8: at least redHoldSeconds +
//            redReactionSeconds after the previous hit of its string;
//  - quick counter (researcher switch): attack key within counterWindowSeconds after a precise parry
//    deals counterDamage at once; v8: a red flash of the shape, the normal attack sound and a short
//    attack particle;
//  - stagger threshold: share of a string that must be parried precisely (1 = all, as before);
//  - researcher panel with bounded ranges for the schedule, window and these mechanics;
//  - v8: tutorial in the original's style (every launch, not skippable) and the title in the original's way.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

public partial class ParryResearchController
{

	[Header("v7 special attacks")]
	public bool specialsEnabled = false;
	[Range(0f, 0.5f)] public float blueShare = 0.15f;
	[Range(0f, 0.5f)] public float redStringShare = 0.2f;
	public int blueMaxPerString = 2;
	public float blueWindupMin = 1f, blueWindupMax = 2.5f; // v8.10: blue is longer than a normal attack (0.5-2 s), shorter than red
	public float redWindupMin = 2f; // v8.2: was 1.5-2 s, too short to react to
	public float redWindupMax = 3f;
	public float redHoldSeconds = 0.75f; // v8.7: 0.75 s (0.5 in v8.5, 1 in v8.6 was too hard)
	[Tooltip("v8: extra time after the previous hit before a red attack lands, on top of the hold time.")]
	public float redReactionSeconds = 0.5f;
	[Tooltip("v8.7: time between the last hit before a red attack landing and the red attack appearing.")]
	public float redIsolationMargin = 0.3f;
	public int blueHitLoss = 7;
	public int redHitLoss = 10;
	public int bluePreciseGain = 4;
	public int redPreciseGain = 6;
	[Tooltip("v8: the blue of the original's ending particles (EndingParticle start colour).")]
	public Color blueRingColor = new Color(0.062745094f, 0.9897696f, 1f, 1f);
	[Tooltip("v8: the red of the original's attack particles (AttackParticle start colour).")]
	public Color redRingColor = new Color(1f, 0.015686274f, 0.15277758f, 1f);

	[Header("v7 quick counter (researcher switch)")]
	public bool counterEnabled = true; // v8.2: on by default, and in the menu
	public float counterWindowSeconds = 0.5f; // v8.2: was 0.3 s
	public int counterDamage = 5;
	public float counterParticleSeconds = 0.8f;

	[Header("v7 stagger")]
	[Range(0.5f, 1f)] public float staggerPreciseFraction = 1f;

	[Header("v7 researcher overrides")]
	[Tooltip("0 = use the window level; otherwise this half-window in ms (researcher mode only; logged as 'custom').")]
	public float customHalfWindowMs = 0f;

	[Header("v8 title (working title; the original's way of showing it)")]
	public string titleUpper = "PARRY";
	public string titleLower = "PAPI"; // from "Parry Papi" (BlessingJr), not Puppy
	[Tooltip("Vertical nudge of the two title words in canvas pixels (Latin capitals sit lower in the line than Chinese characters).")]
	public float titleYOffset = 0f;
	[Tooltip("Share of the Chinese block's width a word fills. 1 filled the whole width and came to the triangle; the original's characters are 280 px tall, the capitals are scaled to a similar height.")]
	public float titleWidthFraction = 0.7f;

	enum AttackKind
	{
		Normal,
		Blue,
		Red
	}

	bool guardHeld;
	double guardDownT = double.NegativeInfinity;
	bool redHoldPulsed;
	double lastPreciseT = double.NegativeInfinity;
	AttackKind lastPreciseKind;
	bool counterUsed = true;
	int counters;
	int stringPreciseCount;
	int lastFireSpent;
	readonly int[,] kindOutcomes = new int[3, 4];
	bool researcherOpen;
	int savedAttacksPerBlock = 100;
	bool musicStarted;

	// ------------------------------------------------------------------ kinds

	/// <summary>Kinds for one string: one red at the first, middle or last place in some strings; blue on some other hits.</summary>
	AttackKind[] DrawKinds(int len)
	{
		var kinds = new AttackKind[len];
		if (tutorialActive)
		{
			kinds[0] = TutorialKind();
			return kinds;
		}
		if (!specialsEnabled)
		{
			return kinds;
		}
		if (rng.NextDouble() < redStringShare)
		{
			int place = len == 1 ? 0 : rng.Next(len >= 3 ? 3 : 2);
			int idx = place == 0 ? 0 : place == 1 ? len - 1 : len / 2;
			kinds[idx] = AttackKind.Red;
		}
		int blues = 0;
		for (int i = 0; i < len; i++)
		{
			if (kinds[i] == AttackKind.Normal && blues < blueMaxPerString && rng.NextDouble() < blueShare)
			{
				kinds[i] = AttackKind.Blue;
				blues++;
			}
		}
		return kinds;
	}

	double RedWindup()
	{
		return redWindupMin + rng.NextDouble() * (redWindupMax - redWindupMin);
	}

	Color RingColorFor(EnemyAttack a, Color normal)
	{
		return a.kind == AttackKind.Blue ? blueRingColor : a.kind == AttackKind.Red ? redRingColor : normal;
	}

	int HitLossFor(EnemyAttack a)
	{
		return a.kind == AttackKind.Blue ? blueHitLoss : a.kind == AttackKind.Red ? redHitLoss : hitLoss;
	}

	int PreciseGainFor(EnemyAttack a)
	{
		return a.kind == AttackKind.Blue ? bluePreciseGain : a.kind == AttackKind.Red ? redPreciseGain : preciseGain;
	}

	/// <summary>Pending, spawned attack of the given kind whose impact is closest to t.</summary>
	EnemyAttack NearestOfKind(double t, AttackKind kind)
	{
		EnemyAttack best = null;
		double bestD = double.PositiveInfinity;
		foreach (var a in queue)
		{
			if (!a.spawned || a.kind != kind)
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
		return best;
	}

	// ------------------------------------------------------------------ input for the new mechanics

	/// <summary>Guard and attack are both down at t (blue response). Never an ordinary guard.</summary>
	string BothKeysDown(double t, out int mashK, out double effHalf)
	{
		recentPresses.RemoveAll(p => t - p >= mashWindow);
		mashK = recentPresses.Count;
		effHalf = preciseHalf; // v8.9: the blue press is not shortened by earlier presses (it needs two keys, so it is not mashable)
		recentPresses.Add(t);
		if (charging)
		{
			charging = false;
			LogEvent(t, "charge_cancel", "both_keys;held_s=" + F(t - chargeStart));
		}
		needRelease = true;
		var b = NearestOfKind(t, AttackKind.Blue);
		if (b != null)
		{
			b.guardPresses++;
			if (double.IsNaN(b.firstPressT))
			{
				b.firstPressT = t;
			}
			if (Math.Abs(t - b.landT) <= effHalf)
			{
				b.acceptedPressT = t;
				b.acceptedHalf = effHalf;
				recentPresses.Clear();
				Resolve(b, Outcome.Precise, t);
				return "both_keys_precise";
			}
		}
		return "both_keys";
	}

	/// <summary>Space released: judges a red attack if Space was held long enough.</summary>
	string GuardUp(double t)
	{
		double held = t - guardDownT;
		guardHeld = false;
		redHoldPulsed = false;
		if ((specialsEnabled || tutorialActive) && held >= redHoldSeconds)
		{
			BurstChargeParticles();
		}
		if (!specialsEnabled && !tutorialActive || held < redHoldSeconds)
		{
			return "release";
		}
		var r = NearestOfKind(t, AttackKind.Red);
		if (r == null)
		{
			return "release_held";
		}
		r.guardPresses++;
		if (double.IsNaN(r.firstPressT))
		{
			r.firstPressT = t;
		}
		if (Math.Abs(t - r.landT) <= preciseHalf)
		{
			r.acceptedPressT = t;
			r.acceptedHalf = preciseHalf;
			Resolve(r, Outcome.Precise, t);
			return "red_release_precise";
		}
		return "red_release";
	}

	/// <summary>Attack key pressed shortly after a precise parry: instant counter, with a red flash, the attack sound and a short particle.</summary>
	bool TryCounter(double t)
	{
		if (!counterEnabled || counterUsed || t - lastPreciseT > counterWindowSeconds)
		{
			return false;
		}
		counterUsed = true;
		counters++;
		enemyHP -= counterDamage;
		AkSoundEngine.PostEvent("Play_SZ_SFX_Foley_Player_Attack_Impact", audioObject);
		if (vm != null)
		{
			SpawnParticle(vm.attackParticle, counterParticleSeconds);
		}
		if (triangle != null)
		{
			triangle.Flash(redRingColor, 0.35f);
		}
		LogEvent(t, "counter", "damage=" + counterDamage + ";after_precise_ms=" + F((t - lastPreciseT) * 1000.0) + ";enemy_hp=" + Mathf.Max(0, enemyHP) + ";after_kind=" + lastPreciseKind.ToString().ToLowerInvariant());
		CheckEnemyDefeated(t);
		ApplyBossDiscColor(false);
		TutorialCounter(t);
		return true;
	}

	void CheckEnemyDefeated(double t)
	{
		if (enemyHP <= 0)
		{
			enemyDefeats++;
			LogEvent(t, "enemy_defeated", "enemy_round=" + enemyRound);
			enemyRound++;
			enemyHP = enemyMaxHP;
		}
	}

	void UpdateRedHoldCue(double now)
	{
		if (triangle == null || !specialsEnabled && !tutorialActive || !guardHeld || redHoldPulsed || phase != Phase.Running)
		{
			return;
		}
		if (now - guardDownT >= redHoldSeconds)
		{
			redHoldPulsed = true;
			triangle.Pulse(0.25f);
		}
	}

	bool StaggerEarned()
	{
		if (stringLen < staggerMinHits)
		{
			return false;
		}
		int need = Mathf.CeilToInt(stringLen * staggerPreciseFraction - 1e-4f);
		return stringPreciseCount >= need;
	}

	double EffectiveHalfWindow()
	{
		return customHalfWindowMs > 0f ? customHalfWindowMs / 1000.0 : preciseHalfWindowMs[condition] / 1000.0;
	}

	string ParamsLine()
	{
		return "half_window_ms=" + F(EffectiveHalfWindow() * 1000.0) + (customHalfWindowMs > 0 ? "(custom)" : "") +
			";windup=" + WindupLabel() + "(" + windupMin + "-" + windupMax + ")" +
			";string=" + comboMin + "-" + comboMax + ";interval=" + hitIntervalMin + "-" + hitIntervalMax + ";pause=" + stringPauseMin + "-" + stringPauseMax +
			";stagger_fraction=" + staggerPreciseFraction +
			";specials=" + (specialsEnabled ? "on(blue=" + blueShare + ",red_strings=" + redStringShare + ")" : "off") +
			";counter=" + (counterEnabled ? "on(" + counterWindowSeconds + "s," + counterDamage + ")" : "off") +
			";tutorial=" + (tutorialActive ? "1" : "0") + StudyParams();
	}

	string KindResults()
	{
		if (!specialsEnabled)
		{
			return "";
		}
		return "\nblue 藍 caught " + kindOutcomes[(int)AttackKind.Blue, (int)Outcome.Precise] + " · missed " + kindOutcomes[(int)AttackKind.Blue, (int)Outcome.Hit] +
			"        red 紅 caught " + kindOutcomes[(int)AttackKind.Red, (int)Outcome.Precise] + " · missed " + kindOutcomes[(int)AttackKind.Red, (int)Outcome.Hit];
	}

	void StartRoundMusic()
	{
		if (!musicStarted)
		{
			AkSoundEngine.PostEvent("Play_SZ_Music", audioObject);
			musicStarted = true;
		}
		AkSoundEngine.PostEvent("Stop_SZ_SFX_P1_AMB_Rain", audioObject);
		AkSoundEngine.SetState("Music_State", musicState);
	}

	// ------------------------------------------------------------------ tutorial (v8.1)
	//
	// Modelled on the original's: a few lines of text (Chinese line, English line) in the original's text
	// object, the figure turning slowly while the player reads first, one thing at a time. Every launch, not
	// skippable (it can be redone from the menu). Eight modules; falling in a module (or, in the first attack
	// module, doing something other than asked) shows the death picture and restarts that module only.
	// Every module starts with the enemy at full health; what the player does to it inside a module counts as in
	// a round. Modules 3 to 8 start with 10 energy.
	//   0  read (the enemy is silent)
	//   1  attack 1: 30 energy -> a ten-point strike, then the remaining twenty in one full charge
	//   2  attack 2: three short strikes (15 energy each time), three full charges (25 energy each time)
	//   3  precise parry x3     4  blue x3     5  red x3
	//   6  counter after a normal parry x3     7  after a blue one x3     8  after a red one x3

	class TutStep
	{
		public string type;
		public string cn;
		public string en;
		public int module;
		public int need = 1;
		public AttackKind[] kinds = { AttackKind.Normal };
		public int energy = -1;   // energy set when the step starts (and refilled after each success of a repeated step)
		public int groups;
		public bool strict;       // a wrong strike is a "death" and restarts the module
		public string cn2 = "", en2 = ""; // v8.13: optional second pair of lines (Chinese, English)
		public string retryCn = "再試一次";
		public string retryEn = "Try again";
	}

	bool tutorialActive;
	bool tutorialAttacksOn;
	bool savedSpecials;
	bool savedCounter;
	bool titleShown;
	int tutorialStep;
	int tutorialCount;
	double stepStartT;
	double noteUntil;
	string tutorialNote = "";
	List<TutStep> tutSteps;
	const double IntroSeconds = 5.0;

	TutStep CurrentStep => tutSteps[Mathf.Clamp(tutorialStep, 0, tutSteps.Count - 1)];

	AttackKind TutorialKind()
	{
		return CurrentStep.kinds[0];
	}

	int ModuleStartOf(int step)
	{
		int m = tutSteps[step].module;
		while (step > 0 && tutSteps[step - 1].module == m)
		{
			step--;
		}
		return step;
	}

	void BuildTutorial()
	{
		tutSteps = new List<TutStep>
		{
			new TutStep { type = "intro", module = 0, cn = "空格　彈反　　左鍵　攻擊", en = "Space: parry      Left button: attack" },
			new TutStep
			{
				type = "attack", module = 1, energy = 30, groups = 1, strict = true,
				cn = "按住左鍵兩秒，打出一個十點的攻擊", en = "Hold the left button for two seconds: one ten-point strike",
			},
			new TutStep
			{
				type = "attack", module = 1, energy = 20, groups = 2, strict = true,
				cn = "再按滿三秒，把剩下的二十點全部打出", en = "Hold for three seconds: all the remaining energy goes out",
			},
			new TutStep
			{
				type = "attack", module = 2, need = 3, energy = 15, groups = 1,
				cn = "短揮三次　每次按住兩秒就放開", en = "Three short strikes: hold two seconds, then release",
			},
			new TutStep
			{
				type = "attack", module = 2, need = 3, energy = 25, groups = 2,
				cn = "滿蓄三次　按滿三秒，打出大量傷害", en = "Three full charges: hold three seconds for a large amount of damage",
				retryCn = "按滿三秒", retryEn = "Hold the full three seconds",
			},
			new TutStep
			{
				type = "parry", module = 3, need = 3, energy = 10,
				cn = "精準彈反　當攻擊抵達瞬間，按下空格", en = "Precise parry: when the attack lands, press Space",
			},
			new TutStep
			{
				type = "parry", module = 4, need = 3, energy = 10, kinds = new[] { AttackKind.Blue },
				cn = "藍光　當攻擊抵達瞬間，同時按下空格和鼠標左鍵", en = "Blue: when the attack lands, press Space and the left mouse button together",
			},
			new TutStep
			{
				type = "parry", module = 5, need = 3, energy = 10, kinds = new[] { AttackKind.Red },
				cn = "紅光　按住空格一秒以上，當攻擊抵達瞬間鬆開", en = "Red: hold Space for a second or more, and let go when the attack lands",
				retryCn = "再試一次　空格要按住至少四分之三秒", retryEn = "Try again: hold Space at least three quarters of a second",
			},
			new TutStep
			{
				type = "counter", module = 6, need = 3, energy = 10, kinds = new[] { AttackKind.Normal },
				cn = "普通攻擊　當攻擊抵達瞬間，按下空格彈反", en = "Normal: when the attack lands, press Space to parry",
				cn2 = "精準彈反後，立刻按鼠標左鍵反擊", en2 = "After a precise parry, click the left mouse button at once",
			},
			new TutStep
			{
				type = "counter", module = 7, need = 3, energy = 10, kinds = new[] { AttackKind.Blue },
				cn = "藍光　當攻擊抵達瞬間，同時按下空格和鼠標左鍵彈反", en = "Blue: when the attack lands, press Space and the left mouse button together to parry",
				cn2 = "精準彈反後，鬆開，再立刻按鼠標左鍵反擊", en2 = "After a precise parry, let go, then click the left mouse button at once",
			},
			new TutStep
			{
				type = "counter", module = 8, need = 3, energy = 10, kinds = new[] { AttackKind.Red },
				cn = "紅光　按住空格一秒以上，當攻擊抵達瞬間鬆開彈反", en = "Red: hold Space for a second or more, and let go when the attack lands to parry",
				cn2 = "精準彈反後，立刻按鼠標左鍵反擊", en2 = "After a precise parry, click the left mouse button at once",
			},
		};
	}

	void StartTutorial(double now)
	{
		BuildTutorial();
		savedSpecials = specialsEnabled;
		savedCounter = counterEnabled;
		specialsEnabled = true; // the tutorial teaches everything; the menu choice comes afterwards
		counterEnabled = true;
		savedAttacksPerBlock = attacksPerBlock;
		attacksPerBlock = 999;
		tutorialActive = true;
		tutorialAttacksOn = false;
		tutorialStep = 0;
		tutorialCount = 0;
		tutorialHoldUntil = 0;
		pendingEnergy = -1;
		tutorialNote = "";
		resultsCard = "";
		settingsOpen = false;
		if (!musicStarted)
		{
			AkSoundEngine.PostEvent("Play_SZ_Music", audioObject);
			musicStarted = true;
		}
		AkSoundEngine.SetState("Music_State", "S01_ThunderRain");
		LogEvent(now, "tutorial_start", "steps=" + tutSteps.Count + ";first_time=" + (titleShown ? 0 : 1));
		StartBlock(now);
		EnterStep(now, true);
	}

	/// <summary>Start a step. At the first step of a module the enemy is back at full health.</summary>
	void EnterStep(double t, bool newSection)
	{
		var st = CurrentStep;
		stepStartT = t;
		tutorialCount = 0;
		tutorialNote = "";
		bool moduleStart = tutorialStep == ModuleStartOf(tutorialStep);
		if (newSection && moduleStart && tutorialStep > 0)
		{
			AkSoundEngine.PostEvent("Play_SZ_SFX_UI_SceneTrans", audioObject);
		}
		if (moduleStart)
		{
			enemyHP = enemyMaxHP;
			ApplyBossDiscColor(false);
		}
		charging = false;
		needRelease = attackHeld;
		pendingEnergy = -1;
		if (st.energy >= 0)
		{
			energy = st.energy; // v8.3: the energy ring is there together with everything else, never popping in later
		}
		if (tutorialFromCounter && tutorialAttacksOn && st.type != "attack")
		{
			// a counter finished the previous module: the attack already queued has the old kind, replace it
			foreach (var q in queue)
			{
				if (q.cuePlayingId != 0)
				{
					AkSoundEngine.StopPlayingID(q.cuePlayingId);
				}
				if (q.ring != null)
				{
					Destroy(q.ring);
				}
				liveRings.Remove(q);
				scheduledCount--;
			}
			queue.Clear();
			ScheduleString(t + 1.2, false);
		}
		if (st.type == "intro")
		{
			energy = 30; // v8.3: the full ring is shown from the first second (the first attack module starts with 30)
		}
		else if (st.type != "attack" && !tutorialAttacksOn)
		{
			tutorialAttacksOn = true;
			AkSoundEngine.PostEvent("Stop_SZ_SFX_P1_AMB_Rain", audioObject);
			AkSoundEngine.PostEvent("Play_SZ_SFX_P2_AMB_Forest", audioObject);
			AkSoundEngine.SetState("Music_State", "S02_CombatTraining");
			ScheduleString(t + 1.5, false);
		}
		else if (st.type != "attack" && !newSection)
		{
			ScheduleString(t + 1.5, false); // after a restart: the cancelled string is scheduled again
		}
		LogEvent(t, "tutorial_step", "step=" + (tutorialStep + 1) + ";module=" + st.module + ";type=" + st.type + (newSection ? "" : ";restart=1"));
		TourShotSoon(t, 0.7, "tutorial_" + (tutorialStep + 1) + "_m" + st.module + "_" + st.type);
		ShowTutorialText();
	}

	void AdvanceTutorial(double t)
	{
		LogEvent(t, "tutorial_step_done", "step=" + (tutorialStep + 1));
		bool attackToAttack = tutorialStep + 1 < tutSteps.Count && CurrentStep.type == "attack" && tutSteps[tutorialStep + 1].type == "attack";
		tutorialHoldUntil = t + (attackToAttack ? tutorialAttackGap : tutorialStepGap);
		tutorialStep++;
		if (tutorialStep >= tutSteps.Count)
		{
			EndBlock(t, "tutorial_done");
			return;
		}
		EnterStep(t, true);
	}

	/// <summary>The death picture: used for a wrong strike in a strict step. The module restarts when the player is back.</summary>
	void TutorialFail(double t)
	{
		LogEvent(t, "tutorial_fail", "step=" + (tutorialStep + 1) + ";module=" + CurrentStep.module + ";spent=" + lastFireSpent);
		TourShotSoon(t, 0.3, "tutorial_fail");
		Die(t);
		SetInfo("重來　請照指示操作\nStart over: follow the instruction");
	}

	/// <summary>Called by Respawn during the tutorial: back to the first step of the module the player fell in.</summary>
	void TutorialRestartModule(double t)
	{
		tutorialStep = ModuleStartOf(Mathf.Clamp(tutorialStep, 0, tutSteps.Count - 1));
		EnterStep(t, false);
	}

	void ShowTutorialText()
	{
		if (!tutorialActive || tutSteps == null)
		{
			return;
		}
		var st = CurrentStep;
		var sb = new StringBuilder();
		sb.Append(st.cn).Append('\n').Append(st.en);
		if (!string.IsNullOrEmpty(st.cn2))
		{
			sb.Append('\n').Append(st.cn2).Append('\n').Append(st.en2);
		}
		if (st.need > 1)
		{
			sb.Append('\n');
			for (int i = 0; i < st.need; i++)
			{
				sb.Append(i < tutorialCount ? "●" : "○").Append(i < st.need - 1 ? " " : "");
			}
		}
		if (!string.IsNullOrEmpty(tutorialNote))
		{
			sb.Append('\n').Append(tutorialNote);
		}
		SetInfo(sb.ToString());
	}

	void TutorialTick(double now)
	{
		if (!tutorialActive || phase != Phase.Running || tutSteps == null)
		{
			return;
		}
		if (CurrentStep.type == "intro" && now - stepStartT >= IntroSeconds)
		{
			AdvanceTutorial(now);
			return;
		}
		if (pendingEnergy >= 0 && now >= tutorialHoldUntil)
		{
			energy = pendingEnergy;
			pendingEnergy = -1;
		}
		if (noteUntil > 0 && now >= noteUntil)
		{
			noteUntil = 0;
			tutorialNote = "";
			ShowTutorialText();
		}
	}

	/// <summary>Called on every resolved attack and every fired attack during the tutorial.</summary>
	void TutorialProgress(double t, EnemyAttack a, Outcome o, bool fired)
	{
		if (!tutorialActive || tutSteps == null || !alive)
		{
			return;
		}
		var st = CurrentStep;
		switch (st.type)
		{
		case "attack":
			if (!fired)
			{
				return;
			}
			if (lastFireSpent == st.groups * attackUnit)
			{
				tutorialCount++;
				if (tutorialCount >= st.need)
				{
					AdvanceTutorial(t);
				}
				else
				{
					energy = st.energy;
					ShowTutorialText();
				}
			}
			else if (st.strict)
			{
				TutorialFail(t);
			}
			else
			{
				energy = st.energy;
				enemyHP += lastFireSpent; // the wrong strike does not count
				tutorialNote = st.retryCn + "\n" + st.retryEn;
				noteUntil = t + 3.0;
				ShowTutorialText();
			}
			return;
		case "parry":
			if (a == null || o != Outcome.Precise || a.kind != st.kinds[0])
			{
				return;
			}
			tutorialCount++;
			if (tutorialCount >= st.need)
			{
				AdvanceTutorial(t);
			}
			else
			{
				ShowTutorialText();
			}
			return;
		}
	}

	void TutorialCounter(double t)
	{
		if (!tutorialActive || tutSteps == null)
		{
			return;
		}
		var st = CurrentStep;
		if (st.type != "counter" || lastPreciseKind != TutorialKind())
		{
			return;
		}
		tutorialCount++;
		if (tutorialCount >= st.need)
		{
			tutorialFromCounter = true;
			AdvanceTutorial(t);
			tutorialFromCounter = false;
		}
		else
		{
			ShowTutorialText();
		}
	}

	bool tutorialFromCounter;

	void FinishTutorial(double t)
	{
		tutorialActive = false;
		tutorialAttacksOn = false;
		specialsEnabled = savedSpecials;
		counterEnabled = savedCounter;
		attacksPerBlock = savedAttacksPerBlock;
		energy = startEnergy;
		charging = false;
		ClearQueue();
		SetInfo("");
		if (titleShown)
		{
			// redone from the menu: no title again
			enemyHP = enemyMaxHP;
			ApplyBossDiscColor(false);
			phase = Phase.Menu;
			LogEvent(t, "tutorial_redone", "");
			return;
		}
		titleShown = true;
		// the disc is small while the title is shown (as the original's after its first lesson) and grows back afterwards
		enemyHP = Mathf.RoundToInt(enemyMaxHP * 0.2f);
		ApplyBossDiscColor(false);
		BeginTitle(t);
	}

	// ------------------------------------------------------------------ title (v8): the original's way
	//
	// Original VisualManager.SetOpenTitle: wait 2 s -> OpenTitle1 appears with UI_TEXT_01 -> 1 s -> OpenTitle2
	// appears with UI_TEXT_01 -> 4 s -> both vanish with UI_TEXT_02. Its OpenTitle1 is the four Chinese characters in
	// a 2 x 2 block (300 pt bold, corners of a rectangle) and OpenTitle2 the small English line. Here the two
	// words take the places of the two rows of the Chinese block: each word fills the width of its row.

	float titleMenuAt;
	bool titleOriginalForTour;

	void BeginTitle(double now)
	{
		phase = Phase.Title;
		SetInfo("");
		AkSoundEngine.SetState("Music_State", "S03_CombatTraining_Finish");
		if (vm != null && vm.OpenTitle1 != null && vm.OpenTitle2 != null)
		{
			PrepareTitleTexts();
			vm.SetOpenTitle();
		}
		titleMenuAt = Time.unscaledTime + 7.8f;
		LogEvent(now, "title_start", "");
	}

	void TitleTick(double now)
	{
		if (phase == Phase.Title && Time.unscaledTime >= titleMenuAt)
		{
			phase = Phase.Menu;
			enemyHP = enemyMaxHP; // the disc slowly grows back to the full black screen
			ApplyBossDiscColor(false);
			StartRoundMusic();
			LogEvent(now, "menu_open", "");
		}
	}

	float MeasureWidth(Text t, string s)
	{
		var gen = t.cachedTextGeneratorForLayout;
		var settings = t.GetGenerationSettings(Vector2.zero);
		return gen.GetPreferredWidth(s, settings) / Mathf.Max(0.01f, t.pixelsPerUnit);
	}

	void PrepareTitleTexts()
	{
		var t1 = vm.OpenTitle1.GetComponent<Text>();
		var t2 = vm.OpenTitle2.GetComponent<Text>();
		if (t1 == null || t2 == null)
		{
			return;
		}
		if (tour && Array.IndexOf(Environment.GetCommandLineArgs(), "-researchTitleOriginal") >= 0)
		{
			return; // developer check: show the original's own title for comparison
		}
		string[] rows = t1.text.Split('\n');
		float refWidth = MeasureWidth(t1, rows[0]);
		int baseSize = t1.fontSize;
		float baseSpacing = t1.lineSpacing;
		string longest = titleUpper.Length >= titleLower.Length ? titleUpper : titleLower;
		float wordWidth = MeasureWidth(t1, longest);
		float size = wordWidth > 1f && refWidth > 1f ? baseSize * refWidth / wordWidth : baseSize * 1.6f;
		size = Mathf.Clamp(size * titleWidthFraction, baseSize, 900f);
		float spacing = baseSpacing * baseSize / size; // keeps the row pitch of the Chinese block
		foreach (var t in new[] { t1, t2 })
		{
			t.fontSize = Mathf.RoundToInt(size);
			t.lineSpacing = spacing;
			t.horizontalOverflow = HorizontalWrapMode.Overflow;
			t.verticalOverflow = VerticalWrapMode.Overflow;
			t.alignment = TextAnchor.MiddleCenter;
			t.resizeTextForBestFit = false;
			t.rectTransform.anchoredPosition = new Vector2(0f, titleYOffset);
		}
		t1.text = titleUpper + "\n ";
		t2.text = " \n" + titleLower;
		LogEvent(ResearchClock.Now, "title_layout", "font_size=" + t1.fontSize + ";line_spacing=" + F(spacing) + ";ref_width=" + F(refWidth) + ";word_width=" + F(wordWidth));
	}

	// ------------------------------------------------------------------ researcher panel (bounded ranges, all logged)

	float Slider(ref float y, float x, float width, string label, float value, float min, float max, string fmt)
	{
		float s = Screen.height / 1080f;
		float rowH = 40 * s;
		var left = new GUIStyle(smallStyle) { alignment = TextAnchor.MiddleRight, wordWrap = false, clipping = TextClipping.Overflow };
		GUI.Label(new Rect(x, y, width * 0.45f, rowH), label, left);
		float v = GUI.HorizontalSlider(new Rect(x + width * 0.48f, y + rowH * 0.45f, width * 0.36f, 12), value, min, max, sliderStyle, thumbStyle);
		var right = new GUIStyle(textStyle) { alignment = TextAnchor.MiddleLeft, fontSize = smallStyle.fontSize };
		GUI.Label(new Rect(x + width * 0.87f, y, width * 0.13f, rowH), v.ToString(fmt, CultureInfo.InvariantCulture), right);
		y += rowH;
		return v;
	}

	void DrawResearcherPanel(float w, float h)
	{
		float s = h / 1080f;
		float width = 1100 * s, x = w * 0.5f - width * 0.5f, y = h * 0.03f;
		Heading(y, w, s, "研究者滑桿", "Researcher sliders   ·   every round logs these values");
		y += 120 * s;
		string before = ParamsLine();
		float cw = Slider(ref y, x, width, "自訂半窗 custom half-window (ms, 0 = off)", customHalfWindowMs, 0f, 200f, "0");
		customHalfWindowMs = cw < 5f ? 0f : Mathf.Round(cw);
		windupMin = Slider(ref y, x, width, "起手最短 startup, shortest (s)", windupMin, 0.3f, 1.5f, "0.00");
		windupMax = Mathf.Max(windupMin + 0.1f, Slider(ref y, x, width, "起手最長 startup, longest (s)", windupMax, 0.6f, 3f, "0.00"));
		comboMin = Mathf.RoundToInt(Slider(ref y, x, width, "連招最少 hits per string, fewest", comboMin, 1f, 8f, "0"));
		comboMax = Mathf.Max(comboMin, Mathf.RoundToInt(Slider(ref y, x, width, "連招最多 hits per string, most", comboMax, 1f, 10f, "0")));
		hitIntervalMin = Slider(ref y, x, width, "連招間隔最短 gap in a string, shortest (s)", hitIntervalMin, 0.2f, 1.5f, "0.00");
		hitIntervalMax = Mathf.Max(hitIntervalMin, Slider(ref y, x, width, "連招間隔最長 gap in a string, longest (s)", hitIntervalMax, 0.2f, 2f, "0.00"));
		stringPauseMin = Slider(ref y, x, width, "兩套之間最短 pause between strings, shortest (s)", stringPauseMin, 0.1f, 2f, "0.00");
		stringPauseMax = Mathf.Max(stringPauseMin, Slider(ref y, x, width, "兩套之間最長 pause between strings, longest (s)", stringPauseMax, 0.1f, 3f, "0.00"));
		staggerPreciseFraction = Slider(ref y, x, width, "硬直門檻 stagger: share parried precisely", staggerPreciseFraction, 0.5f, 1f, "0.00");
		blueShare = Slider(ref y, x, width, "藍光比例 blue (share of hits)", blueShare, 0f, 0.5f, "0.00");
		redStringShare = Slider(ref y, x, width, "紅光比例 red (share of strings)", redStringShare, 0f, 0.5f, "0.00");
		counterWindowSeconds = Slider(ref y, x, width, "反擊時間 quick counter, time after a parry (s)", counterWindowSeconds, 0.1f, 1f, "0.00");
		counterDamage = Mathf.RoundToInt(Slider(ref y, x, width, "反擊傷害 quick counter, damage", counterDamage, 1f, 20f, "0"));
		if (ParamsLine() != before)
		{
			researcherDirty = true;
		}
		y += 16 * s;
		float row = 46 * s;
		if (Link(new Rect(x, y, width * 0.5f, row), "返回設定 back to settings"))
		{
			researcherOpen = false;
			if (researcherDirty && log != null)
			{
				LogEvent(ResearchClock.Now, "researcher_change", ParamsLine());
				researcherDirty = false;
			}
		}
		if (Link(new Rect(x + width * 0.5f, y, width * 0.5f, row), "恢復預設 restore defaults"))
		{
			customHalfWindowMs = 0f;
			windupMin = 0.5f;
			windupMax = 2f;
			comboMin = 2;
			comboMax = 6;
			hitIntervalMin = 0.35f;
			hitIntervalMax = 0.9f;
			stringPauseMin = 0.3f;
			stringPauseMax = 1f;
			staggerPreciseFraction = 1f;
			blueShare = 0.15f;
			redStringShare = 0.2f;
			counterWindowSeconds = 0.5f;
			counterDamage = 5;
			researcherDirty = true;
		}
	}

	bool researcherDirty;

	/// <summary>v8.6: a blue attack is about to land (within 0.5 s of t).</summary>
	bool BlueNear(double t)
	{
		var b = NearestOfKind(t, AttackKind.Blue);
		return b != null && Math.Abs(t - b.landT) <= 0.5;
	}

	// ------------------------------------------------------------------ v8.2 red hold cue, tutorial pacing and skip

	/// <summary>While Space is held (after a short moment) the triangle turns one full circle in the time left of redHoldSeconds; a full circle = ready.</summary>
	float RedSpinExtra(double now)
	{
		if (true) // v8.3: the turning triangle looked out of place; the hold is shown with particles instead (see UpdateChargeParticles)
		{
			return 0f;
		}
		#pragma warning disable 0162
		if (!guardHeld || redHoldPulsed || phase != Phase.Running || !specialsEnabled && !tutorialActive)
		{
			return 0f;
		}
		double held = now - guardDownT;
		const double lead = 0.15;
		if (held < lead || redHoldSeconds <= lead + 0.05f)
		{
			return 0f;
		}
		return 360f / (redHoldSeconds - (float)lead);
	}

	[Header("v8.2 tutorial pacing")]
	[Tooltip("Seconds between the end of one tutorial step and the first attack or energy of the next, so the new text can be read.")]
	public float tutorialStepGap = 4f;
	[Tooltip("The gap between the two attack parts of the first lessons is shorter: the text is nearly the same.")]
	public float tutorialAttackGap = 1f;
	public float tutorialSkipHoldSeconds = 1.5f;
	double tutorialHoldUntil;
	int pendingEnergy = -1;
	double skipHoldStart = -1;

	void TutorialSkipCheck(double now)
	{
		if (!tutorialActive || phase != Phase.Running || autotest)
		{
			skipHoldStart = -1;
			return;
		}
		bool held = Application.isFocused && (Input.GetKey(KeyCode.Return) || Input.GetKey(KeyCode.KeypadEnter) || RawInputPoller.IsKeyHeld(0x0D));
		if (!held)
		{
			skipHoldStart = -1;
			return;
		}
		if (skipHoldStart < 0)
		{
			skipHoldStart = now;
		}
		if (now - skipHoldStart >= tutorialSkipHoldSeconds)
		{
			skipHoldStart = -1;
			LogEvent(now, "tutorial_skipped", "step=" + (tutorialStep + 1));
			EndBlock(now, "tutorial_skipped");
		}
	}

	float SkipProgress(double now)
	{
		return skipHoldStart < 0 ? 0f : Mathf.Clamp01((float)((now - skipHoldStart) / tutorialSkipHoldSeconds));
	}
}
