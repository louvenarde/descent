using UnityEngine;
using System.Collections;
using UnityEngine.UI;
using System.Collections.Generic;
using System;
using System.Text;
using TMPro;

public class Performance : MonoBehaviour
{
	public class PerformanceToggle
	{
		private Func<string> displayText;
		private string name;

		private string cachedText;

		public Action<sbyte> set;

		public PerformanceToggle (string name, Action<sbyte> set, Func<string> displayText)
		{
			this.name = name;
			this.set = (b) => {
				set (b);
				RefreshTxt ();
			};

			this.displayText = displayText;

			RefreshTxt ();
		}

		public void RefreshTxt ()
		{
			cachedText = string.Format ("{0}: {1}", name, displayText ());
		}

		public string GetDisplayTextSafe ()
		{
			return cachedText;
		}
	}

	[SerializeField]
	private CanvasGroup canvas;

	[SerializeField]
	private TextMeshProUGUI performanceInfo;

	[SerializeField]
	private TextMeshProUGUI performanceMenu;

	public static bool DisableDOF { get; private set; }
	public static bool DisableTiltShift { get; private set; }
	public static bool DisabeVignetteChroma { get; private set; }
	public static bool DisableSaturation { get; private set; }

	public bool ShouldShow { set { shouldDisplay = value; } }

	private PlayerInput input;

	private bool shouldDisplay;

	private bool readyForInput = true;

	#if !X360
	private const string ON = "<color=#AAFFAA>ON</color>";
	private const string OFF = "<color=#FF5555>OFF</color>";
	#else
    private const string ON = "ON";
    private const string OFF = "OFF";
#endif
	private SmoothFloat smoothFPS = new SmoothFloat ();

	private PerformanceToggle[] toggles;

	private int selectedItem = 0;

	private int sizeIndex = 0;


	private void Start ()
	{
		List<PerformanceToggle> toggles = new List<PerformanceToggle> ();

		toggles.Add (new PerformanceToggle (
			"Vignette/Chroma", (b) => DisabeVignetteChroma = b > 0, () => DisabeVignetteChroma ? OFF : ON
		));

		toggles.Add (new PerformanceToggle (
			"Depth Of Field", (b) =>  DisableDOF = b > 0, () =>DisableDOF ? OFF : ON
		));

		toggles.Add (new PerformanceToggle (
			"Tilt shift", (b) => DisableTiltShift = b > 0, () => DisableTiltShift ? OFF : ON
		));

		toggles.Add (new PerformanceToggle (
			"Saturation", (b) => DisableSaturation = b > 0, () => DisableSaturation ? OFF : ON
		));

		toggles.Add (new PerformanceToggle (
			"CameraFX", (_) => Toggle<CameraEffects> (), () => Get<CameraEffects> () ? OFF : ON
		));

		this.toggles = toggles.ToArray ();

		input = PlayerInput.MakeForPlatform (sizeIndex);
	}

	private void Update ()
	{
		canvas.alpha = shouldDisplay ? 1f : 0;

		PushPerformanceInfo ();
		DrawPerformanceMenu ();

		if (shouldDisplay) {
			input.Refresh ();

			Vector2 dpad = input.GetDPad ();

			if (dpad.y < -0.5f) {
				if (readyForInput) {
					toggles [selectedItem].set (1);
					readyForInput = false;
				}
			} else if (dpad.y > 0.5f) {
				if (readyForInput) {
					toggles [selectedItem].set (-1);
					readyForInput = false;
				}
			} else if (dpad.x < -0.5f) {
				if (readyForInput) {
					selectedItem++;
					selectedItem = selectedItem % toggles.Length;
					readyForInput = false;
				}
			} else if (dpad.x > 0.5f) {
				if (readyForInput) {
					selectedItem--;
					if (selectedItem < 0) {
						selectedItem = toggles.Length - 1;
					}

					readyForInput = false;
				}
			} else {
				readyForInput = true;
			}
		}
	}

    

	Camera[] GetAllCameras ()
	{
		return FindObjectsOfType<Camera> ();
	}

	bool Get<T> () where T : Behaviour
	{
		if (!shouldDisplay) {
			return false;
		}

		if (!readyForInput) {
			return false;
		}

		bool enabled = false;
		var cameras = GetAllCameras ();
		foreach (var cam in cameras) {
			var comp = cam.GetComponent<T> ();

			if (comp) {
				enabled |= comp.enabled;
			}
		}

		return enabled;
	}

	void Toggle<T> () where T : Behaviour
	{
		if (!shouldDisplay) {
			return;
		}

		if (!readyForInput) {
			return;
		}

		var cameras = GetAllCameras ();
		foreach (var cam in cameras) {
			var comp = cam.GetComponent<T> ();

			if (comp) {
				comp.enabled = !comp.enabled;
			}
		}
	}

	void DrawPerformanceMenu ()
	{
		if (shouldDisplay) {
			StringBuilder sb = new StringBuilder ();

			for (int index = 0; index < this.toggles.Length; index++) {
				if (index == selectedItem) {
					sb.Append (" > ");
				}

				sb.Append (this.toggles [index].GetDisplayTextSafe ());
                
				if (index == selectedItem) {
					sb.Append (" < ");
				}

				sb.AppendLine ();
			}

			performanceMenu.text = sb.ToString ();
		}
	}

	private static readonly StringBuilder sb = new StringBuilder ();

	void PushPerformanceInfo ()
	{
		if (shouldDisplay) {
			sb.Remove (0, sb.Length);

			// Game name
			sb.Append (Application.companyName);
			sb.Append (" ");
			sb.Append (Application.productName);
			sb.Append (" ");
			sb.Append (Application.version);
			sb.AppendLine ();

			// Disclaimer
#if !X360
			sb.Append ("<color=red>");
#endif
			sb.Append ("DO NOT DISTRIBUTE");
#if !X360
			sb.Append ("</color>");
#endif

			sb.AppendLine ();

			{
				{
					float dt = Time.unscaledDeltaTime;
					int fps = (int)(1f / dt);
					smoothFPS.Add (fps);

#if !X360
					const int TARGET_FPS = 50;
					const int BAD_FPS = 20;

					string color = "#AAFFAA";
					if (fps <= BAD_FPS) {
						color = "red";
					} else if (fps < TARGET_FPS) {
						color = "orange";
					}

					sb.Append ("<color=");
					sb.Append (color);
					sb.Append (">");
#endif
					sb.Append ((int)smoothFPS.Get());
					sb.Append (" fps");

#if !X360
					sb.Append ("</color>");
#endif
					sb.AppendLine ();
				}

				// Print controller




//                {
//                    for (int i = 0; i < Level.PLAYERS; i++)
//                    {
//                        string dump = Game.i.Level.GetPlayerDebugStateDump(i);
//                        sb.AppendLine(dump);
//                    }
//                }
			}

			performanceInfo.text = sb.ToString ();
		}
	}
}
