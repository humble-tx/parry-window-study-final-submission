// Research-mode addition (not part of the original game *Finding*).
// Writes one folder per session with three CSV files and a metadata file.
// Every line is flushed immediately so that a crash loses at most one row.

using System;
using System.Globalization;
using System.IO;
using System.Text;

public sealed class ResearchLogger : IDisposable
{
	public const string AttackHeader =
		"block,condition,precise_half_ms,pilot,attack_idx,string_id,string_pos,string_len,life,enemy_round,type,kind,startup_s," +
		"windup_mode,cue_seek_ms,gap_s,after_stagger,spawn_t,land_t,outcome,resolve_t,accepted_press_t,accepted_offset_ms,accepted_half_ms," +
		"first_press_offset_ms,guard_presses,state_at_land,energy_before,energy_after,enemy_hp_after";

	public const string PressHeader =
		"block,condition,precise_half_ms,pilot,t,frame_t,source,key,action,status,mash_k,effective_half_ms," +
		"ref_attack_idx,ref_type,offset_ms,energy,charging,life";

	public const string EventHeader = "block,condition,pilot,t,event,detail";

	// v6: ratings typed in the game after each round, before the results are shown.
	public const string RatingHeader =
		"block,condition,precise_half_ms,pilot,participant,windup_mode,end_reason,satisfaction,frustration,engagement,local_time,forgiving,preference,study_round,order,mode";

	readonly StreamWriter attacks;
	readonly StreamWriter presses;
	readonly StreamWriter events;
	readonly StreamWriter ratings;

	public string Folder { get; private set; }

	/// <param name="suffix">Appended to the folder name, e.g. "_P01_v6" (participant code and version).</param>
	public ResearchLogger(string root, string suffix = "")
	{
		string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
		Folder = Path.Combine(root, "session_" + stamp + suffix);
		Directory.CreateDirectory(Folder);
		attacks = Open("attacks.csv", AttackHeader);
		presses = Open("presses.csv", PressHeader);
		events = Open("events.csv", EventHeader);
		ratings = Open("ratings.csv", RatingHeader);
	}

	public void Rating(params object[] fields)
	{
		ratings.WriteLine(Join(fields));
	}

	StreamWriter Open(string name, string header)
	{
		var w = new StreamWriter(Path.Combine(Folder, name), false, new UTF8Encoding(true));
		w.AutoFlush = true;
		w.WriteLine(header);
		return w;
	}

	/// <summary>v9 (web): the session's files as one text, each introduced by a line "=== name ===", for a download.</summary>
	public string ReadAll()
	{
		var sb = new StringBuilder();
		foreach (string f in Directory.GetFiles(Folder))
		{
			sb.Append("=== ").Append(Path.GetFileName(f)).Append(" ===\n");
			// the log files are still open for writing; read them with sharing allowed (a plain ReadAllText fails in the browser)
			using (var fs = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
			using (var sr = new StreamReader(fs, Encoding.UTF8))
			{
				sb.Append(sr.ReadToEnd()).Append("\n");
			}
		}
		return sb.ToString();
	}

	public void WriteMeta(string text)
	{
		File.WriteAllText(Path.Combine(Folder, "meta.txt"), text, new UTF8Encoding(true));
	}

	/// <summary>Attack rows written outside the tutorial (v9.9: used to tell whether there is new data to save).</summary>
	public int PlayAttackRows { get; private set; }

	public void Attack(params object[] fields)
	{
		attacks.WriteLine(Join(fields));
		if (fields.Length > 1 && !string.Equals(fields[1] as string, "tutorial", StringComparison.Ordinal))
		{
			PlayAttackRows++;
		}
	}

	public void Press(params object[] fields)
	{
		presses.WriteLine(Join(fields));
	}

	public void Event(params object[] fields)
	{
		events.WriteLine(Join(fields));
	}

	static string Join(object[] fields)
	{
		var sb = new StringBuilder();
		for (int i = 0; i < fields.Length; i++)
		{
			if (i > 0)
			{
				sb.Append(',');
			}
			sb.Append(Format(fields[i]));
		}
		return sb.ToString();
	}

	static string Format(object v)
	{
		if (v == null)
		{
			return "";
		}
		if (v is double d)
		{
			return double.IsNaN(d) || double.IsInfinity(d) ? "" : d.ToString("0.####", CultureInfo.InvariantCulture);
		}
		if (v is float f)
		{
			return float.IsNaN(f) || float.IsInfinity(f) ? "" : f.ToString("0.####", CultureInfo.InvariantCulture);
		}
		if (v is bool b)
		{
			return b ? "1" : "0";
		}
		string s = Convert.ToString(v, CultureInfo.InvariantCulture);
		if (s.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0)
		{
			s = "\"" + s.Replace("\"", "\"\"") + "\"";
		}
		return s;
	}

	public void Dispose()
	{
		attacks.Dispose();
		presses.Dispose();
		events.Dispose();
		ratings.Dispose();
	}
}
