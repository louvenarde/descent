	using UnityEngine;
using System.Collections;
using TMPro;
using UnityEngine.UI;

public class SpeedometerUI : MonoBehaviour
{

	[SerializeField]
	private TextMeshProUGUI speedKphTextMesh;

	[SerializeField]
	private TextMeshProUGUI bonusSpeedKphTextMesh;

	[SerializeField]
	private TextMeshProUGUI coloredSpeedKph;

	[SerializeField]
	private Color baseColor = Color.yellow;

	[SerializeField]
	private Color speedBoostColor = Color.cyan;

	[SerializeField]
	private CanvasGroup canvas;

	[SerializeField]
	private RectTransform speedometerContainer;

	[SerializeField]
	private RectTransform bonusSpeedometerContainer;

	[SerializeField]
	private float speedBufferShowTime = 0.5f;

	const string EMPTY_FMT = "{0}";

	private float showBufferSpeed01 = 0f;

	void Update ()
	{
		if (canvas) {
			bool canvasEnabled = Game.i && Game.i.Level;

			if (canvasEnabled) {
				PlayerController player = Game.i.GetPlayer (0);

				if (player != null) {
					canvasEnabled &= !player.IsFalling;

					if (canvasEnabled) {
						float speed = player.GetSpeedKPH ();
						if (speedKphTextMesh) {
							speedKphTextMesh.SetText (EMPTY_FMT, Mathf.FloorToInt (speed));
						}

						float bonusSpeed = player.StoredBonusSpeedKph;
						if (bonusSpeedKphTextMesh) {
							bonusSpeedKphTextMesh.SetText (EMPTY_FMT, Mathf.FloorToInt (bonusSpeed));
						}

						if (player.InCinematicAirTime && bonusSpeed > 0f) {
							showBufferSpeed01 += Time.deltaTime / speedBufferShowTime;
						} else {
							showBufferSpeed01 = 0f;
						}

						showBufferSpeed01 = Mathf.Clamp01 (showBufferSpeed01);

						coloredSpeedKph.color = bonusSpeed > 0f ? speedBoostColor : baseColor;

						bonusSpeedometerContainer .localScale = new Vector3 (1f, showBufferSpeed01, 1f);
						speedometerContainer.localScale = new Vector3 (1f, 1f - showBufferSpeed01, 1f);
					}
				}
			}

			canvas.alpha = canvasEnabled ? 1f : 0f;
		}
	}
}
