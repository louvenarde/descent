using UnityEngine;
using UnityEngine.Rendering;
using System.Collections;

[ExecuteInEditMode]
public class SnowCamera : MonoBehaviour
{
	[SerializeField]
	private MeshRenderer previousPlane;

	[Header("Optional")]
    [SerializeField]
    private GameObject follow;

    private Material prevMaterial;

    private RenderTexture prevTarget = null;
    private RenderTexture target;
    private Camera cam;

	// Use this for initialization
	void Start ()
    {
        prevMaterial = new Material(Shader.Find("Unlit/Texture"));
        previousPlane.sharedMaterial = prevMaterial;

        cam = GetComponent<Camera>();

		if (Game.i)
		{
			Game.i.OnceLevelLoaded (RegisterPlayer);
    	}
	}

	void OnDestroy()
	{
		#if UNITY_EDITOR
		if (UnityEditor.EditorApplication.isPlaying)
		{
			Destroy (prevMaterial);
		}
		else
		{
			DestroyImmediate (prevMaterial);
		}
		#else
		Destroy (prevMaterial);
		#endif
	}

	private void RegisterPlayer()
	{
		PlayerController player = Game.i.GetPlayer (0);
		follow = player.Board.gameObject;
	}

	private void FixedUpdate()
	{
		if (!follow || !previousPlane) {
			return;
		}
	}

	private void UpdatePosition()
	{
		float dx9Offset = 0;
		if(SystemInfo.graphicsDeviceType == GraphicsDeviceType.Direct3D9)
			dx9Offset = 5.0f / 256.0f; // *sigh* d3d9 has the awful half-pixel offset on texture coordinates, without this the snow trail will slide on their own
		previousPlane.transform.position = transform.position - new Vector3(dx9Offset, 30, dx9Offset);

		//transform.position = follow.transform.position + new Vector3(0, 20, 0);
		transform.position = new Vector3(
			Mathf.Round(follow.transform.position.x),
			Mathf.Round(follow.transform.position.y) + 20,
			Mathf.Round(follow.transform.position.z)
		);
	}

	// Update is called once per frame
	void Update ()
    {
		if (!follow || !previousPlane) {
			return;
		}


		UpdatePosition ();

        Shader.SetGlobalMatrix("_SnowCameraMatrix", this.transform.worldToLocalMatrix);

        if (prevTarget != null) RenderTexture.ReleaseTemporary(prevTarget);
        prevTarget = target;
        if(prevTarget) prevTarget.filterMode = FilterMode.Point;
        prevMaterial.SetTexture("_MainTex", prevTarget);

        target = RenderTexture.GetTemporary(256, 256, 24, RenderTextureFormat.R8, RenderTextureReadWrite.Linear);
        target.filterMode = FilterMode.Bilinear;
        cam.targetTexture = target;

        Shader.SetGlobalTexture("_SnowRT", target);
    }
}
