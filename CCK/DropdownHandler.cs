using System.Collections.Generic;
using System.Linq;
using Nox.Settings;
using Nox.UI;
using Nox.UI.Declarative;
using Nox.UI.Declarative.Layouts;
using Nox.UI.modals;
using UnityEngine;
using Logger = Nox.CCK.Utils.Logger;

namespace Nox.CCK.Settings {
	public abstract class DropdownHandler : ButtonHandler {
		private Dictionary<string, string[]> _options = new();
		private string _selectedKey;

		private bool menuIsModal;

		public override object Value => _selectedKey;

		public override bool IsTriggerable => false;

		/// <summary>Keys of the options: exactly what <see cref="Apply"/> accepts.</summary>
		public override string[] Suggestions
			=> _options.Keys.ToArray();

		/// <summary>Drawn as the same plate as a button, left aligned, with the chevron of `dropdown.prefab`.</summary>
		protected override string UiStyle
			=> UiLayout.SETTING_DROPDOWN_STYLE;

		/// <summary>The dropdown plate takes all the width left by the label, like the slider of a range row.</summary>
		protected override string UiWidth
			=> "fill";

		protected override UiNode UiRow(string labelKey, UiNode button)
			=> SettingsUi.SliderRow(labelKey, button);

		abstract protected IModalBuilder GetModalBuilder(IMenu menu);

		public override GameObject GetContent(RectTransform transform, IMenu menu) {
			var go = base.GetContent(transform, menu);
			menuIsModal = menu is IModalMenu;
			SetInteractable(_interactable);
			return go;
		}

		public override void OnClick(Nox.Settings.IContext context) {
			if (!context.Has("menu")) return;
			var menu = context.Get<IMenu>("menu");
			var builder = GetModalBuilder(menu);
			if (builder == null)
				return;
			builder.SetTitle($"settings.entry.{string.Join(".", Path)}.label");
			builder.SetClosable(true);
			builder.SetOptions(e => SetValue(e), _options);
			builder.SetContent("empty");
			var modal = builder.Build();
			modal.OnClose.AddListener(() => modal.Dispose());
			modal.Show();
		}

		virtual protected void OnValueChanged(string value) { }

		/// <summary>See <see cref="IHandler.Apply"/>.</summary>
		public override bool Apply(object value) {
			var text = value as string ?? value?.ToString();

			if (string.IsNullOrEmpty(text))
				return false;

			// Options loaded: the value must be one of them (an invalid value is refused). No option yet
			// (packs not registered, menu not built): the value is forwarded, the handler decides.
			if (_options.Count > 0 && !_options.ContainsKey(text))
				return false;

			SetValue(text);
			return true;
		}

		virtual protected void SetValue(string value, bool notify = true) {
			if (_options.Count == 0)
				return;
			if (!_options.ContainsKey(value))
				return;
			_selectedKey = value;
			Logger.LogDebug($"Setting value to {value}");
			SetButtonText(_options[value][0], _options[value].Skip(1).ToArray());
			if (!notify)
				return;
			OnValueChanged(value);
			SettingsNotifier.NotifyUpdated(this);
		}

		virtual protected void SetOptions(Dictionary<string, string[]> options)
			=> _options = options;

		override protected void SetInteractable(bool interactable) {
			_interactable = interactable;
			if (!_button)
				return;
			_button.interactable = IsEditable && menuIsModal;
		}
	}
}
