using UnityEngine;
using System.Collections;

public class BoardAnimation : MonoBehaviour
{


	[SerializeField]
	private BoardController controller;

	[SerializeField]
	private Transform sideSnowFXHolder;

	[SerializeField]
	private ParticleSystem[] snowDriftFX;

	[SerializeField]
	private ParticleSystem groundedImpactFX;

	[SerializeField]
	private SpriteRenderer boardTrailSpriteRenderer;

	[Range (0, 1)]
	[SerializeField]
	private float snowFxDriftAmountThreshold = 0.25f;

	bool wasGrounded = false;

	// Use this for initialization
	void Start ()
	{
	
	}
	
	// Update is called once per frame
	void Update ()
	{

		if (!controller) {
			return;
		}

		UpdateTrail ();
		UpdateSnowDriftFX ();
		UpdateSnowImpactFX ();

		wasGrounded = controller.IsGrounded;
	}


	private void UpdateSnowImpactFX ()
	{
		if (controller.IsGrounded && !wasGrounded) {
			if (groundedImpactFX) {
				groundedImpactFX.Play ();
			}
		}
	}

	private void UpdateSnowDriftFX ()
	{
		if (sideSnowFXHolder) {

			float dot = Vector3.Dot (controller.Velocity.normalized, controller.transform.forward);
			float sideMovementAmount = 1f - Mathf.Abs (dot);

			float fxAmount = sideMovementAmount * controller.ControlFromVelocity01;

			bool shouldPlay = fxAmount > snowFxDriftAmountThreshold && controller.IsGrounded;

			sideSnowFXHolder.transform.localEulerAngles = Vector3.up * (180f - 90f * Mathf.Sign (controller.LocalVelocity.x));

			for (int i = 0; i < snowDriftFX.Length; i++) {
				if (snowDriftFX [i]) {
					if (shouldPlay && !snowDriftFX [i].isPlaying) {
						snowDriftFX [i].Play ();
					} else if (!shouldPlay && snowDriftFX [i].isPlaying) {
						snowDriftFX [i].Stop ();
					}
				}
			}
		}
	}

	private void UpdateTrail ()
	{
		if (boardTrailSpriteRenderer) {
			if (controller.IsGrounded) {

				if (!wasGrounded) {
					boardTrailSpriteRenderer.color = Color.white;
				} else {
					// The first time we hit the snow we want a big impact so we set the sprite to white, then we lerp to a more subtle deformation 
					boardTrailSpriteRenderer.color = Color.Lerp (boardTrailSpriteRenderer.color, Color.grey, 0.02f);
				}
			} else {
				boardTrailSpriteRenderer.color = new Color (0, 0, 0, 0);
			}
		}

	}
}
