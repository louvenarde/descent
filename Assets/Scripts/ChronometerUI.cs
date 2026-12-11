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
	private Canvas canvas;

	const string EMPTY_FMT = "{0}"; // Note: :00 does not work in this version of c#
	const string EMPTY_FMT_MS = "{0}"; // nor does :000

	void Update ()
	{
		if (canvas) {
			canvas.enabled = Game.i && Game.i.Level;

			float time = Time.time;

			if (canvas.enabled) {
				if (minutes) {
					minutes.SetText (EMPTY_FMT, Mathf.FloorToInt(time/60f));
				}

				if (seconds) {
					seconds.SetText (EMPTY_FMT, Mathf.FloorToInt(time % 60));
				}

				if (miliseconds) {
					miliseconds.SetText (EMPTY_FMT_MS, Mathf.FloorToInt((time - Mathf.Floor(time)) * 1000));
				}
			}
		}
	}
}
