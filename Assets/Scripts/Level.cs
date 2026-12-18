using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class Level : MonoBehaviour {

	public event Gate.OnGateTriggeredDelegate OnStartGateTriggered;
	public event Gate.OnGateTriggeredDelegate OnSplitGateTriggered;
	public event Gate.OnGateTriggeredDelegate OnEndGateTriggered;
	public event Gate.OnGateTriggeredDelegate OnGateTriggered;

	[SerializeField]
	private TerrainGenerator generator;

	[SerializeField]
	private Gate gatePrefab;

	[Header("Optional")]
	[SerializeField]
	private float minimumDistanceBetweenAutoGates = 100f;
	[SerializeField]
	private Gate startGate;

	[SerializeField]
	private Gate endGate;

	[SerializeField]
	private Gate[] splitSegmentGates;

	[SerializeField]
	private Transform[] playerSpawns;

	private float killZ = -1000f;

	private List<Gate> activeGates = new List<Gate>();

	// Use this for initialization
	void Start () {
		InitializeGates ();

		Game.i.RegisterLevel (this);
	}

	public void RegisterPlayer(byte index)
	{
		var player = Game.i.GetPlayer (index);
		if (player) {
			Vector3 spawnPosition = Vector3.zero;
			Quaternion spawnRotation = Quaternion.identity;

			if (playerSpawns != null && playerSpawns.Length > 0) {
				Transform spawnPoint = playerSpawns [index % playerSpawns.Length];
				spawnPosition = spawnPoint.position;
				spawnRotation = spawnPoint.rotation;
			} else if (generator.Pieces.Count > 0){
				Vector3 direction = generator.Pieces [0].OutgoingConnector.exitPoint - generator.Pieces [0].transform.position;

				spawnPosition = generator.Pieces [0].transform.position + direction / 2f;
				spawnRotation = Quaternion.LookRotation (direction.normalized);
			}

			player.transform.position = spawnPosition;
			player.transform.rotation = spawnRotation;
			player.AddInitialImpulse ();
		}
	}

	private void Update()
	{
		if (!Game.i.IsLoading)
		{
			for (byte i = 0; i < Game.PLAYER_COUNT; i++) {
				var player = Game.i.GetPlayer (i);
				if (player) {
					if (player.Board.position.y < killZ) {
						Game.i.RestartLevel ();
						break;
					}
				}
			}
		
		}
	}

	private void InitializeGates()
	{
		if (!startGate) {
			var inst = Gate.Instantiate (gatePrefab, this.transform);
			startGate = inst as Gate;
			startGate.SetGateConnector(generator.Pieces[0].OutgoingConnector);
		}

		startGate.name = "START GATE";
		activeGates.Add(startGate);

		if (!endGate) {
			endGate = Gate.Instantiate (gatePrefab, this.transform) as Gate;
			endGate.SetGateConnector(generator.Pieces[Mathf.Max(0, generator.Pieces.Count-2)].OutgoingConnector);
		}

		endGate.name = "END GATE";
		activeGates.Add(endGate);

		if (splitSegmentGates == null || splitSegmentGates.Length <= 0) {
			var splitGatesList = new List<Gate> ();
			Vector3 lastPosition = Vector3.one * -10000f;
			for (int i = 1; i < generator.Pieces.Count - 2; i++) {
				Vector3 position = generator.Pieces [i].OutgoingConnector.exitPoint;

				if (Vector3.Distance (lastPosition, position) < minimumDistanceBetweenAutoGates) {
					continue;
				}

				var gate = Gate.Instantiate (gatePrefab, this.transform) as Gate;
				gate.SetGateConnector(generator.Pieces[i].OutgoingConnector);
				splitGatesList.Add (gate);
			
				lastPosition = position;
			}

			splitSegmentGates = splitGatesList.ToArray ();
		}

		startGate.SetGateType (Gate.EGateType.Start);
		endGate.SetGateType (Gate.EGateType.End);

		for (int i = 0; i < splitSegmentGates.Length; i++) {
			splitSegmentGates [i].name = string.Format("SPLIT GATE {0}", i);
			splitSegmentGates [i].SetGateType (Gate.EGateType.Split);
		}

		activeGates.AddRange (splitSegmentGates);

		RegisterGates ();

		SetKillZ ();
	}

	private void RegisterGates()
	{
		for (int i = 0; i < activeGates.Count; i++) {
			activeGates[i].OnGateTriggered += OnGateTriggeredCallback;
		}
	}

	private void SetKillZ()
	{
		for (int i = 0; i < activeGates.Count; i++) {
			killZ = Mathf.Min(activeGates [i].transform.position.y - 10f, killZ);
		}

	}

	void OnGateTriggeredCallback (Gate gate, PlayerController player)
	{
		Debug.Log (string.Format ("Gate hit {0} by {1}", gate, player));

		if (OnGateTriggered != null) {
			OnGateTriggered.Invoke (gate, player);
		}


		if (gate == startGate) {
			if (OnStartGateTriggered != null) {
				OnStartGateTriggered.Invoke (gate, player);
			}

			SoundEffects.Play ("sfx_chrono_start");

		} else if (gate == endGate) {
			if (OnEndGateTriggered != null) {
				OnEndGateTriggered.Invoke (gate, player);
			}

			SoundEffects.Play ("sfx_chrono_stop");

		} else if (gate.GateType == Gate.EGateType.Split){
			if (OnSplitGateTriggered != null) {
				OnSplitGateTriggered.Invoke (gate, player);
			}

			SoundEffects.Play ("sfx_chrono_start");

		}
	}


	#if UNITY_EDITOR
	void OnDrawGizmos()
	{

	}
	#endif
}
