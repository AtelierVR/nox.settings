using Nox.CCK.Settings;
using Nox.CCK.Utils;
using Nox.Settings.Runtime;
using Nox.UI;
using UnityEngine;
using Entry = Nox.CCK.Language.Language;

namespace Nox.Settings.Handlers {
	public class Framerate : RangeHandler {
		public class FramerateBehavior : MonoBehaviour {
			public Framerate Handler;
			public const float DELAY = 0.5f;
			private float _timer = DELAY;

			private void Update() {
				_timer += Time.deltaTime;
				if (_timer < DELAY)
					return;
				_timer = 0f;
				var v = Mathf.RoundToInt(1f / Time.deltaTime);
				Handler.SetTypeKey(new Entry(
					"settings.range.value.framerate",
					v.ToString()
				));
			}

			private void OnDestroy() {
				Handler = null;
				Destroy(this);
			}
		}

		public const int V_SYNC = 10;
		public const int UNCAPPED = MAX_FRAMERATE;
		public const int MAX_FRAMERATE = 240;

		private FramerateBehavior _behavior;

		public override string[] Path
			=> new[] { "performances", "framerate" };

		public override int Order => 20000;

		public static string[] GetConfigPath()
			=> new[] { "settings", "performances", "framerate" };

		override protected GameObject GetPrefab()
			=> Main.Instance.CoreAPI.AssetAPI.GetAsset<GameObject>("prefabs/range.prefab");

		public override GameObject GetContent(RectTransform transform, IMenu menu) {
			var generated = base.GetContent(transform, menu);
			_behavior         = generated.AddComponent<FramerateBehavior>();
			_behavior.Handler = this;
			return generated;
		}

		public Framerate() {
			SetRange(V_SYNC, MAX_FRAMERATE);
			SetStep(1f);
			SetValue(Value);
			SetLabelKey($"settings.entry.{string.Join(".", Path)}.label");
		}

		public static new float Value {
			get => Config.Load().Get(GetConfigPath(), V_SYNC);
			set {
				var v = Mathf.RoundToInt(value);

				var config = Config.Load();
				config.Set(GetConfigPath(), v);
				config.Save();

				switch (v) {
					case V_SYNC:
						QualitySettings.vSyncCount  = 1;
						Application.targetFrameRate = -1;
						break;
					case UNCAPPED:
						QualitySettings.vSyncCount  = 0;
						Application.targetFrameRate = -1;
						break;
					default:
						QualitySettings.vSyncCount  = 0;
						Application.targetFrameRate = v;
						break;
				}
			}
		}

		override protected void OnValueChanged(float value) {
			Value = value;
			var v = Mathf.RoundToInt(value);

			switch (v) {
				case V_SYNC:
					SetValueKey("settings.entry.performances.framerate.option.vsync");
					break;
				case UNCAPPED:
					SetValueKey("settings.entry.performances.framerate.option.uncapped");
					break;
				default:
					SetValueKey("settings.range.value.framerate");
					break;
			}
		}
	}
}
