// Research-mode addition (not part of the original game *Finding*).
// Editor helpers: create the research scene as a copy of the original scene, and build a
// Windows player that records the git commit it was built from.
// Usable from the menu (Research/...) or in batch mode with -executeMethod.

using System;
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class ResearchSetup
{
	const string OriginalScene = "Assets/SAMURAI.unity";
	const string ResearchScene = "Assets/Research/ParryResearch.unity";
	const string DefaultBuildDir = "Builds/ParryResearch";

	/// <summary>v8.7: -researchBuildDir <folder> builds elsewhere, so a running copy of the game does not block a build.</summary>
	static string BuildPath
	{
		get
		{
			var args = Environment.GetCommandLineArgs();
			int i = Array.IndexOf(args, "-researchBuildDir");
			string dir = i >= 0 && i + 1 < args.Length ? args[i + 1] : DefaultBuildDir;
			return dir.TrimEnd((char)47) + "/ParryResearch.exe";
		}
	}

	[MenuItem("Research/Create Research Scene")]
	public static void CreateScene()
	{
		if (!File.Exists(ResearchScene))
		{
			if (!AssetDatabase.CopyAsset(OriginalScene, ResearchScene))
			{
				throw new Exception("Could not copy " + OriginalScene);
			}
			AssetDatabase.Refresh();
			UnityEngine.Debug.Log("Research scene created: " + ResearchScene);
		}
		EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ResearchScene, true) };
	}

	/// <summary>v8.2: the original project had Unity audio off (Wwise only); the blue and red cue sounds use Unity audio. ProjectSettings is not in the repository, so the build switches it on.</summary>
	internal static void EnableUnityAudio()
	{
		var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/AudioManager.asset");
		if (assets == null || assets.Length == 0)
		{
			return;
		}
		var so = new SerializedObject(assets[0]);
		var p = so.FindProperty("m_DisableAudio");
		if (p != null && p.boolValue)
		{
			p.boolValue = false;
			so.ApplyModifiedProperties();
			AssetDatabase.SaveAssets();
		}
	}

	[MenuItem("Research/Build Windows Player")]
	public static void BuildWindows()
	{
		CreateScene();
		EnableUnityAudio();
		string commit = Git("rev-parse --short HEAD");
		string dirty = Git("status --porcelain -- Assets/Research");
		string info = "commit " + commit + (string.IsNullOrEmpty(dirty) ? "" : " +uncommitted research changes") +
			"; built " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
		Directory.CreateDirectory(Application.streamingAssetsPath);
		File.WriteAllText(Path.Combine(Application.streamingAssetsPath, "research_build_info.txt"), info);
		AssetDatabase.Refresh();

		var options = new BuildPlayerOptions
		{
			scenes = new[] { ResearchScene },
			locationPathName = BuildPath,
			target = BuildTarget.StandaloneWindows64,
			options = BuildOptions.None
		};
		BuildReport report = BuildPipeline.BuildPlayer(options);
		UnityEngine.Debug.Log("Build result: " + report.summary.result + " -> " + BuildPath + " (" + info + ")");
		if (Application.isBatchMode && report.summary.result != BuildResult.Succeeded)
		{
			EditorApplication.Exit(1);
		}
	}

	static string Git(string args)
	{
		try
		{
			var psi = new ProcessStartInfo("git", args)
			{
				RedirectStandardOutput = true,
				UseShellExecute = false,
				CreateNoWindow = true,
				WorkingDirectory = Directory.GetParent(Application.dataPath).FullName
			};
			using (var p = Process.Start(psi))
			{
				string o = p.StandardOutput.ReadToEnd();
				p.WaitForExit(5000);
				return o.Trim();
			}
		}
		catch (Exception)
		{
			return "unknown";
		}
	}
}
