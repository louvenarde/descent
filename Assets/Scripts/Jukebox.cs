using UnityEngine;
using System.Collections;
using UnityEngine.Audio;

public class Jukebox : MonoBehaviour {

	[SerializeField]
	private AudioMixer mixer;

	[SerializeField]
	private AudioSource[] drumTracks = new AudioSource[4];

	[SerializeField]
	private AnimationCurve trackBlendCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);

	[SerializeField]
	[Range(0f, 3f)]
	private float mockBlend = 0f;

	[SerializeField]
	private bool useMockBlend = false;

	[SerializeField]
	private bool forceMaxVolume = false;

	private float blend = 0f;

	private float maxVolume = 0f;

	private float airTimeDelta = 0f;

	void Awake()
	{
		for (int i = 0; i < drumTracks.Length; i++) {
			if (drumTracks [i]) {
				drumTracks [i].volume = 0f;
			}
		}

	}

	void Start()
	{
//		mixer = mixer.
	}


	// Update is called once per frame
	void Update () {

		if (!Game.i || !Game.i.Level) {
			return;
		}

		PlayerController controller = Game.i.GetPlayer (0);

		UpdateBlend (controller);
		UpdateVolume (controller);

		float blendResult = useMockBlend ? mockBlend : blend;
		for (int i = 0; i < drumTracks.Length; i++) {

			float delta = 1f - Mathf.Clamp01 (Mathf.Abs (i - blendResult));

			if (drumTracks [i]) {
				drumTracks [i].volume = delta * maxVolume;
			}
		}

		airTimeDelta += Time.unscaledDeltaTime * (controller.AirTime > 0f ? 0.25f : -1f);
		airTimeDelta = Mathf.Clamp01 (airTimeDelta);
		mixer.SetFloat("highPassFilter", Mathf.Lerp(10f,  1000f, airTimeDelta));

	}

	private void UpdateBlend(PlayerController controller)
	{

		if (controller.HasFallen) {
			blend = 0f;
		} else {
			float speedAmount01 = controller.GetStableSpeedAmount ();
			blend = Mathf.Lerp (0f, 2f, trackBlendCurve.Evaluate (speedAmount01));

			if (controller.StoredBonusSpeedKph > 0f) {
				blend = Mathf.Lerp (2f, 3f, (controller.StoredBonusSpeedKph / 10f));
			} 
		}
	}

	private void UpdateVolume(PlayerController controller)
	{
		maxVolume = Mathf.Clamp01((controller.GetStableSpeedAmount () * 4f));
		if (forceMaxVolume) {
			maxVolume = 1f;
		}
	}
}
