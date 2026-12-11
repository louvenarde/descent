using System;
using UnityEngine;

[Serializable]
public class BorderInputData
{
	[Range(2, 40)]
	public int nbQuadWidth = 5;

	[Range(0, 100)]
	public float width = 25;

	[Range(0, 20)]
	public float height = 1;

	[Range(0f, 1f)]
	public float treeDensity = 1f;

	public bool placeBarriers = true;

	public AnimationCurve curveNormalized = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

	public BorderInputData() { }

	public BorderInputData(BorderInputData other)
	{
		nbQuadWidth = other.nbQuadWidth;
		width = other.width;
		height = other.height;
		curveNormalized = new AnimationCurve(other.curveNormalized.keys);
		treeDensity = other.treeDensity;
	}
}
