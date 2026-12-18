using UnityEngine;
using System.Collections;
using UnityStandardAssets.ImageEffects;

[ExecuteInEditMode]
public class CameraEffects : MonoBehaviour {

	[SerializeField]
	private CameraSaturationPostProcess saturation;

	[SerializeField]
	private TiltShift tiltShift;

	[SerializeField]
	private DepthOfField depthOfField;

	[SerializeField]
	private VignetteAndChromaticAberration vignetteChroma;

	[SerializeField]
	private Vector2 saturationRange = new Vector2(0f, 1f);

	[SerializeField]
	private Vector2 dofRange = new Vector2(0.48f, 2f);

	[SerializeField]
	private Vector2 tiltShiftRange = new Vector2(0f, 0.25f);

	[SerializeField]
	private Vector2 vignetteRange = new Vector2(0f, -0.19f);

	[SerializeField]
	private Vector2 chromaRange = new Vector2(0f, 8f);


	private Chronometer chronometer;

	private float saturationAmount = 0f;

	private float dofAmount = 0f;

	void Start ()
	{
		if (Game.i) {
			Game.i.OnceLevelLoaded (() => {
				chronometer = FindObjectOfType<Chronometer> ();
			});
		}

	}

	void OnDisable()
	{
		tiltShift.enabled = false;
		depthOfField.enabled = false;
		saturation.enabled = false;
		vignetteChroma.enabled = false;
	}

	void OnEnable()
	{
		saturation.enabled = !Performance.DisableSaturation;
		Update ();
	}

	// Update is called once per frame
	void Update () {
		if (!Game.i) {
			return;
		}

		PlayerController ctrl = Game.i.GetPlayer (0);


		if (ctrl) {
			UpdateSaturation (ctrl);
			tiltShift.enabled = !Performance.DisableTiltShift;
			depthOfField.enabled = !Performance.DisableDOF;
			vignetteChroma.enabled = !Performance.DisabeVignetteChroma;

			UpdateDof (ctrl);
			tiltShift.maxBlurSize = Mathf.Lerp (tiltShiftRange.x, tiltShiftRange.y, ctrl.GetStableSpeedAmount ());

			vignetteChroma.intensity = Mathf.Lerp (vignetteRange.x, vignetteRange.y, ctrl.GetStableSpeedAmount ());
			vignetteChroma.chromaticAberration = Mathf.Lerp (chromaRange.x, chromaRange.y, ctrl.GetStableSpeedAmount () * Mathf.Clamp01(1f - ctrl.CinematicAirTime));


			depthOfField.focalSize = Mathf.Lerp(dofRange.x, dofRange.y, 1f - dofAmount);

			if (Camera.main) {
				depthOfField.focalLength = Vector3.Distance (ctrl.Board.position, Camera.main.transform.position);
			}

		} else {
			saturationAmount = 1f;
			tiltShift.enabled = false;
			depthOfField.enabled = false;
			vignetteChroma.enabled = false;
		}

		if (ctrl && ctrl.HasFallen) {
			saturation.SaturationAmount01 = 0f;
		}
		else
		{
			saturation.SaturationAmount01 = Mathf.Lerp(saturationRange.x, saturationRange.y, saturationAmount);
		}
	}


	private void UpdateDof(PlayerController ctrl)
	{
		if (ctrl.HasFallen) {
			dofAmount = 1f;
		}
		else if (!chronometer.IsRunning ()) {
			dofAmount = 0f;
		} else {
			if (ctrl.InCinematicAirTime && !ctrl.IsDescending) {
				dofAmount = Mathf.Clamp01 (dofAmount + Time.deltaTime);
			} else if (ctrl.InCinematicAirTime && ctrl.IsDescending) {
				dofAmount = Mathf.Clamp01 (dofAmount - Time.deltaTime);
			} else {
				dofAmount = Mathf.Clamp01 (dofAmount - Time.deltaTime * 3f);
			}
		}
	}

	private void UpdateSaturation(PlayerController controller)
	{
		{
			saturationAmount = controller.smoothStableSpeedAmount;

//		if (chronometer.IsAvailable ()) {
//			if (chronometer.IsRunning ()) {
//				saturationAmount = Mathf.Clamp01 (saturationAmount + Time.deltaTime);
//			} else if (chronometer.GetTimeSeconds() <= 0f){
//				saturationAmount = 0F;
//			}
//		} else {
//			saturationAmount = 1f;
//		}
		}
	}
}
