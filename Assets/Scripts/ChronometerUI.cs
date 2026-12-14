using UnityEngine;
using System.Collections;
using TMPro;
using UnityEngine.UI;

public class ChronometerUI : MonoBehaviour
{

	[SerializeField]
	private TextMeshProUGUI minutes;

	[SerializeField]
	private TextMeshProUGUI seconds;

	[SerializeField]
	private TextMeshProUGUI miliseconds;

	[SerializeField]
	private CanvasGroup canvas;

	private Chronometer chronometer;

	const string EMPTY_FMT = "{0}";
	// Note: :00 does not work in this version of c#
	const string EMPTY_FMT_MS = "{0}";
	// nor does :000

	private readonly char[] buff = new char[3];

	void Start ()
	{
		Game.i.OnceLevelLoaded (() => {
			chronometer = FindObjectOfType<Chronometer> ();
		});

	}

	void Update ()
	{
		if (canvas && chronometer) {
			bool canvasEnabled = Game.i && Game.i.Level && chronometer.IsAvailable();

			float time = chronometer.GetTimeSeconds ();

			if (canvasEnabled) {
				if (minutes) {
					FormatNumberToBuff (Mathf.FloorToInt (time / 60f));
					minutes.SetCharArray (buff, 1, 2);
				}

				if (seconds) {
					FormatNumberToBuff (Mathf.FloorToInt (time % 60f));
					seconds.SetCharArray (buff, 1, 2);
				}

				if (miliseconds) {
					FormatNumberToBuff (Mathf.FloorToInt ((time - Mathf.Floor (time)) * 1000));
					miliseconds.SetCharArray (buff, 0, 3);
				}
			}

			canvas.alpha = canvasEnabled ? 1f : 0f;
		}
	}

	private void FormatNumberToBuff (int number)
	{
		buff [0] = (char)(0x30 + (number / 100) % 10);
		buff [1] = (char)(0x30 + (number / 10) % 10);
		buff [2] = (char)(0x30 + (number % 10));
	}
}
