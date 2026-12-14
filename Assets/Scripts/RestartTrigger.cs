using System;
using UnityEngine;

public class RestartTrigger : Gate
{
	private void Awake()
	{
		this.OnGateTriggered += (Gate gate, PlayerController player) => 
		{
			if (Game.i && !Game.i.IsLoading)
			{
				Game.i.RestartLevel(true);
			}
		};
	}
}

