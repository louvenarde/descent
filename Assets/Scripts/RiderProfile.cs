using UnityEngine;

[CreateAssetMenu]
public class RiderProfile : ScriptableObject
{
	[System.Serializable]
	public class Punishment
	{
		public float backCrossPunishmentEffect = 300f;
		public float backFacingVelocityPunishmentEffect = 300f;
		public float impactPunishmentEffect = 1000f;
		public bool backwardAndStoppedPunish = true;
		public float strongVelocityDecreasePunishmentEffect = 100f;
	}

	[System.Serializable]
	public class AirtimeSpeedBuffering
	{
		[Range(0f, 40f)]
		public float speedGainKmhPerSecond = 10;

		[Range(1f, 40f)]
		public float speedGainSpinMultiplier = 10f;

		[Range(1f, 40f)]
		public float speedGainTiltMultiplier = 10f;

		[Range(1f, 40f)]
		public float speedGainBankMultiplier = 10f;

		public float speedBoostLifespanSeconds = 1f;
	}

    [Range(10, 300)]
    public int maxStableSpeedKph;

    [Range(1f, 120f)]
    public float legResponsiveness = 20f;

    [Range(80, 1000f)]
	public float torqueEffect = 100f;

	[Range(1f, 30f)]
	public float crossTorqueMultiplier = 5f;

    public AnimationCurve torqueControlFromVelocityAmount = AnimationCurve.Linear(0f, 1f, 1f, 1f);

    [Range(0.1f, 1f)]
    public float tiltEffectMultiplier = 0.5f;

    [Range(0f, 60f)]
    public float weightSpeedBoostKmh = 30f;


	public Punishment punishment = new Punishment();

	public AirtimeSpeedBuffering airtimeSpeedBuffering = new AirtimeSpeedBuffering();
}