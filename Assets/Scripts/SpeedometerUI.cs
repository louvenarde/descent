using UnityEngine;
using System.Collections;
using TMPro;
using UnityEngine.UI;

public class SpeedometerUI : MonoBehaviour
{

	[SerializeField]
	private TextMeshProUGUI speedKph;

	[SerializeField]
	private Canvas canvas;

	const string EMPTY_FMT = "{0}";

	void Update ()
	{
		if (canvas) {
			canvas.enabled = Game.i && Game.i.Level;

			if (canvas.enabled) {
				PlayerController player = Game.i.GetPlayer (0);

				if (player != null) {
					canvas.enabled &= !player.IsFalling;

					if (canvas.enabled) {
						float speed = player.GetSpeedKPH ();
						if (speedKph) {
							speedKph.SetText (EMPTY_FMT, Mathf.FloorToInt (speed));
						}
					}
				}
			}
		}
	}
}
