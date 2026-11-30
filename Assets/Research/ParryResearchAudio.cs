// Research-mode addition (v8.2; not part of the original game Sword Zen).
//
// Cue sounds for the blue and red attacks. The original has only the sword and arrow wind-up sounds (Wwise),
// so blue and red get their own. Files are looked for in StreamingAssets/research_sfx/ as blue_cue and red_cue
// (.wav, .ogg or .mp3); when a file is missing a short synthesized sound stands in, so the two attacks always
// sound different from the normal ones and from each other. A clip is started so that it ends at the impact
// (or, if it is longer than the wind-up, from the part that leads into the impact), like the original cues.
// Unity's own audio is switched on for this (the original project had it off and used Wwise only).

using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

public partial class ParryResearchController
{
	AudioClip blueClip, redClip, preciseSwordClip, preciseArrowClip;
	string blueClipSource = "synthesized", redClipSource = "synthesized", preciseSwordSource = "original (Wwise)", preciseArrowSource = "original (Wwise)";
	readonly AudioSource[] sfxSources = new AudioSource[8];
	int sfxNext;

	void InitSfx()
	{
		if (FindObjectOfType<AudioListener>() == null)
		{
			var cam = Camera.main;
			(cam != null ? cam.gameObject : gameObject).AddComponent<AudioListener>();
		}
		for (int i = 0; i < sfxSources.Length; i++)
		{
			var go = new GameObject("SpecialCue" + i);
			go.transform.SetParent(transform, false);
			var s = go.AddComponent<AudioSource>();
			s.playOnAwake = false;
			s.spatialBlend = 0f;
			s.volume = 0.8f;
			sfxSources[i] = s;
		}
		blueClip = MakeBlueClip();
		redClip = MakeRedClip();
		StartCoroutine(LoadCustomClips());
	}

	IEnumerator LoadCustomClips()
	{
		foreach (string name in new[] { "blue_cue", "red_cue", "precise_sword", "precise_arrow" })
		{
			foreach (string ext in new[] { ".wav", ".ogg", ".mp3" })
			{
				string path = Application.streamingAssetsPath + "/research_sfx/" + name + ext; // a URL in the browser build
#if !UNITY_WEBGL || UNITY_EDITOR
				if (!File.Exists(path))
				{
					continue;
				}
#endif
				AudioType type = ext == ".wav" ? AudioType.WAV : ext == ".ogg" ? AudioType.OGGVORBIS : AudioType.MPEG;
				using (var req = UnityWebRequestMultimedia.GetAudioClip(path.Contains("://") ? path : "file:///" + path.Replace('\\', '/'), type))
				{
					yield return req.SendWebRequest();
					if (!req.isNetworkError && !req.isHttpError)
					{
						var clip = DownloadHandlerAudioClip.GetContent(req);
						if (name == "blue_cue")
						{
							blueClip = clip;
							blueClipSource = name + ext;
						}
						else if (name == "red_cue")
						{
							redClip = clip;
							redClipSource = name + ext;
						}
						else if (name == "precise_sword")
						{
							preciseSwordClip = clip;
							preciseSwordSource = name + ext;
						}
						else
						{
							preciseArrowClip = clip;
							preciseArrowSource = name + ext;
						}
					}
				}
				break;
			}
		}
	}

	string SfxSummary()
	{
		return "blue cue: " + blueClipSource + " (" + F(blueClip.length) + " s); red cue: " + redClipSource + " (" + F(redClip.length) + " s, starts with the attack); precise parry: sword " + preciseSwordSource + ", arrow " + preciseArrowSource;
	}

	/// <summary>v8.3: a file replaces every precise-parry sound (normal parries keep the original).</summary>
	bool PlayPreciseFile(AttackType type)
	{
		AudioClip preciseClip = type == AttackType.Sword ? preciseSwordClip : preciseArrowClip;
		if (preciseClip == null)
		{
			return false;
		}
		var s = sfxSources[sfxNext++ % sfxSources.Length];
		s.Stop();
		s.clip = null;
		s.volume = 0.8f;
#if UNITY_WEBGL && !UNITY_EDITOR
		// v9.8: in the browser the Wwise effects are evened out and turned down (WebAudio), so these recordings (about 10 dB
		// louder) are brought down to a little above them: a hint should be somewhat louder, not startling
		s.PlayOneShot(preciseClip, 0.47f);
#else
		s.PlayOneShot(preciseClip, 1f);
#endif
		return true;
	}

