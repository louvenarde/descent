using System.Collections;
using UnityEngine;
using UnityEngine.Analytics;

public class BoardController : MonoBehaviour
{

	public delegate void OnHitFloorDelegate(Vector3 localPoint, Vector3 upVectorAtTime);
	public event OnHitFloorDelegate OnHitFloor;

    public struct BodyEffect
    {
        public float torque;
        public float additionalThrustMs;
        public float frictionIncrease;
        public float tiltSide;
        public bool isFallen;
		public float crossingDirections01;
		public float airPitch;
		public float additionalBufferedSpeedImpulse;
	}

	[System.Serializable]
	public struct LocalFeatureSwitches
	{
		public bool ignoreBodyEffect;
		public bool disableThrustBending;
		public bool ignoreMaxSpeedCap;
		public bool disableSympatheticVelocity;
		public bool levelPlayerWhenDescending;
		public bool allowMaxSpeedOverrideByBuffer;
	}

	[SerializeField]
	private LocalFeatureSwitches switches;

    [SerializeField]
    private BoardProfile profile;

    [SerializeField]
    private Collider[] boardColliders = new Collider[0];

    [SerializeField]
    private Rigidbody boardBody;

    [SerializeField]
    private Transform boardElementsParent;

    [SerializeField]
    private Transform boardVisual;

    [SerializeField]
    private Transform[] localAttachPoints = new Transform[0];

    [SerializeField]
    private float castLength = 0.15f;

    [SerializeField]
    private LayerMask groundMask = new LayerMask() { value = 0xFFFF };

	[SerializeField]
	private SphereCollider mainWorldCollider;

	public Vector3 LocalCollisionCenter { get { return mainWorldCollider.center; } }

    public bool IsGrounded { get { return groundHits > 0; } }

	public float NoseDiveAmountM101 { get { return noseDiveTendency; } }

    public Vector3 Velocity { get { return velocity; } }

	public Vector3 LocalVelocity { get { return transform.InverseTransformVector (Velocity); } }

	public Vector3 AngularVelocityDegsPerSecond { get { return boardBody.angularVelocity * Mathf.Rad2Deg; } }

    public float ControlFromVelocity01 { get { return Mathf.Clamp01((3.6f * velocity.magnitude / Time.fixedDeltaTime) / profile.minimumControlVelocityKmh); } }

    private Vector3 velocity;

    private Vector3 lastPosition;

    private float velocityAngle;

    private SmoothFloat smoothVelocityAngle = new SmoothFloat();

    private float noseDiveTendency;

    private float tiltSideAmount = 0f;

    private byte groundHits = 0;

	private float gripMultiplier = 0f;

    private BodyEffect currentBodyEffect;

    private readonly Vector3[] hits = new Vector3[2];

    private PhysicMaterial canonicalPhysicalMaterial;

    private PhysicMaterial dynamicPhysicsMaterial;

    public void SetBodyEffect(BodyEffect bodyEffect)
    {
        currentBodyEffect = bodyEffect;
    }

    public string Dump()
    {
        return string.Join("\n",
            new string[] {
				string.Format("Velocity angle: {0}°", velocityAngle.ToString("n0")),
                string.Format("Smooth velocity angle: {0}°", smoothVelocityAngle.Get().ToString("n0")),
                string.Format("Friction: {0}", dynamicPhysicsMaterial.dynamicFriction.ToString("n2")),
                string.Format("Ground hits: {0}", groundHits),
                string.Format("Grounded: {0}", IsGrounded),
                string.Format("Raw velocity: {0}", velocity),
                string.Format("Edge friction: {0}%", (GetEdgeFrictionAmount01() * 100).ToString("n0")),
				string.Format("<color=red>Grip multiplier: {0}%</color>", (gripMultiplier * 100).ToString("n0")),
				string.Format("BE X Dir: {0}%", (currentBodyEffect.crossingDirections01 * 100).ToString("n0")),
                string.Format("BE Torque: {0}", (currentBodyEffect.torque).ToString("n1")),
                string.Format("BE Thrust Bonus: {0}km/h", (currentBodyEffect.additionalThrustMs * 3.6f).ToString("n2")),
                string.Format("BE Frix Incr: {0}%", (currentBodyEffect.frictionIncrease * 100).ToString("n0")),
				string.Format("BE Tilt Side: {0}", (currentBodyEffect.tiltSide).ToString("n1")),
				string.Format("Angular velocity: {0}°/s {1}°/s {2}°/s", (Mathf.Rad2Deg * boardBody.angularVelocity.x).ToString("n0"), (Mathf.Rad2Deg * boardBody.angularVelocity.y).ToString("n0"), (Mathf.Rad2Deg * boardBody.angularVelocity.z).ToString("n0")),
            }
        );
    }

