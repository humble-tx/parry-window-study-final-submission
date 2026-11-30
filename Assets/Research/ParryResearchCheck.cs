// Research-mode addition (developer check only, v8.6). Started with -researchRingCompare: shows a normal (yellow), a blue and a red
// ring side by side at the same radius range and saves one screenshot, to see whether the original scene's post-processing
// (bloom, chromatic aberration = "RGB split") treats the special rings like the normal one.

using System;
using System.Collections;
using System.IO;
using UnityEngine;

public partial class ParryResearchController
{
	bool ringCompare;

	void BeginRingCompare()
	{
		ringCompare = true;
		phase = Phase.Menu;
		SetInfo("");
		if (vm == null || vm.arrow == null)
		{
			return;
		}
		Color[] colors =
		{
			new Color(vm.originalColor.r, vm.originalColor.g, vm.originalColor.b, 1f),
			blueRingColor,
			redRingColor,
		};
		float[] radii = { 3.0f, 3.9f, 4.8f };
		for (int i = 0; i < 3; i++)
		{
			var ring = Instantiate(vm.arrow, vm.transform.position, Quaternion.identity);
			var disc = ring.GetComponent<Shapes.Disc>();
			if (disc != null)
			{
				disc.Color = colors[i];
			}
			ring.transform.localScale = vm.arrow.transform.localScale * (radii[i] / ringR0);
		}
		StartCoroutine(RingCompareShot());
	}

	IEnumerator RingCompareShot()
	{
		yield return new WaitForSeconds(1.0f);
		string dir = Path.Combine(logRoot, "_ring_compare");
		Directory.CreateDirectory(dir);
		ScreenCapture.CaptureScreenshot(Path.Combine(dir, "rings_" + DateTime.Now.ToString("HHmmss") + ".png"));
		yield return new WaitForSeconds(1.5f);
		Application.Quit();
	}
}
