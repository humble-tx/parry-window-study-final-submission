// Research-mode addition (v8.3; not part of the original game Sword Zen).
//
// Cue for holding Space (the red attack's hold), after the long-press parry of Nine Sols:
// while Space is held, sparse particles drift in a counter-clockwise spiral towards the centre; when the hold is long
// enough the stream gets denser (and the triangle pulses, as before); when Space is released after a full hold,
// the particles burst out from the centre. The particles are the original game's small rectangles (the material of
// its attack particle) in the blue of the blue attack (the original's ending blue).

using UnityEngine;

public partial class ParryResearchController
{
	ParticleSystem chargePS, readyPS, burstPS;

	[Header("v8.3 hold cue (particles)")]
	public float chargeStartDelay = 0.12f;
	public float chargeSparseRate = 16f;
	public float chargeReadyRate = 42f;
	public float chargeRadius = 3.4f;
	public int burstCount = 80;

	void EnsureChargeParticles()
	{
		if (chargePS != null || vm == null)
		{
			return;
		}
		Material mat = null;
		if (vm.attackParticle != null)
		{
			var pr = vm.attackParticle.GetComponentInChildren<ParticleSystemRenderer>(true);
			if (pr != null)
			{
				mat = pr.sharedMaterial;
			}
		}
		if (mat == null)
		{
			mat = new Material(Shader.Find("Sprites/Default"));
		}
		chargePS = MakePS("HoldCharge", mat, true);
		readyPS = MakePS("HoldReady", mat, true);
		burstPS = MakePS("HoldBurst", mat, false);
		ConfigureCharge(chargePS, true);
		ConfigureCharge(readyPS, false);
		ConfigureBurst(burstPS);
	}

	ParticleSystem MakePS(string name, Material mat, bool loop)
	{
		var go = new GameObject(name);
		go.transform.position = vm.transform.position + new Vector3(0f, 0f, -0.5f);
		go.transform.SetParent(transform, true);
		var ps = go.AddComponent<ParticleSystem>();
		ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
		var r = go.GetComponent<ParticleSystemRenderer>();
		r.sharedMaterial = mat;
		r.renderMode = ParticleSystemRenderMode.Billboard;
		r.sortingOrder = 50;
		var main = ps.main;
		main.loop = loop;
		main.playOnAwake = false;
		main.simulationSpace = ParticleSystemSimulationSpace.World;
		return ps;
	}

	void ConfigureCharge(ParticleSystem ps, bool inward)
	{
		var main = ps.main;
		main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.7f);
		main.startSpeed = 0f;
		main.startSize3D = true;
		main.startSizeX = new ParticleSystem.MinMaxCurve(0.12f, 0.3f);
		main.startSizeY = new ParticleSystem.MinMaxCurve(0.07f, 0.18f);
		main.startSizeZ = 0.1f;
		main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
		main.startColor = blueRingColor;
		main.maxParticles = 300;
		var em = ps.emission;
		em.rateOverTime = 0f;
		var shape = ps.shape;
		// v8.6: particles of the build-up (before the hold is long enough) are emitted by hand from a loose band between
		// 1.2 and 2.4 x the vertex radius, each with exactly the lifetime it needs to reach the centre, where it vanishes.
		// After the hold is long enough, new particles are born in a loose band around the vertex radius and only turn.
		float vr = ringREnd > 0.1f ? ringREnd : 1f;
		shape.enabled = !inward;
		shape.shapeType = ParticleSystemShapeType.Circle;
		shape.radius = vr * 1.35f;
		shape.radiusThickness = 0.5f;
		var vel = ps.velocityOverLifetime;
		vel.enabled = true;
		vel.space = ParticleSystemSimulationSpace.Local;
		vel.x = 0f;
		vel.y = 0f;
		vel.z = 0f;
		vel.orbitalX = 0f;
		vel.orbitalY = 0f;
		vel.orbitalZ = -3.2f; // negative z turns counter-clockwise seen from the front
		vel.radial = inward ? -(ringREnd > 0.1f ? ringREnd : 1f) * ChargeSpeedFactor : 0f;
		var size = ps.sizeOverLifetime;
		size.enabled = true;
		size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.7f), new Keyframe(0.7f, 1f), new Keyframe(1f, 0.15f)));
	}

	void ConfigureBurst(ParticleSystem ps)
	{
		var main = ps.main;
		main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.75f);
		main.startSpeed = new ParticleSystem.MinMaxCurve(5f, 12f);
		main.startSize3D = true;
		main.startSizeX = new ParticleSystem.MinMaxCurve(0.1f, 0.38f);
		main.startSizeY = new ParticleSystem.MinMaxCurve(0.05f, 0.16f);
		main.startSizeZ = 0.1f;
		main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
		main.startColor = blueRingColor;
		main.maxParticles = 400;
		var em = ps.emission;
		em.rateOverTime = 0f;
		var shape = ps.shape;
		shape.enabled = true;
		shape.shapeType = ParticleSystemShapeType.Circle;
		shape.radius = 0.25f;
		shape.radiusThickness = 1f;
		var size = ps.sizeOverLifetime;
		size.enabled = true;
		size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.1f)));
		var col = ps.colorOverLifetime;
		col.enabled = true;
		var g = new Gradient();
		g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
			new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.6f), new GradientAlphaKey(0f, 1f) });
		col.color = g;
	}

	/// <summary>Space held on its own (no attack key) for a moment: sparse inward spiral; denser once the hold is long enough.</summary>
	void UpdateChargeParticles(double now)
	{
		EnsureChargeParticles();
		if (chargePS == null)
		{
			return;
		}
		// v8.6: also while the attack key is held (a charge in progress): the long press still works then
		bool on = guardHeld && alive && phase == Phase.Running && (specialsEnabled || tutorialActive) &&
			now - guardDownT >= chargeStartDelay;
		var emReady = readyPS.emission;
		if (!on)
		{
			emReady.rateOverTime = 0f;
			chargeAcc = 0f;
			return;
		}
		if (!chargePS.isPlaying)
		{
			chargePS.Play();
		}
		if (!readyPS.isPlaying)
		{
			readyPS.Play();
		}
		bool ready = now - guardDownT >= redHoldSeconds;
		emReady.rateOverTime = ready ? chargeReadyRate : 0f;
		if (ready)
		{
			chargeAcc = 0f;
			return; // ready: nothing more is drawn in; the earlier particles finish their way to the centre
		}
		chargeAcc += chargeSparseRate * Time.unscaledDeltaTime;
		float vr = ringREnd > 0.1f ? ringREnd : 1f;
		float speed = vr * ChargeSpeedFactor;
		Vector3 c = chargePS.transform.position;
		while (chargeAcc >= 1f)
		{
			chargeAcc -= 1f;
			float r = UnityEngine.Random.Range(1.2f * vr, 2.4f * vr);
			float ang = UnityEngine.Random.value * Mathf.PI * 2f;
			var ep = new ParticleSystem.EmitParams();
			ep.position = c + new Vector3(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r, 0f);
			ep.startLifetime = r / speed;
			chargePS.Emit(ep, 1);
		}
	}

	float chargeAcc;
	const float ChargeSpeedFactor = 3f; // radial speed of the build-up particles, in vertex radii per second

	void BurstChargeParticles()
	{
		EnsureChargeParticles();
		if (burstPS == null)
		{
			return;
		}
		burstPS.Emit(burstCount);
	}
}
