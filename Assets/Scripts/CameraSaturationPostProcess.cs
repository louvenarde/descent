using UnityEngine;
using System.Collections;
using UnityStandardAssets.ImageEffects;

[ExecuteInEditMode]
public class CameraSaturationPostProcess : ImageEffectBase {

	[SerializeField]
	[Range(0f, 1f)]
	private float saturationAmount = 1f;

	public float SaturationAmount01 {
		get{ return saturationAmount; }
		set{ saturationAmount = value; }
	}

	// Called by camera to apply image effect
	void OnRenderImage (RenderTexture source, RenderTexture destination) {
		material.SetFloat ("_SaturationAmount", saturationAmount);
		Graphics.Blit (source, destination, material);
	}
}
