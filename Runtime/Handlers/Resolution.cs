using System.Collections.Generic;
using System.Linq;
using Nox.CCK.Settings;
using Nox.CCK.Utils;
using Nox.UI;
using Nox.UI.modals;
using UnityEngine;
using Nox.Settings.Clients;
using Nox.Settings.Runtime;

namespace Nox.Settings.Handlers {
	public sealed class Resolution : DropdownHandler {
		public override string[] Path
			=> new[] { "graphic", "display", "resolution" };

		public override int Order => 30000;

		public static string[] GetConfigPath(string s)
			=> new[] { "settings", "graphic", s };

		public static string[] GetConfigWidthPath()
			=> GetConfigPath("width");

		public static string[] GetConfigHeightPath()
			=> GetConfigPath("height");

		override protected GameObject GetPrefab()
			=> Main.Instance.CoreAPI.AssetAPI.GetAsset<GameObject>("prefabs/dropdown.prefab");

		override protected IModalBuilder GetModalBuilder(IMenu menu)
			=> Client.UiAPI.MakeModal(menu);

		public Resolution() {
			SetLabel($"settings.entry.{string.Join(".", Path)}.label");
			SetOptions(GetAvailableResolutions());
			var v = Value;
			Value = v;
			SetButtonText("settings.entry.graphic.resolution.option", v.x.ToString(), v.y.ToString());
			#if UNITY_EDITOR || UNITY_WEBGL
			// The window is owned by the host: the editor dislikes losing focus and a browser canvas is
			// sized by its page, so the row is shown read-only there.
			SetInteractable(false);
			#endif
		}

		public static new Vector2Int Value {
			get {
#if UNITY_WEBGL && !UNITY_EDITOR
				return new Vector2Int(Screen.width, Screen.height);
#else
				var config = Config.Load();
				var width  = config.Get(GetConfigWidthPath(), Screen.currentResolution.width);
				var height = config.Get(GetConfigHeightPath(), Screen.currentResolution.height);
				return new Vector2Int(width, height);
#endif
			}
			set {
				#if !UNITY_EDITOR && !UNITY_WEBGL
				var config = Config.Load();
				var screen = Screen.currentResolution;
				var mode   = Screen.fullScreenMode;
				if (value.x == screen.width && value.y == screen.height)
					mode = FullScreenMode.MaximizedWindow;
				Screen.SetResolution(value.x, value.y, mode, Screen.currentResolution.refreshRateRatio);
				config.Set(GetConfigWidthPath(), value.x);
				config.Set(GetConfigHeightPath(), value.y);
				config.Save();
				#endif
			}
		}

		private static Vector2Int FromString(string s) {
			var parts = s.Split('x');
			if (parts.Length != 2 || !int.TryParse(parts[0], out var width) || !int.TryParse(parts[1], out var height))
				return Vector2Int.zero;
			return new Vector2Int(width, height);
		}

		private static string ToString(Vector2Int v)
			=> $"{v.x}x{v.y}";

		private static Dictionary<string, string[]> GetAvailableResolutions()
			=> Screen.resolutions
				.Select(r => new Vector2Int(r.width, r.height))
				.Distinct()
				.OrderBy(r => r.x * r.y)
				.Reverse()
				.Select(
					res => (ToString(res), new[] {
						"settings.entry.graphic.resolution.option",
						res.x.ToString(),
						res.y.ToString()
					})
				)
				.ToDictionary(t => t.Item1, t => t.Item2);


		override protected void OnValueChanged(string value) {
			var res = FromString(value);
			Value = new Vector2Int(res.x, res.y);
			SetButtonText("settings.entry.graphic.resolution.option", res.x.ToString(), res.y.ToString());
		}
	}
}
