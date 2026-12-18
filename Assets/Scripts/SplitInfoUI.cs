using UnityEngine;
using System.Collections;
using TMPro;
using UnityEngine.UI;

public class SplitInfoUI : MonoBehaviour {

	[SerializeField]
	private TextMeshProUGUI splitName;

	// Use this for initialization
	void Start () {
		splitName.text = string.Empty;
		Game.i.OnceLevelLoaded(() =>
        {
            Game.i.Level.OnGateTriggered += Level_OnGateTriggered;
		});
	}

    private void Level_OnGateTriggered(Gate gate, PlayerController player)
    {
        splitName.text = gate.name;
    }


	void OnDestroy()
	{
		if (Game.i.Level)
        {
            Game.i.Level.OnGateTriggered -= Level_OnGateTriggered;
        }
	}
}
