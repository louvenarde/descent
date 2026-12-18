using UnityEngine;

using System.Linq;
using System.Collections.Generic;

public class SoundEffects

        : MonoBehaviour
{
	public enum MilitaryOvertakeSoundEffect
	{
		Progressing,
		Stalling,
		Decreasing
	}

	[SerializeField]
	private AudioClip[] bank;

	private readonly Queue<AudioSource> sources = new Queue<AudioSource> ();
        
	private AudioClip nextSfx;

	private static SoundEffects i;

	private AudioSource oneShotSource;

	private void Awake ()
	{
		i = this;

		oneShotSource = GetSource ();
	}

	private void OnDestroy ()
	{
		if (i == this) {
			i = null;
		}
	}

	private AudioSource CreateSource ()
	{
		var source = gameObject.AddComponent<AudioSource> ();
		return source;
	}

	private AudioSource GetSource ()
	{
		AudioSource src;
		if (sources.Count > 0) {
			src = sources.Dequeue ();
		} else {
			src = CreateSource ();
		}

		src.volume = 1f;
		src.playOnAwake = false;
		src.loop = true;
		src.spatialBlend = 0.0f;

		return src;
	}

	private void ReleaseSource (AudioSource source)
	{
		sources.Enqueue (source);
	}

	public static void Play (string name, float volume01 = 1f)
	{
		if (i) {
			i.PlayInternal (name, volume01);
		}
	}

	public static void ConfirmLight ()
	{
		Play ("sfx_light_confirm");
	}

	public static void ConfirmHeavy ()
	{
		Play ("sfx_heavy_confirm");
	}

	private void PlayInternal (string name, float volume01)
	{
//            if (Game.i.LocalPlayer.SfxEnabled) {
		if (Find (name, ref nextSfx)) {
			oneShotSource.PlayOneShot (nextSfx, volume01);
		} else {
			Debug.LogError (string.Format ("Missing sound {0}", name));
		}
//            }
	}

	private bool Find (string name, ref AudioClip sfx)
	{
		for (int i = 0; i < bank.Length; i++) {
			if (bank [i].name.Equals (name, System.StringComparison.InvariantCultureIgnoreCase)) {
				sfx = bank [i];
				return true;
			}
		}

		return false;
	}

	#if UNITY_EDITOR
	private void OnValidate ()
	{
		bank = bank.Distinct ().ToArray ();
	}
	#endif
}
