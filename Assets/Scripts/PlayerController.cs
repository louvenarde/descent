using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public class PlayerController : MonoBehaviour
{

	public const byte LEFT = 0;
	public const byte RIGHT = 1;
	public const byte FEET = 2;

	private const float FALL_AMOUNT = 100f;

	public class HumanoidPlacement
	{
		public HumanoidProfile Parameters { get { return controller.parameters; } }

		public Transform Board { get { return controller.boardTransform; } }

		public Transform[] FeetSlots { get { return controller.feetSlots; } }

		public Vector2 LeftFootInput { get { return controller.LeftFootInput; } }

		public Vector2 RightFootInput { get { return controller.RightFootInput; } }

		public bool IsGoofy { get { return controller.IsGoofy; } }

		private readonly PlayerController controller;

		public HumanoidPlacement (PlayerController controller)
		{
			this.controller = controller;
		}
	}


	public class LegsPosture
	{
		public readonly Vector3[] feetDirections = new Vector3[FEET];
		public readonly Vector3[] feetPosition = new Vector3[FEET];

		public Vector3 hipDirectionVector;

		public readonly float[] feetFlex01 = new float[FEET];
		public readonly float[] legsLength = new float[FEET];
		public Vector3 bodyCenterPosition = new Vector3 ();

		public Vector3[] feetPostureUpVector = new Vector3[FEET];
		public Vector3[] hipsPosition = new Vector3[FEET];

		// Place knees
		public Vector3[] kneesPosition = new Vector3[FEET];


		public void Refresh (HumanoidPlacement data, bool drawGizmos = false)
		{
			RefreshFeetPlacement (data, drawGizmos);
			RefreshHipDirection (data, drawGizmos);
			RefreshLegsLength (data, drawGizmos);
			RefreshBodyCenterPositionYZ (data, drawGizmos);
			RefreshHipsPosition (data, drawGizmos);
			RefreshBodyCenterPositionX (data, drawGizmos);
			RefreshKneesPlacement (data, drawGizmos);

#if UNITY_EDITOR
			if (drawGizmos) {
				Gizmos.color = Color.magenta;
				Gizmos.DrawLine (
					data.Board.TransformPoint (Vector3.up * legsLength [LEFT] + hipDirectionVector * data.Parameters.hipWidth * 0.5f),
					data.Board.TransformPoint (Vector3.up * legsLength [RIGHT] - hipDirectionVector * data.Parameters.hipWidth * 0.5f)
				);
			}
#endif
		}

		private void RefreshFeetPlacement (HumanoidPlacement data, bool drawGizmos = false)
		{
			for (int foot = 0; foot < FEET; foot++) {
				Vector2 input = foot == LEFT ? data.LeftFootInput : data.RightFootInput;
				Color color = foot == LEFT ? Color.red : Color.blue;

				Vector3 rotatedInput = new Vector3 (input.x, 0f, input.y);

				Vector3 inputLocalDirection = rotatedInput;

				feetDirections [foot] = inputLocalDirection;

				Transform slot = data.FeetSlots [foot];

				if (slot) {
#if UNITY_EDITOR
					if (drawGizmos) {
						Gizmos.color = Color.Lerp (Color.yellow, color, 0.75f);
						Gizmos.DrawSphere (slot.position, 0.02f);
						Gizmos.DrawSphere (slot.position + rotatedInput * 0.2f, 0.03f);
					}
#endif
					feetPosition [foot] = data.Board.InverseTransformPoint (slot.position);
				}

				float tiltForwardAmount = inputLocalDirection.z;
				if (foot == RIGHT) {
					tiltForwardAmount *= -1;
				}

				float flex01 = data.Parameters.baseFlex01;
				if (tiltForwardAmount > 0f) {
					flex01 = Mathf.Lerp (flex01, data.Parameters.maxFlex01, tiltForwardAmount);
				} else if (tiltForwardAmount < 0) {
					flex01 = Mathf.Lerp (flex01, data.Parameters.minFlex01, -tiltForwardAmount);
				}

				feetFlex01 [foot] = flex01;
			}
		}

		private void RefreshHipDirection (HumanoidPlacement data, bool drawGizmos = false)
		{
			// Compute hip direction vector to align the legs
			hipDirectionVector =
                (
			    (feetPosition [LEFT] + feetDirections [LEFT]) -
			    (feetPosition [RIGHT] + feetDirections [RIGHT])
			).normalized;
		}

		private void RefreshLegsLength (HumanoidPlacement data, bool drawGizmos = false)
		{
			for (int foot = 0; foot < FEET; foot++) {
				legsLength [foot] = (data.Parameters.thighLength + data.Parameters.ankleLength) * feetFlex01 [foot];

#if UNITY_EDITOR
				if (drawGizmos) {
					UnityEditor.Handles.DrawWireDisc (data.Board.TransformPoint (feetPosition [foot]), data.Board.up, legsLength [foot]);
				}
#endif
			}

		}

		private void RefreshBodyCenterPositionYZ (HumanoidPlacement data, bool drawGizmos = false)
		{
			// Compute body center position as the intersection of leg lengths
			{
				Vector3 a1, a2;
				MathsToolkit.GetCirclesIntersection (
					feetPosition [LEFT], legsLength [LEFT],
					feetPosition [RIGHT], legsLength [RIGHT],
					out a1,
					out a2);

				bodyCenterPosition.z = a2.z;

				float up = (legsLength [LEFT] + legsLength [RIGHT]) -
				           (feetPosition [LEFT] - feetPosition [RIGHT]).magnitude;
				bodyCenterPosition.y = up + data.Parameters.hipsToBodyCenterDistance;

				// the X position is not defined at this point because the hips are not placed yet
#if UNITY_EDITOR
				if (drawGizmos) {
					//Gizmos.color = Color.yellow;
					//Gizmos.DrawWireSphere(data.Board.TransformPoint(a2), 0.1f);

					//Gizmos.color = Color.gray;
					//Gizmos.DrawWireSphere(data.Board.TransformPoint(a1), 0.1f);
				}
#endif
			}
		}

		private void RefreshHipsPosition (HumanoidPlacement data, bool drawGizmos = false)
		{
			for (int foot = 0; foot < FEET; foot++) {
				Quaternion leanRot = Quaternion.Euler (0f, 0f, -data.Parameters.maxDegreesRotation * feetDirections [foot].x);
				float upLength = bodyCenterPosition.y - data.Parameters.hipsToBodyCenterDistance;

				Vector3 boardUp = Vector3.up * upLength;
				boardUp.z = bodyCenterPosition.z + data.Parameters.hipWidth * 0.5f * (foot == RIGHT ? 1 : -1);

				boardUp = leanRot * boardUp;

				hipsPosition [foot] = new Vector3 (boardUp.x, boardUp.y, boardUp.z);

				feetPostureUpVector [foot] = boardUp - feetPosition [foot];

				Color color = foot == LEFT ? Color.red : Color.blue;

#if UNITY_EDITOR
				if (drawGizmos) {
					Gizmos.color = Color.Lerp (Color.magenta, color, 0.65f);
					Gizmos.color = new Color (color.r, color.g, color.b, 0.4f);
					Gizmos.DrawLine (
						data.Board.TransformPoint (feetPosition [foot]),
						data.Board.TransformPoint (feetPosition [foot] + feetPostureUpVector [foot])
					);
				}
#endif
			}
		}

		private void RefreshBodyCenterPositionX (HumanoidPlacement data, bool drawGizmos = false)
		{
			float centerOfMass = 0;
			for (int foot = 0; foot < FEET; foot++)
				centerOfMass += hipsPosition [foot].x;

			bodyCenterPosition.x = centerOfMass / FEET + data.Parameters.centerOfMassOffset;
		}

		private void RefreshKneesPlacement (HumanoidPlacement data, bool drawGizmos = false)
		{
			for (int foot = 0; foot < FEET; foot++) {
				Color color = foot == LEFT ? Color.red : Color.blue;

				float thighRadius = data.Parameters.thighLength;
				Vector3 hipSphereCenter = hipsPosition [foot];

				float ankleRadius = data.Parameters.ankleLength;
				Vector3 ankleSphereCenter = feetPosition [foot];

				float targetDistance = legsLength [foot];

#if UNITY_EDITOR
				if (drawGizmos) {
					Gizmos.color = new Color (color.r, color.g, color.b, 0.2f);
					Gizmos.DrawWireSphere (data.Board.TransformPoint (hipSphereCenter), thighRadius);
					Gizmos.DrawWireSphere (data.Board.TransformPoint (ankleSphereCenter), ankleRadius);
				}
#endif

				float intersectionRadius;
				{
					// h = 1/2 + (r_1 * r_1 - r_2 * r_2)/(2 * d*d)
					float h = 1 / 2f + (ankleRadius * ankleRadius - thighRadius * thighRadius) / (2 * targetDistance * targetDistance);

					// r_i = sqrt(r_1*r_1 - h*h*d*d)
					intersectionRadius = Mathf.Sqrt (ankleRadius * ankleRadius - h * h * targetDistance * targetDistance);
				}

				// ?? true in the context of the board but like... uuuh...
				Vector3 legRight = Vector3.left; // Left is regular, Right is goofy
				Vector3 kneePosition =
					feetPosition [foot]
					+ feetPostureUpVector [foot].normalized * data.Parameters.ankleLength * feetFlex01 [foot]
					+ legRight * intersectionRadius;

				kneesPosition [foot] = kneePosition;

#if UNITY_EDITOR
				if (drawGizmos) {
					Gizmos.color = color;
					Gizmos.DrawLine (
						data.Board.TransformPoint (ankleSphereCenter),
						data.Board.TransformPoint (kneePosition)
					);

					Gizmos.DrawLine (
						data.Board.TransformPoint (hipSphereCenter),
						data.Board.TransformPoint (kneePosition)
					);

					UnityEditor.Handles.color = Color.cyan;
					UnityEditor.Handles.DrawWireDisc (
						data.Board.TransformPoint (feetPosition [foot] + feetPostureUpVector [foot].normalized * data.Parameters.ankleLength * feetFlex01 [foot]),
						data.Board.TransformDirection (feetPostureUpVector [foot]),
						intersectionRadius
					);
				}
#endif
			}

		}
	}


	[SerializeField]
	private Transform boardTransform;

	[SerializeField]
	private BoardController board;

	[SerializeField]
	private Transform[] feetSlots = new Transform[2];

	[SerializeField]
	private PlayerAnimation playerAnimation;

	[Header ("Humanoid")]
	[SerializeField]
	private HumanoidProfile parameters;

	[SerializeField]
	private bool goofy = false;

	[Header ("Rider profile")]
	[SerializeField]
	private RiderProfile profile;

	#if UNITY_EDITOR
	[Header ("Input mock")]
	[SerializeField]
	private bool mock = false;

	[SerializeField]
	private Vector2 leftStick;

	[SerializeField]
	private Vector2 rightStick;
	#endif

	[SerializeField]
	private float cinematicAirTimeMinDuration = 1f;

	protected Vector2 LeftFootInput {
		get {
			Vector2 output = Vector2.zero;
#if UNITY_EDITOR
			if (!UnityEditor.EditorApplication.isPlaying || UnityEditor.EditorApplication.isPaused || mock) {
				output = Vector3.ClampMagnitude (leftStick, 1f);
				return output;
			}
#endif
			if (input != null) {
				output = input.GetLeftDirection ();
				output = RotateFoot (output);
			}

			return output;
		}
	}

	protected Vector2 RightFootInput {
		get {
			Vector2 output = Vector2.zero;
#if UNITY_EDITOR
			if (!UnityEditor.EditorApplication.isPlaying || UnityEditor.EditorApplication.isPaused || mock) {
				output = Vector3.ClampMagnitude (rightStick, 1f);
				return output;
			}
#endif
			if (input != null) {
				output = input.GetRightDirection ();
				output = RotateFoot (output);
			}


			return output;
		}
	}

	public HumanoidPlacement Placement { get { return placement; } }

	public bool IsGoofy { get { return goofy; } }

	public bool HasFallen { get { return hasFallen; } }

	public bool InCinematicAirTime { get { return AirTime >= cinematicAirTimeMinDuration; } }

	public float CinematicAirTime { get { return Mathf.Max(0f, this.airTimeSeconds - cinematicAirTimeMinDuration); } }

	public float AirTime { get { return this.airTimeSeconds; } }

	public bool IsDescending { get { return isDescending; } }

	public LegsPosture Posture { get { return posture; } }

	public HumanoidProfile HumanoidProfile { get { return parameters; } }

	public RiderProfile RiderProfile { get { return profile; } }

	public Transform Board { get { return board.transform; } }

	public PlayerAnimation Animation { get { return playerAnimation; } }

	public float StoredBonusSpeedKph {get {return accumulatedBonusSpeedKph;}}

	public readonly SmoothFloat smoothSpeedKPH = new SmoothFloat ();

	public readonly SmoothFloat smoothStableSpeedAmount = new SmoothFloat ();

	public readonly SmoothVector smoothSpeedDirection = new SmoothVector ();

	public readonly SmoothVector smoothVelocity = new SmoothVector ();


	private readonly Vector2[] delayedFootInput = new Vector2[PlayerController.FEET];

	private readonly LegsPosture posture = new LegsPosture ();

	private HumanoidPlacement placement;

	private PlayerInput input;

	// TODO Move to Game for persistence
	private static bool waitingForMetaKeyRelease;

	private float accumulatedBonusSpeedKph;

	private float accumulatedBonusSpeedSpendRate;

	private float airTimeSeconds;

	private Quaternion? airTimeLastRotation = null;

	private bool isDescending;

	private bool hasFallen;

	private float fallenAtTime;

	private bool wasGrounded;

	private void Awake ()
	{
		placement = new HumanoidPlacement (this);
	
		if (board) {
			board.OnHitFloor += Board_OnHitFloor;
		}
	}

	public void SetPlayerIndex (byte index)
	{
		var pads = Input.GetJoystickNames ();
		input = PlayerInput.MakeForPlatform (index);
	}

	void Board_OnHitFloor (Vector3 localPoint, Vector3 upVectorAtTime)
	{
		if (upVectorAtTime.y > 0.7f && localPoint.y < board.LocalCollisionCenter.y) {
			// Ok
		} else {
			Debug.Log(string.Format("Hit floor with up vector {0:F2} and local hitpoint {1:F2}", upVectorAtTime.y, localPoint.y));
			FallIfFallAmountTooHigh (1f);
		}
	}

	private void FixedUpdate()
	{
		if (Game.i.IsLoading) {
			return;
		}

		if (board.IsGrounded) {
			if (!wasGrounded) {
				accumulatedBonusSpeedSpendRate = accumulatedBonusSpeedKph / RiderProfile.airtimeSpeedBuffering.speedBoostLifespanSeconds;
			}

			SpendBufferedSpeed ();
		} else {
			AccumulateAirTimeSpeed ();
		}

		wasGrounded = board.IsGrounded;
	}

	private void Update ()
	{
		input.Refresh ();

		if (Game.i.IsLoading) {
			return;
		}

		delayedFootInput [PlayerController.LEFT] = 
            Vector2.Lerp (
			delayedFootInput [PlayerController.LEFT], LeftFootInput, Mathf.Clamp01 (Time.deltaTime * RiderProfile.legResponsiveness)
		);

		delayedFootInput [PlayerController.RIGHT] =
            Vector2.Lerp (
			delayedFootInput [PlayerController.RIGHT], RightFootInput, Mathf.Clamp01 (Time.deltaTime * RiderProfile.legResponsiveness)
		);

		RefreshAirTime ();

		smoothSpeedKPH.Add (GetSpeedKPH ());
		smoothStableSpeedAmount.Add (GetStableSpeedAmount ());
		smoothSpeedDirection.Add (GetSpeedDirection ());

		Vector3 smooth = smoothVelocity.Get ();

		smoothVelocity.Add (board.Velocity);

		posture.Refresh (placement);

		SendBodyEffectToBoard ();
		SendPostureToAnimCharacter ();


		if (board.IsGrounded) {
			FallIfFallAmountTooHigh ();

			{
				if (smooth != Vector3.zero && smooth.sqrMagnitude > board.Velocity.sqrMagnitude && board.IsGrounded) {
					float stretch = smooth.magnitude - board.Velocity.magnitude;
					float percentageOfMaxSpeedLost = Mathf.Clamp01 ((stretch * 3.6f) / RiderProfile.maxStableSpeedKph);
					FallIfFallAmountTooHigh (percentageOfMaxSpeedLost);
				}
			}
		}

		HandleMetaInput ();

		if (HasFallen) {
			if (Time.unscaledTime - fallenAtTime > 2f) {
				Game.i.RestartLevel(gentleFade: true);
				this.enabled = false; // Cut update
			}
		}
	}

	public void AddInitialImpulse()
	{
		board.AddInitialImpulse ();
	}

	public Vector2 GetFrontFootDelayedInput ()
	{
		return delayedFootInput [IsGoofy ? PlayerController.LEFT : PlayerController.RIGHT];
	}

	public Vector2 GetBackFootDelayedInput ()
	{
		return delayedFootInput [IsGoofy ? PlayerController.RIGHT : PlayerController.LEFT];
	}

	public Vector2 GetFrontFootInput ()
	{
		return IsGoofy ? LeftFootInput : RightFootInput;
	}

	public Vector2 GetBackFootInput ()
	{
		return IsGoofy ? RightFootInput : LeftFootInput;
	}


	public float GetSpeedKPH ()
	{
		if (board) {
			// TODO Planar speed based on transform.up to eliminate up axis speed
			return (board.Velocity.magnitude / Time.fixedDeltaTime) * 3.6f;
		}

		return 0f;
	}

	public float GetStableSpeedAmount ()
	{
		return GetSpeedKPH () / RiderProfile.maxStableSpeedKph;
	}

	public Vector3 GetSpeedDirection ()
	{
		if (board) {
			return board.Velocity;
		}

		return Vector3.zero;
	}

	public string GetBoardDump ()
	{
		if (board == null) {
			return string.Empty;
		}

		return board.Dump ();
	}

	public string GetInputDump ()
	{
		if (input == null) {
			return string.Empty;
		}

		return input.Dump ();
	}

	private void Fall ()
	{
		fallenAtTime = Time.unscaledTime;
		hasFallen = true;
		playerAnimation.transform.parent = null; // Otherwise it would be the Board's body

		if (board) {
			Vector3 fallVelocity = board.Velocity;

			if (playerAnimation) {
				playerAnimation.SetPosture (posture, placement, board.transform, fallVelocity);
				playerAnimation.SetFallen (HasFallen, fallVelocity);
			}
		}
	}

	private void RefreshAirTime ()
	{
		if (board.IsGrounded) {
			airTimeSeconds = 0f;
			isDescending = false;
		} else {
			airTimeSeconds += Time.deltaTime;
			isDescending = smoothVelocity.Get ().y < 0f;
		}
	}

	private void AccumulateAirTimeSpeed()
	{
		if (InCinematicAirTime) {

			float multiplier = 1f;

			if (airTimeLastRotation.HasValue) {
//				Vector3 stretch = airTimeLastRotation.Value.eulerAngles - board.transform.eulerAngles;

				float angle = Quaternion.Angle (airTimeLastRotation.Value, board.transform.rotation) / Time.deltaTime;
				Vector3 velocityDirection = GetSpeedDirection().normalized;
				Vector3 rightHand = Quaternion.FromToRotation (Vector3.forward, Vector3.right) * velocityDirection;


				float pitchMultiplier =  Mathf.Clamp01 (Mathf.Abs(MathsToolkit.SignedAngle (airTimeLastRotation.Value.eulerAngles, board.transform.eulerAngles, rightHand) / 180f));
				float yawMultiplier = Mathf.Clamp01 (Mathf.Abs(MathsToolkit.SignedAngle (airTimeLastRotation.Value.eulerAngles, board.transform.eulerAngles, Vector3.up) / 180f));
				float rollMultiplier = Mathf.Clamp01 (Mathf.Abs(MathsToolkit.SignedAngle (airTimeLastRotation.Value.eulerAngles, board.transform.eulerAngles, velocityDirection) / 180f));

				yawMultiplier *= RiderProfile.airtimeSpeedBuffering.speedGainSpinMultiplier;
				pitchMultiplier *= RiderProfile.airtimeSpeedBuffering.speedGainTiltMultiplier;
				rollMultiplier *= RiderProfile.airtimeSpeedBuffering.speedGainBankMultiplier;

				multiplier = 1f + yawMultiplier + pitchMultiplier + rollMultiplier;
			}

			accumulatedBonusSpeedKph += Time.deltaTime * RiderProfile.airtimeSpeedBuffering.speedGainKmhPerSecond * multiplier;
			accumulatedBonusSpeedKph = Mathf.Min (accumulatedBonusSpeedKph, 999);
			airTimeLastRotation = board.transform.rotation;

		} else {

			airTimeLastRotation = null;
		}
	}

	private void SpendBufferedSpeed()
	{
		if (accumulatedBonusSpeedSpendRate > 0f) {
			if (accumulatedBonusSpeedKph > 0) {
				accumulatedBonusSpeedKph -= accumulatedBonusSpeedSpendRate * Time.deltaTime;
			} else {
				accumulatedBonusSpeedKph = 0f;
			}
		}
	}

	private void SendPostureToAnimCharacter ()
	{
		if (playerAnimation) {
			playerAnimation.SetPosture (posture, placement, board.transform, smoothVelocity);
		}
	}

	private void SendBodyEffectToBoard ()
	{
		Vector2 front = GetFrontFootDelayedInput ();
		Vector2 back = GetBackFootDelayedInput ();

		BoardController.BodyEffect bodyEffect = new BoardController.BodyEffect ();

		float torqueEffect = 0f;
		{
			float frontTorqueEffect = front.x * 0.5f; // Front alone is half torque
			float backTorqueMultiplier = (Mathf.Sign (back.x) == Mathf.Sign (front.x)) ? 0.5f : 1.5f;

			float backTorqueEffect = Mathf.Abs (back.x * backTorqueMultiplier) * front.x;

			torqueEffect = frontTorqueEffect + backTorqueEffect;
		}

		float controlFromVelocityMultiplier = board.IsGrounded ? 1f : RiderProfile.torqueControlFromVelocityAmount.Evaluate (GetStableSpeedAmount ());

		bodyEffect.torque = 
            RiderProfile.torqueEffect *
			torqueEffect *
			controlFromVelocityMultiplier;
		
		bodyEffect.tiltSide = RiderProfile.tiltEffectMultiplier * Mathf.Lerp (back.x, front.x, Mathf.Abs (front.x));
		bodyEffect.additionalThrustMs = ((GetSpeedMultiplierFromWeightDistribution () - 1f) * RiderProfile.weightSpeedBoostKmh) / 3.6f;

		bodyEffect.crossingDirections01 = 0f;
		if (Mathf.Sign (front.x) != Mathf.Sign (back.x)) {
			bodyEffect.crossingDirections01 = Mathf.Abs (back.x) * Mathf.Abs (front.x);

			if (board.IsGrounded) {
				// No torque multiplier in the air because we use cross direction for something else
				bodyEffect.torque *= Mathf.Lerp (1f, RiderProfile.crossTorqueMultiplier, bodyEffect.crossingDirections01);
			}
		}

		// Used for air control only
		if (board.IsGrounded)
		{
			bodyEffect.airPitch = 0f;
		}
		else
		{
			bodyEffect.airPitch = 
				RiderProfile.torqueEffect *
				((front.y + back.y)/2f) *
				controlFromVelocityMultiplier;
		}

		if (board.IsGrounded) {
			bodyEffect.additionalBufferedSpeedImpulse = accumulatedBonusSpeedKph / 3.6f;
		}

		bodyEffect.isFallen = HasFallen;

		board.SetBodyEffect (bodyEffect);
	}


	public float GetFallAmount (float impactEffectMultiplier = 0f)
	{
		Vector2 front = GetFrontFootDelayedInput ();
		Vector2 back = GetBackFootDelayedInput ();

		float fromImpact = RiderProfile.punishment.impactPunishmentEffect * impactEffectMultiplier;

		if (RiderProfile.punishment.backwardAndStoppedPunish) {
			if (smoothVelocity.Get ().sqrMagnitude < 0.01f) {

				if (board.NoseDiveAmountM101 < 0) {
					return FALL_AMOUNT;
				}
			}
		}

		float fromBackVelocity = 0f;
		if (this.board.IsGrounded) {
			float dot = Vector3.Dot (board.transform.forward, smoothSpeedDirection.Get ());
			float backSpeedAmount = Mathf.Clamp01 (-dot);
			fromBackVelocity = RiderProfile.punishment.backFacingVelocityPunishmentEffect * backSpeedAmount;
		}

		float fromBackTwist = 0f;
		if (this.board.IsGrounded) {

			fromBackTwist = Mathf.Clamp01 (Mathf.Abs (back.x) - Mathf.Abs (front.x)) * RiderProfile.punishment.backCrossPunishmentEffect;
		}

		float fallMultiplier = fromImpact > 0f ? 1f : GetStableSpeedAmount ();

		return fallMultiplier * (
		    fromImpact +
		    fromBackTwist +
		    fromBackVelocity
		);
	}

	private void FallIfFallAmountTooHigh (float impactEffectMultiplier = 0f)
	{
		if (!hasFallen) {
			float fallAmount = GetFallAmount (impactEffectMultiplier);

			#if DEBUG
			if (impactEffectMultiplier > 0.1f) {
				Debug.Log(string.Format("Fall effect: {0} (impact multiplier: x{1})", fallAmount, impactEffectMultiplier));
			}
			#endif

			if (fallAmount >= FALL_AMOUNT) {
				if (!hasFallen) {
					Debug.Log (string.Format ("Fall amount: {0} > {1}", fallAmount, FALL_AMOUNT));
				}

				Fall ();
			}
		}
	}

	private Vector2 RotateFoot (Vector2 input)
	{
		Vector2 output = input;
		if (IsGoofy) {
			output.y = -input.x;
			output.x = -input.y;
		} else {
			output.x = input.y;
			output.y = input.x;
		}

		return output;
	}

	public float GetSpeedMultiplierFromWeightDistribution ()
	{
		float baseMultiplier = 1f;

		Vector2 frontFoot = GetFrontFootDelayedInput ();
		Vector2 backFoot = GetBackFootDelayedInput ();

		float frontPush = frontFoot.y * (Mathf.Abs (frontFoot.y) > Mathf.Abs (frontFoot.x) ? 1f : 0f);
		float backPush = -backFoot.y;

		baseMultiplier += (frontPush + backPush) * 0.5f;

		//bool frontFootNegative = frontFoot.x < 0f;
		//bool backFootNegative = backFoot.x < 0f;
		//float frontMultiplier = 1f;
		//float backMultiplier = 1f;

		//if (frontFootNegative)
		//{
		//     frontMultiplier = Mathf.Lerp(0.8f, 1f, Mathf.Clamp01(1f + frontFoot.x));
		//}
		//else
		//{
		//     frontMultiplier = Mathf.Lerp(1f, 1.2f, frontFoot.x);
		//}



		//float backPositiveMultiplier = Mathf.Lerp(0.3f, 0.7f, 1f - frontFoot.x);
		//float backNegativeMultiplier = Mathf.Lerp(1f, 0.3f, frontFoot.x);

		//float multiplier = frontMultiplier * backMultiplier;

		return baseMultiplier;
	}


	private void HandleMetaInput ()
	{
		if (waitingForMetaKeyRelease) {
			waitingForMetaKeyRelease =
				input.IsPressingStart() ||
				input.IsPressingSelect ();
		}

		if (!waitingForMetaKeyRelease) {
			if (input.IsPressingStart ()) {
				Game.i.RestartLevel ();
                waitingForMetaKeyRelease = true;
            }

			if (input.IsPressingSelect ()) {
				DebugPlayerInfoUI debugUI = FindObjectOfType<DebugPlayerInfoUI> ();
				if (debugUI) {
					debugUI.ShouldShow = !debugUI.ShouldShow;
				}

				waitingForMetaKeyRelease = true;

            }
		}
	}




	#if UNITY_EDITOR
	[ContextMenu ("ForceRagdoll")]
	private void ForceRagdoll ()
	{
		Fall ();
	}

	void OnDrawGizmos ()
	{
		if (!boardTransform) {
			return;
		}

		// Compute feet direction and positions
		UnityEditor.Handles.color = Color.magenta;
		UnityEditor.Handles.ArrowCap (0, boardTransform.position + boardTransform.forward * 1f, boardTransform.rotation, 1f);

		HumanoidPlacement p = new HumanoidPlacement (this);
		posture.Refresh (p, drawGizmos: true);
	}
	#endif

}
