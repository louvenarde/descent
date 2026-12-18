using UnityEngine;
using System.Collections;


public class BlackBars : MonoBehaviour {

	[SerializeField]
	private UnityEngine.UI.Image[] blackBars;

	private float blackBarAmount = 0f;


	// Use this for initialization
	void Start () {
	
	}
	
	void Update () {
		if (!Game.i) {
			return;
		}

		PlayerController ctrl = Game.i.GetPlayer (0);


		if (ctrl) {
			UpdateBlackBars (ctrl);

			for (int i = 0; i < blackBars.Length; i++) {
				blackBars [i].fillAmount = blackBarAmount;
			}

		}
	}


	private void UpdateBlackBars(PlayerController ctrl)
	{
		if (ctrl.CinematicAirTime > 0f || ctrl.HasFallen) {
			blackBarAmount = Mathf.Clamp01 (blackBarAmount + Time.deltaTime);
		} else {
			blackBarAmount = Mathf.Clamp01 (blackBarAmount - Time.deltaTime * 3f);
		} 
	}
}