	void PlaySpecialCue(EnemyAttack a)
	{
		AudioClip clip = a.kind == AttackKind.Blue ? blueClip : redClip;
		if (clip == null)
		{
			return;
		}
		double remaining = Math.Max(0.0, a.landT - ResearchClock.Now);
		double len = clip.length;
		double delay = remaining > len ? remaining - len : 0.0;
		double offset = remaining < len ? len - remaining : 0.0;
		if (a.kind == AttackKind.Red)
		{
			// v8.3: the red sound starts together with the attack
			delay = 0.0;
			offset = 0.0;
		}
		var s = sfxSources[sfxNext++ % sfxSources.Length];
		s.Stop();
		s.clip = clip;
#if UNITY_WEBGL && !UNITY_EDITOR
		s.volume = a.kind == AttackKind.Red ? 0.37f : 0.5f; // see PlayPreciseFile (v9.8, levels redone in v9.9)
#else
		s.volume = 0.8f;
#endif
		s.time = (float)Math.Min(offset, Math.Max(0.0, len - 0.02));
		s.PlayScheduled(AudioSettings.dspTime + delay);
		a.cueSeekMs = (int)Math.Round(offset * 1000.0);
		LogEvent(ResearchClock.Now, "cue_special", "attack=" + a.index + ";kind=" + a.kind.ToString().ToLowerInvariant() + ";clip_s=" + F(len) + ";delay_s=" + F(delay) + ";seek_s=" + F(offset));
	}

	// ------------------------------------------------------------------ stand-in sounds

	const int Rate = 44100;

	/// <summary>Blue: a bright rising chirp with a fast shimmer, a clean sharp end.</summary>
	static AudioClip MakeBlueClip()
	{
		float seconds = 0.8f;
		int n = (int)(Rate * seconds);
		var data = new float[n];
		double phase = 0, phase2 = 0;
		for (int i = 0; i < n; i++)
		{
			double t = (double)i / n;
			double f = 500.0 * Math.Pow(3.6, t);           // 500 -> 1800 Hz
			phase += 2 * Math.PI * f / Rate;
			phase2 += 2 * Math.PI * f * 2.01 / Rate;
			double env = Math.Pow(t, 1.5) * (t < 0.97 ? 1.0 : (1.0 - t) / 0.03);
			double shimmer = 0.75 + 0.25 * Math.Sin(2 * Math.PI * 16 * t * seconds);
			data[i] = (float)((Math.Sin(phase) * 0.7 + Math.Sin(phase2) * 0.3) * env * shimmer * 0.6);
		}
		var clip = AudioClip.Create("blue_cue_synth", n, 1, Rate, false);
		clip.SetData(data, 0);
		return clip;
	}

	/// <summary>Red: a low, swelling, pulsing drone with a rough edge.</summary>
	static AudioClip MakeRedClip()
	{
		float seconds = 1.4f;
		int n = (int)(Rate * seconds);
		var data = new float[n];
		double phase = 0;
		var rng = new System.Random(7);
		for (int i = 0; i < n; i++)
		{
			double t = (double)i / n;
			double f = 70.0 + 95.0 * t * t;                // 70 -> 165 Hz
			phase += 2 * Math.PI * f / Rate;
			double saw = 2.0 * (phase / (2 * Math.PI) % 1.0) - 1.0;
			double env = Math.Pow(t, 1.2) * (t < 0.97 ? 1.0 : (1.0 - t) / 0.03);
			double pulse = 0.6 + 0.4 * Math.Sin(2 * Math.PI * (3 + 6 * t) * t * seconds);
			double noise = (rng.NextDouble() * 2 - 1) * 0.15;
			data[i] = (float)((saw * 0.55 + Math.Sin(phase) * 0.45 + noise) * env * pulse * 0.7);
		}
		var clip = AudioClip.Create("red_cue_synth", n, 1, Rate, false);
		clip.SetData(data, 0);
		return clip;
	}
}