	public void AddInitialImpulse()
	{
		boardBody.AddForce (transform.forward * 2f, ForceMode.VelocityChange);
	}

    void Awake()
    {
        if (boardColliders.Length > 0)
        {
            canonicalPhysicalMaterial = boardColliders[0].sharedMaterial;
            dynamicPhysicsMaterial = PhysicMaterial.Instantiate(canonicalPhysicalMaterial);

            for (int i = 0; i < boardColliders.Length; i++)
            {
                boardColliders[i].sharedMaterial = dynamicPhysicsMaterial;
            }
        }
    }

    private float GetEdgeFrictionAmount01()
    {
        return Mathf.Clamp01(Mathf.Abs(smoothVelocityAngle / 90f));
    }

    private void Update()
    {
        if (boardVisual)
        {
            float tilt = - Mathf.Lerp((velocityAngle / 180f), tiltSideAmount, 0.5f);
            boardVisual.localEulerAngles = Vector3.forward * profile.maxVisualTiltDegrees * tilt;
        }

    }

    private void FixedUpdate()
	{
        Vector3 newVelocity = transform.position - lastPosition;
		velocity = newVelocity;

		if (currentBodyEffect.isFallen) {
			// Do nothing
			dynamicPhysicsMaterial.dynamicFriction = 1;
		} else {
			if (PlaceOnGround ()) {
				// Grounded status has changed
				if (IsGrounded) {
					// We just landed

					float dot = Vector3.Dot (transform.forward, Velocity.normalized);
					gripMultiplier = Mathf.Clamp01 (dot); // If we landed facing velocity we keep the grip, otherwise we lose it

                    // Remove extra angular velocity from airtime figures
                    // boardBody.angularVelocity = new Vector3(0f, boardBody.angularVelocity.y, 0f);
					boardBody.angularVelocity = Vector3.zero;

					// Reset body rotation when landing
					Quaternion targetRotation = Quaternion.Euler(0f, transform.rotation.eulerAngles.y, 0F);
					transform.rotation = targetRotation;
					boardElementsParent.localRotation = Quaternion.identity;
				}
			}

			RefreshMaths ();

			RefreshTilt ();

			RefreshPhysicalMaterial ();

			RefreshRigidBodyDrag ();

			if (!switches.ignoreBodyEffect) {
				AddTorqueFromBodyEffect ();
			}

			if (IsGrounded) {

				if (!switches.ignoreBodyEffect) {
					ModifyGripFromBodyEffect ();
				}


				if (!switches.disableThrustBending) {
					BendThrustTowardsDirection ();
				}

				if (!switches.ignoreBodyEffect) {
					ModifySpeedFromBodyEffect ();
				}


				if (!switches.disableSympatheticVelocity) {
					AddSympatheticAngularVelocity ();
				}

				RecoverGrip ();
			} else {
				AlignBoardWithHorizon ();
			}

			if (!switches.ignoreMaxSpeedCap) {
				CapMaximumSpeed ();
			}
		}

        lastPosition = transform.position;
    }

