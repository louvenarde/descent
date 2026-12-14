using System;
using UnityEngine;

public class SlowMotion : MonoBehaviour
{

	[SerializeField]
	private float slowMoEnableTime = 1f;

	[SerializeField]
	private float slowMoDisableTime = 0.25f;

	[SerializeField]
	private float timeScaleWhenAirborne = 0.6f;

	[SerializeField]
	private bool onlySlowMoInAscendingPhase = true;

	private float timeScaleDelta = 0f;

	void Update () {
		if (!Game.i) {
			return;
		}

		PlayerController ctrl = Game.i.GetPlayer (0);


		bool mustSlowMo = false;

		if (Game.i.IsLoading) {
			mustSlowMo = true;
		}
		else if (ctrl) {
			if (ctrl.InCinematicAirTime) {
				if (!ctrl.IsDescending || !onlySlowMoInAscendingPhase) {
					mustSlowMo = true;
				}
			}
		}

		if (mustSlowMo) {
			timeScaleDelta += Time.deltaTime / slowMoEnableTime;
		} else {
			timeScaleDelta -= Time.deltaTime / slowMoDisableTime;
		}

		timeScaleDelta = Mathf.Clamp01 (timeScaleDelta);

		Time.timeScale = Mathf.Lerp(1f, timeScaleWhenAirborne, timeScaleDelta);
	}

	void OnDestroy()
	{
		Time.timeScale = 1f;
	}

}

