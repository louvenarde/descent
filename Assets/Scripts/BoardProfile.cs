using UnityEngine;

[CreateAssetMenu]
public class BoardProfile : ScriptableObject
{
    public float sympatheticCorrectionForce = 4f;

    public float maxEdgeFriction = 30f;

	[Range(10, 300)]
	public int maxSpeedKmh = 300;

    [Range(1f, 10f)]
    public float minimumControlVelocityKmh = 4f;

    [Range(0f, 45f)]
    public float maxVisualTiltDegrees = 15f;

    [Range(0f, 1f)]
	public float grip = 0.05f;

	[Range(0f, 3f)]
	public float gripRecoveryTimeSeconds = 1.5f;

	[Range(0.5f, 5f)]
	public float turnDrag = 1f;

	[Range(0.5f, 50f)]
	public float crossedTurnDrag = 10f;

	[Range(0f, 5f)]
	public float crossedBrakeDrag = 0.5f;

	[Range(1f, 100f)]
	public float sympatheticMultiplierWhenBoosting = 20f;
}