	private void AlignBoardWithHorizon()
	{
		if (velocity.y < 0f && switches.levelPlayerWhenDescending) {
			Quaternion targetRotation = Quaternion.Euler(0f, transform.rotation.eulerAngles.y, 0F);
			transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, Time.deltaTime * 90f);
		}
	}

	private void CapMaximumSpeed()
	{
		float maxSpeedMs = (profile.maxSpeedKmh + (currentBodyEffect.additionalBufferedSpeedImpulse * (switches.allowMaxSpeedOverrideByBuffer ? 1f : 0f))) / 3.6f;
		float bodyVelocity = boardBody.velocity.magnitude;
		float overstep = bodyVelocity - maxSpeedMs;

		if (overstep > 0f) {
			boardBody.AddForce (-boardBody.velocity.normalized * overstep, ForceMode.VelocityChange);
//			Debug.Log (string.Format ("Cap by adding a {0} m/s negative velocity", overstep));
		} else {
//			Debug.Log (string.Format ("{0:n1} < {1:n1}\t({2:N1})", bodyVelocity, maxSpeedMs, (velocity / Time.fixedDeltaTime).magnitude));
		}
	}

	private void RecoverGrip()
	{
		if (gripMultiplier < 1f) {
			gripMultiplier += Time.deltaTime / profile.gripRecoveryTimeSeconds;
			gripMultiplier = Mathf.Clamp01 (gripMultiplier);
		}
	}

    private void RefreshTilt()
    {
        tiltSideAmount = Mathf.Clamp(currentBodyEffect.tiltSide, -1f, 1f);
    }


    private void ModifySpeedFromBodyEffect()
    {
		boardBody.AddForce (
			boardBody.transform.forward
			* currentBodyEffect.additionalThrustMs
			//* noseDiveTendency
			, ForceMode.Acceleration
		);

		if (currentBodyEffect.additionalBufferedSpeedImpulse > 0f) {
			boardBody.AddForce (
				boardBody.transform.forward
				* currentBodyEffect.additionalBufferedSpeedImpulse
				, ForceMode.Acceleration
			);
		}
    }

    private void AddTorqueFromBodyEffect()
    {
		float reducerFromVelocityAngle = Mathf.Clamp01(Mathf.Abs (velocityAngle) / 60f);

		// If noseDive is Zero, we're going up
		// If we're going up and we're crossing legs, it's time to stop applying torque
		float multiplierFromSteepCross = 
			1f - reducerFromVelocityAngle * currentBodyEffect.crossingDirections01;

		Vector3 axis = transform.up;

		if (IsGrounded) {
			// Horizontal rotaiton only

		} else {
			Vector3 bankAxis = -transform.forward;
			axis = Vector3.Lerp(bankAxis, axis, currentBodyEffect.crossingDirections01);
		}

		boardBody.AddTorque(
			axis
			* currentBodyEffect.torque
			* ControlFromVelocity01
			* multiplierFromSteepCross // This will have no effect except when we're climbing up AND crossing
			* Time.deltaTime,
			ForceMode.Acceleration
		);

		if (!IsGrounded) {
			// Additional pitch torque
			boardBody.AddTorque(
				transform.right
				* currentBodyEffect.airPitch
				* ControlFromVelocity01
				* Time.deltaTime,
				ForceMode.Acceleration
			);
		}
    }

	private void ModifyGripFromBodyEffect()
	{
		gripMultiplier *= 1f - currentBodyEffect.crossingDirections01;
	}

    private void BendThrustTowardsDirection()
    {
		Vector3 velocityWithoutGravity = new Vector3 (boardBody.velocity.x, 0f, boardBody.velocity.z);
		Vector3 flatForward = new Vector3 (boardBody.transform.forward.x, 0f, boardBody.transform.forward.z).normalized;

		Quaternion rotationTowardsDirection = Quaternion.FromToRotation (velocityWithoutGravity.normalized, flatForward);

		float grip = profile.grip * gripMultiplier;
		Quaternion lerpedRotation = Quaternion.Lerp (Quaternion.identity, rotationTowardsDirection, grip);

		boardBody.velocity = lerpedRotation * velocityWithoutGravity + Vector3.up * boardBody.velocity.y;
	} 

    private void AddSympatheticAngularVelocity()
	{
		float multiplier = 1f - currentBodyEffect.crossingDirections01;

		// Not a good idea to delete correction when the nose is up
		// because that cancels it on the edges of the track
//		multiplier *= Mathf.Clamp01 (noseDiveTendency);

		float controlInfluenceFromVelocity = ControlFromVelocity01 * 0.5f + 0.5F;

		// :thinking:
		// Probably a bad idea
		multiplier += profile.sympatheticMultiplierWhenBoosting * Mathf.Clamp01(currentBodyEffect.additionalBufferedSpeedImpulse / 10f);

		boardBody.AddTorque (
			boardBody.transform.up
			* velocityAngle // Better than smoothvelocity because AddTorque is already kind of a smooth thing
			* profile.sympatheticCorrectionForce
			* controlInfluenceFromVelocity
			* multiplier
			* Time.deltaTime,
			ForceMode.Acceleration
		);

#if DEBUG
		Debug.DrawRay(boardBody.transform.position, Quaternion.Euler(Vector3.up * smoothVelocityAngle) * boardBody.transform.forward * multiplier * 10f, Color.red);
		Debug.DrawRay(boardBody.transform.position, Quaternion.Euler(Vector3.up * velocityAngle) * boardBody.transform.forward * multiplier * 10f, Color.yellow);
#endif
    }

    private void RefreshMaths()
    {
        Vector3 fwd = transform.forward;
        if (IsGrounded)
        {
            float attachPointsLength = Vector3.Distance(hits[0], hits[1]);
            noseDiveTendency = (hits[1].y - hits[0].y) / attachPointsLength;
            velocityAngle = MathsToolkit.SignedAngle(fwd, velocity, transform.up);
            smoothVelocityAngle.Add(velocityAngle);
        }
    }

	private void RefreshRigidBodyDrag()
	{
		if (IsGrounded)
		{
			boardBody.angularDrag = Mathf.Lerp (profile.turnDrag, profile.crossedTurnDrag, currentBodyEffect.crossingDirections01);
			boardBody.drag =  Mathf.Lerp (0f, profile.crossedBrakeDrag, currentBodyEffect.crossingDirections01);
		}
		else
		{
			boardBody.angularDrag = profile.turnDrag;
			boardBody.drag = 0;
		}
	}

    private void RefreshPhysicalMaterial()
    {
        if (IsGrounded)
        {
            dynamicPhysicsMaterial.dynamicFriction = Mathf.Lerp(canonicalPhysicalMaterial.dynamicFriction, profile.maxEdgeFriction, GetEdgeFrictionAmount01() * ControlFromVelocity01);
        }
        else
        {
            dynamicPhysicsMaterial.dynamicFriction = canonicalPhysicalMaterial.dynamicFriction;
        }
    }

    private bool PlaceOnGround()
    {
		bool wasGrounded = IsGrounded;
        groundHits = 0;
        for (int i = 0; i < localAttachPoints.Length; i++)
        {
            if (localAttachPoints[i])
            {
                RaycastHit hit;
                Color debugColor = Color.yellow;
                Vector3 dir = -localAttachPoints[i].transform.up;
                Vector3 basePosition = localAttachPoints[i].transform.position;

                if (Physics.Raycast(basePosition - dir * castLength, dir, out hit, castLength * 2, groundMask))
                {
                    debugColor = Color.green;
                    hits[i] = hit.point;
                    groundHits++;
                }
                else
                {
                    hits[i] = basePosition + dir * castLength;
                }

                Debug.DrawRay(basePosition - dir * castLength, dir * castLength * 2, debugColor);
            }
        }

        if (groundHits > 0)
        {
            Quaternion rotation = Quaternion.LookRotation(hits[0] - hits[1]);
            boardElementsParent.rotation = rotation;
        }

		return wasGrounded != IsGrounded;
    }

	void OnCollisionEnter(Collision other)
	{
		if (OnHitFloor != null)
		{
			Debug.Log (string.Format ("Collision with {0} at {1}", other.collider, other.contacts [0].point));
			OnHitFloor.Invoke (transform.InverseTransformPoint(other.contacts [0].point), transform.up);
		}
	}


#if DEBUG
    void OnDrawGizmos()
    {
        UnityEditor.Handles.Label(transform.position + Vector3.up, string.Format("IsGrounded:{0}\nVelocity: {1}\nAngle: {2}°\nNose dive: {3}%", groundHits, velocity, Mathf.FloorToInt(velocityAngle), Mathf.FloorToInt(noseDiveTendency * 100)), new GUIStyle() { fontSize = 12, fontStyle = FontStyle.Bold, normal = new GUIStyleState() { textColor = Color.red } });
    }
#endif
}
