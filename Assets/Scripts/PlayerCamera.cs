using UnityEngine;
using System.Collections;

public class PlayerCamera : MonoBehaviour {

    [SerializeField]
    private Material debugMaterial;

    [SerializeField]
    private float cameraDistance = 3f;

    [SerializeField]
    private float cameraHeight = 2f;

	[SerializeField]
	private float minFov = 60f;

	[SerializeField]
	private float maxFov = 120f;

	[SerializeField]
	private Camera cameraComponent;

	[SerializeField]
	private ParticleSystem speedLines;

	[SerializeField]
	private float maxBankingDegrees = 15;

	[SerializeField]
	private float bankAdjustmentSpeed = 5f;

	private PlayerController controller;

	private PlayerAnimation playerAnim;

	private SmoothVector smoothPlayerPosition = new SmoothVector();

	private float playerAdditionalTargetPositionOffset = 0f;

	private float currentBanking = 0f;

	private void Start()
	{

		if (Game.i)
		{
			Game.i.OnceLevelLoaded (RegisterPlayer);
		}
	}

	private void RegisterPlayer()
	{
		PlayerController player = Game.i.GetPlayer (0);
		controller = player;
		playerAnim = player.Animation;
	}


    private void FixedUpdate()
	{
		if (!playerAnim) {
			return;
		}

		if (!controller) {
			return;
		}

		Vector3 playerPosition = playerAnim.GetCameraTarget ();

		if (controller.InCinematicAirTime) {
//			playerAdditionalTargetPositionOffset = Mathf.Clamp (playerAdditionalTargetPositionOffset - Time.deltaTime, 0f, 1f);
		} else {
			playerAdditionalTargetPositionOffset = Mathf.Clamp (playerAdditionalTargetPositionOffset + Time.deltaTime * 3f, 0f, 1f);
		}

		playerPosition += Vector3.up * playerAdditionalTargetPositionOffset;
		smoothPlayerPosition.Add (playerPosition);

		Vector3 target = smoothPlayerPosition.Get();

		transform.LookAt(target);

        Vector3 direction = (transform.position - target);
        direction.y = 0f;
        transform.position = direction.normalized * cameraDistance + target + cameraHeight * Vector3.up;
    
		if (controller) {
			
			float speed01 = Mathf.Clamp01 ((controller.GetStableSpeedAmount () - controller.CinematicAirTime));

			if (cameraComponent) {
				cameraComponent.fieldOfView = Mathf.Lerp (minFov, maxFov, speed01);
			}

			if (speedLines) {
				speedLines.startColor = new Color (1f, 1f, 1f, speed01);
			}

			float delayedInput = (controller.GetFrontFootDelayedInput ().x + controller.GetBackFootDelayedInput ().x) / 2f;
			float banking = Mathf.Lerp (-maxBankingDegrees, maxBankingDegrees, (delayedInput + 1) /2f);

			currentBanking = Mathf.Lerp(currentBanking, banking, bankAdjustmentSpeed * Time.deltaTime);

			transform.Rotate(-currentBanking * Vector3.forward, Space.Self);
		}
	}

    /*
    private void OnPostRender()
    {
#if UNITY_EDITOR
        if (!UnityEditor.EditorApplication.isPlaying)
        {
            return;
        }
#endif

        if (!debugMaterial)
        {
            return;
        }

        if (controller && controller.Posture != null && controller.Placement != null)
        {
            GL.Begin(GL.LINES);
            debugMaterial.SetPass(0);

            var board = controller.Placement.Board;
            var posture = controller.Posture;
            for (int foot = 0; foot < PlayerController.FEET; foot++)
            {
                //GL.Color(foot == PlayerController.LEFT ? Color.red : Color.blue);
                GL.Color(Color.green);

                GL.Vertex(board.TransformPoint(posture.feetPosition[foot]));
                GL.Vertex(board.TransformPoint(posture.kneesPosition[foot]));

                GL.Vertex(board.TransformPoint(posture.kneesPosition[foot]));
                GL.Vertex(board.TransformPoint(posture.hipsPosition[foot]));
            }

            GL.Color(Color.green);
            GL.Vertex(posture.hipsPosition[PlayerController.LEFT]);
            GL.Vertex(posture.hipsPosition[PlayerController.RIGHT]);

            GL.End();
        }

    }
    */

}
