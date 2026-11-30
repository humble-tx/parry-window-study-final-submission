// Research-mode addition (v9, web build; not part of the original game Sword Zen).
// Editor helpers for the WebGL build: prepare the audio the browser build plays in place of Wwise, and build it.
// Batch use:
//   Unity -batchmode -projectPath ... -executeMethod ResearchWebSetup.PrepareAudio -researchAudioDir <folder of wavs> -quit
//   Unity -batchmode -projectPath ... -executeMethod ResearchWebSetup.BuildWebGL [-researchBuildDir Builds/ParryWeb] -quit

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Xml;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public class WebAudioImport : AssetPostprocessor
{
	void OnPreprocessAudio()
	{
		if (!assetPath.StartsWith("Assets/Resources/WebAudio/") && !assetPath.StartsWith("Assets/WebAudioStore/"))
		{
			return;
		}
		var imp = (AudioImporter)assetImporter;
		var s = new AudioImporterSampleSettings
		{
			loadType = AudioClipLoadType.CompressedInMemory,
			compressionFormat = AudioCompressionFormat.Vorbis,
			quality = 0.4f,
			sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate
		};
		imp.defaultSampleSettings = s;
		imp.SetOverrideSampleSettings("WebGL", s);
		imp.forceToMono = false;
	}
}

public static class ResearchWebSetup
{
	const string Banks = "Assets/StreamingAssets/Audio/GeneratedSoundBanks/Windows/SoundbanksInfo.xml";
	const string OutDir = "Assets/WebAudioStore"; // kept outside Resources so Windows builds do not carry it
	const string LiveDir = "Assets/Resources/WebAudio";
	const string MapFile = "Assets/Resources/webaudio_map.txt";

	static string Arg(string name, string fallback)
	{
		var args = Environment.GetCommandLineArgs();
		int i = Array.IndexOf(args, name);
		return i >= 0 && i + 1 < args.Length ? args[i + 1] : fallback;
	}

	[MenuItem("Research/Prepare Web Audio")]
	public static void PrepareAudio()
	{
		string src = Arg("-researchAudioDir", @"D:\game\音效\原版剑入禅境音效");
		var doc = new XmlDocument();
		doc.Load(Banks);
		Directory.CreateDirectory(OutDir);
		var sb = new StringBuilder();
		int files = 0, events = 0;
		var seen = new HashSet<string>();
		foreach (XmlNode ev in doc.SelectNodes("//Event"))
		{
			string name = ev.Attributes["Name"].Value;
			if (name == "Play_SZ_Music")
			{
				continue; // the adaptive music is not reproduced in the browser build
			}
			var ids = new List<string>();
			foreach (XmlNode f in ev.SelectNodes(".//File"))
			{
				string id = f.Attributes["Id"].Value;
				string wav = Path.Combine(src, id + ".wav");
				if (!File.Exists(wav))
				{
					continue;
				}
				if (seen.Add(id))
				{
					File.Copy(wav, Path.Combine(OutDir, id + ".wav"), true);
					files++;
				}
				ids.Add(id);
			}
			if (ids.Count > 0)
			{
				bool loop = ev.Attributes["DurationType"] != null && ev.Attributes["DurationType"].Value == "Infinite";
				sb.Append(name).Append('\t').Append(loop ? "loop" : "once").Append('\t').Append(string.Join(",", ids.ToArray())).Append('\t').Append(ev.Attributes["Id"].Value).Append('\n');
				events++;
			}
		}
		File.WriteAllText(MapFile, sb.ToString());
		AssetDatabase.Refresh();
		UnityEngine.Debug.Log("Web audio: " + events + " events, " + files + " files");
	}

	[MenuItem("Research/Build WebGL Player")]
	public static void BuildWebGL()
	{
		ResearchSetup.CreateScene();
		ResearchSetup.EnableUnityAudio();
		string dir = Arg("-researchBuildDir", "Builds/ParryWeb");
		string moved = AssetDatabase.MoveAsset(OutDir, LiveDir);
		if (!string.IsNullOrEmpty(moved))
		{
			UnityEngine.Debug.LogError("Could not move the web audio into Resources: " + moved);
		}
		// the moved recordings must be imported at their new place, or the player build carries no sounds (v9.3 had none)
		AssetDatabase.ImportAsset(LiveDir, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
		AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
		string[] moved_wavs = Directory.GetFiles(LiveDir, "*.wav");
		UnityEngine.Debug.Log("Web audio in Resources: " + moved_wavs.Length + " files; first clip loads: " + (moved_wavs.Length > 0 && AssetDatabase.LoadAssetAtPath<AudioClip>(moved_wavs[0].Replace('\\', '/')) != null));
		PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled; // plain files work on any static host
		PlayerSettings.WebGL.memorySize = 512;
		PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
		PlayerSettings.WebGL.template = "PROJECT:Parry";
		// the Wwise banks are of no use in the browser (13 MB): set them aside for the build
		if (!AssetDatabase.IsValidFolder("Assets/WebBanksStore"))
		{
			AssetDatabase.CreateFolder("Assets", "WebBanksStore");
		}
		string sbMoved = AssetDatabase.MoveAsset("Assets/StreamingAssets/Audio", "Assets/WebBanksStore/Audio");
		var options = new BuildPlayerOptions
		{
			scenes = new[] { "Assets/Research/ParryResearch.unity" },
			locationPathName = dir,
			target = BuildTarget.WebGL,
			options = BuildOptions.None
		};
		BuildReport report = BuildPipeline.BuildPlayer(options);
		AssetDatabase.MoveAsset(LiveDir, OutDir);
		if (string.IsNullOrEmpty(sbMoved))
		{
			AssetDatabase.MoveAsset("Assets/WebBanksStore/Audio", "Assets/StreamingAssets/Audio");
		}
		UnityEngine.Debug.Log("Build result: " + report.summary.result + " -> " + dir);
		if (Application.isBatchMode && report.summary.result != BuildResult.Succeeded)
		{
			EditorApplication.Exit(1);
		}
	}
}
