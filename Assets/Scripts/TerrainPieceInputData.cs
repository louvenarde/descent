using System;
using UnityEngine;


[Serializable]
public class TerrainPieceInputData
{
    [Range(2, 200)]
    public int nbQuadWidth = 5;

    [Range(2, 200)]
    public int nbQuadLength = 3;

    [Range(3, 50)]
    public float exitWidthMeters = 10;

    [Range(0, 100)]
    public int connectorInfluencePercent = 100;

    [Range(0, 4)]
    public float valleyDepth = 1;

	[Range(0f, 1f)]
	public float treeDensity = 0.04f;

    public bool detached = false;

    public AnimationCurve valleyCurveNormalized = AnimationCurve.EaseInOut(0f, 0f, 0f, 0f);

    public BorderInputData leftBorder;
    public BorderInputData rightBorder;
}
