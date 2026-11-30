// Research-mode addition (not part of the original game *Finding*).
// Replaces the original rotating square with a triangle that shows the player's energy:
// 30 slots, 10 per side. Energy doubles as health; the filled body is the last point of health.
//
// Charging display:
//  - slots light up one by one while the attack key is held;
//  - the first group of 10 fills evenly over chargeMin seconds;
//  - further full groups fill evenly between chargeMin and chargeFull;
//  - a group that is complete glows brighter: that much energy will be released.

using Shapes;
using UnityEngine;

public class EnergyTriangle : MonoBehaviour
{
	public int slotsPerSide = 10;
	public float outerRadius = 1.1f; // v8.1: was 1.35, closer to the player shape
	public float bodyRadius = 0.55f;
	public float slotThickness = 0.12f;
	[Range(0.2f, 1f)]
	public float slotFill = 0.75f;

	public Color slotColor = Color.white;
	public float emptyAlpha = 0.08f;
	public float storedAlpha = 0.35f;
	public float chargingAlpha = 0.65f;
	public float readyAlpha = 1f;
	public Color bodyColor = new Color(0.95f, 0.95f, 0.95f, 1f);
	public Color lastLifeBodyColor = new Color(0.42f, 0.42f, 0.42f, 1f);

	Triangle body;
	Rectangle[] slots;
	float pulseStart = -10f;
	float pulseAmount;
	const float PulseSeconds = 0.25f;

	/// <summary>v7: a brief, soft brightening of all slots (red-attack hold cue).</summary>
	public void Pulse(float amount)
	{
		pulseStart = Time.unscaledTime;
		pulseAmount = amount;
	}

	float flashStart = -10f;
	float flashSeconds = 0.4f;
	Color flashColor = Color.red;

	/// <summary>v8: a single colour flash of the whole shape (quick-counter cue).</summary>
	public void Flash(Color c, float seconds)
	{
		flashStart = Time.unscaledTime;
		flashSeconds = seconds;
		flashColor = c;
	}

	public int SlotCount => slots == null ? 0 : slots.Length;

	/// <summary>v6: distance from the centre to the player shape's farthest vertex (precise-zone circle).</summary>
	public float FarthestVertexRadius => bodyRadius * transform.lossyScale.x;

	/// <summary>v6: distance from the centre to the energy triangle's outer vertices.</summary>
	public float OuterVertexRadius => outerRadius * transform.lossyScale.x;

	public void Build()
	{
		Vector3[] v = new Vector3[3];
		// Top vertex first, then clockwise, so slots fill from the top going right.
		float[] angles = { 90f, -30f, 210f };
		for (int i = 0; i < 3; i++)
		{
			float a = angles[i] * Mathf.Deg2Rad;
			v[i] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
		}

		var bodyGo = new GameObject("Body");
		bodyGo.transform.SetParent(transform, false);
		body = bodyGo.AddComponent<Triangle>();
		body.A = v[0] * bodyRadius;
		body.B = v[1] * bodyRadius;
		body.C = v[2] * bodyRadius;
		body.Border = false;
		body.Color = bodyColor;

		slots = new Rectangle[slotsPerSide * 3];
		for (int side = 0; side < 3; side++)
		{
			Vector3 from = v[side] * outerRadius;
			Vector3 to = v[(side + 1) % 3] * outerRadius;
			Vector3 dir = to - from;
			float slotLen = dir.magnitude / slotsPerSide;
			float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
			for (int k = 0; k < slotsPerSide; k++)
			{
				var go = new GameObject("Slot" + (side * slotsPerSide + k));
				go.transform.SetParent(transform, false);
				go.transform.localPosition = Vector3.Lerp(from, to, (k + 0.5f) / slotsPerSide);
				go.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
				var r = go.AddComponent<Rectangle>();
				r.Type = Rectangle.RectangleType.HardSolid;
				r.Pivot = RectPivot.Center;
				r.Width = slotLen * slotFill;
				r.Height = slotThickness;
				r.Color = WithAlpha(emptyAlpha);
				slots[side * slotsPerSide + k] = r;
			}
		}
	}

	Color WithAlpha(float a)
	{
		return new Color(slotColor.r, slotColor.g, slotColor.b, a);
	}

	/// <summary>Time (s into the charge) at which full group j (1-based) of n is complete.</summary>
	public static double GroupCompleteTime(int j, int n, double chargeMin, double chargeFull)
	{
		if (j <= 1 || n <= 1)
		{
			return chargeMin;
		}
		return chargeMin + (double)(j - 1) / (n - 1) * (chargeFull - chargeMin);
	}

	/// <summary>Number of full groups that are complete after holding for 'elapsed' seconds.</summary>
	public static int GroupsComplete(double elapsed, int n, double chargeMin, double chargeFull)
	{
		int count = 0;
		for (int j = 1; j <= n; j++)
		{
			if (elapsed >= GroupCompleteTime(j, n, chargeMin, chargeFull))
			{
				count++;
			}
		}
		return count;
	}

	public void Render(int energy, int unit, bool charging, double chargeElapsed, double chargeMin, double chargeFull, bool alive)
	{
		if (slots == null)
		{
			return;
		}
		int n = unit > 0 ? energy / unit : 0;
		for (int i = 0; i < slots.Length; i++)
		{
			float alpha;
			if (i >= energy)
			{
				alpha = emptyAlpha;
			}
			else if (!charging || i >= n * unit)
			{
				alpha = storedAlpha;
			}
			else
			{
				int g = i / unit;
				int k = i % unit;
				double start = g == 0 ? 0.0 : GroupCompleteTime(g, n, chargeMin, chargeFull);
				double end = GroupCompleteTime(g + 1, n, chargeMin, chargeFull);
				if (chargeElapsed >= end)
				{
					alpha = readyAlpha;
				}
				else if (chargeElapsed >= start + (k + 1) / (double)unit * (end - start))
				{
					alpha = chargingAlpha;
				}
				else
				{
					alpha = storedAlpha;
				}
			}
			float p = Time.unscaledTime - pulseStart;
			if (p >= 0f && p < PulseSeconds)
			{
				alpha = Mathf.Min(1f, alpha + pulseAmount * (1f - p / PulseSeconds));
			}
			Color sc = WithAlpha(alpha);
			float f = 1f - (Time.unscaledTime - flashStart) / flashSeconds;
			if (f > 0f && f <= 1f)
			{
				sc = Color.Lerp(sc, new Color(flashColor.r, flashColor.g, flashColor.b, Mathf.Max(alpha, 0.9f)), f);
			}
			slots[i].Color = sc;
		}
		body.Color = energy > 0 ? bodyColor : lastLifeBodyColor;
		float fb = 1f - (Time.unscaledTime - flashStart) / flashSeconds;
		if (fb > 0f && fb <= 1f)
		{
			body.Color = Color.Lerp(body.Color, flashColor, fb);
		}
		body.enabled = alive;
	}
}
