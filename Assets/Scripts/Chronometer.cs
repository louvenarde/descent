using System;
using UnityEngine;

public class Chronometer : MonoBehaviour
{
	private uint currentTimeMiliseconds = 0;
	private bool chronometerIsRunning = false;
	private bool chronometerIsAvailable = false;

	public bool IsRunning()
	{
		return chronometerIsRunning;
	}

	public bool IsAvailable() 
	{
		return chronometerIsAvailable;
	}

	public float GetTimeSeconds()
	{
		return currentTimeMiliseconds / 1000f;
	}

	private void Start(){
		chronometerIsAvailable = false;
		Game.i.OnceLevelLoaded (() => {
			chronometerIsAvailable = true;
		
			Game.i.Level.OnStartGateTriggered += OnStartGateTriggered;
			Game.i.Level.OnEndGateTriggered += OnEndGateTriggered;
		});
	}

	void OnDestroy()
	{
		if (Game.i.Level) {

			Game.i.Level.OnStartGateTriggered -= OnStartGateTriggered;
			Game.i.Level.OnEndGateTriggered -= OnEndGateTriggered;
		}
	}

	private void OnStartGateTriggered(Gate gate, PlayerController player)
	{
		chronometerIsRunning = true;
	}

	private void OnEndGateTriggered(Gate gate, PlayerController player)
	{
		chronometerIsRunning = false;
	}

	private void Update()
	{
		if (Game.i.GetPlayer (0).IsFalling) {
			chronometerIsAvailable = false;
		}

		if (chronometerIsRunning && chronometerIsAvailable) {
			currentTimeMiliseconds += (uint)(Time.deltaTime * 1000);
		}
	}
}
