using UnityEngine;
using System.Collections;
using System;
using System.Collections.Generic;

public class Game : MonoBehaviour
{
    public const byte PLAYER_COUNT = 1;

	public struct FeatureSwitches
	{
	}

    public static Game i;

	public bool IsLoading {get { return loadingToken > 0; } }

	public Level Level { get; private set; }

	private event Action OnLevelLoaded;

	[SerializeField]
	private PlayerController playerPrefab;

    [SerializeField]
    private GameObject snowCamPrefab;

    private PlayerController[] players = new PlayerController[PLAYER_COUNT];

	private int loadingToken;

    void Awake()
    {
		if (Game.i) {
			Destroy (this);
			return;
		}

        i = this;
		UnityEngine.Object.DontDestroyOnLoad (this);
        UnityEngine.Object.Instantiate(snowCamPrefab, transform);
    }

	public PlayerController GetPlayer(byte index)
	{
		return players [index];
	}

	public void RestartLevel(bool gentleFade=false)
	{
		if (IsLoading) {
			Debug.LogError ("Cannot restart Level, i'm already loading");
			return;
		}

		Debug.Log ("Restarting level (gently? " + gentleFade + ")");

		if (gentleFade) {
			StartCoroutine (RestartLevelRoutine ());
		}
		else{
			ReloadLevelScene ();
		}
	}

	public void OnceLevelLoaded(Action callback)
	{
		if (Level) {
			callback ();
		} else {
			OnLevelLoaded += callback;
		}
	}

	public void RegisterLevel(Level level)
	{
		Level = level;

		UnityEngine.Assertions.Assert.IsTrue (playerPrefab, "Missing player prefab in Game prefab");
		for (byte i = 0; i < players.Length; i++) {
			if (players [i] != null) {
				Destroy (players [i].gameObject);
			}

			if (FindExistingStrayPlayerController (out players [i])) {
				// Nothing to do
			} else {
				players [i] = UnityEngine.Object.Instantiate (playerPrefab, level.transform) as PlayerController;
			}

			players [i].SetPlayerIndex (i);
			Level.RegisterPlayer (i);
			UnityEngine.Assertions.Assert.IsTrue (players [i], "Could not instantiate player");
		}

		if (OnLevelLoaded != null) {
			OnLevelLoaded.Invoke ();
			OnLevelLoaded = null;
		}
	}

	private bool FindExistingStrayPlayerController(out PlayerController ctrl)
	{
		ctrl = null;
		var controllers = FindObjectsOfType<PlayerController> ();
		for (int i = 0; i < controllers.Length; i++) {
			bool controllerIsStray = true;
			for (int j = 0; j < players.Length; j++) {
				if (controllers [i] == players [j]) {
					controllerIsStray = false;
					break;
				}
			}

			if (controllerIsStray) {
				ctrl = controllers [i];
				return true;
			}
		}

		return false;
	}

	private void ReloadLevelScene()
	{
		UnityEngine.SceneManagement.SceneManager.LoadScene (UnityEngine.SceneManagement.SceneManager.GetActiveScene ().name);
	}

	private IEnumerator RestartLevelRoutine()
	{
		loadingToken++;

		GameObject obj = new GameObject ("whiteFader");
		obj.transform.parent = this.transform;

		Canvas canvas = obj.AddComponent<Canvas> ();
		canvas.renderMode = RenderMode.ScreenSpaceOverlay;
		canvas.sortingOrder = 1000; // dw about it

		var image = obj.AddComponent<UnityEngine.UI.Image> ();

		var group = obj.AddComponent<CanvasGroup> ();

		group.alpha = 0f;

		while (group.alpha < 1f) {
			group.alpha += Time.unscaledDeltaTime;
			yield return null;
		}

		ReloadLevelScene ();

		while (group.alpha > 0f) {
			group.alpha -= Time.unscaledDeltaTime;
			yield return null;
		}

		GameObject.Destroy (obj);

		loadingToken--;
	}
}
