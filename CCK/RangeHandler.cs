using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using Nox.CCK.Language;
using Nox.CCK.Theme;
using Nox.CCK.Utils;
using Nox.Settings;
using Nox.UI;
using Nox.UI.Declarative;
using Nox.UI.Declarative.Layouts;
using UnityEngine;
using UnityEngine.UI;
using Entry = Nox.CCK.Language.Language;

namespace Nox.CCK.Settings {
	public abstract class RangeHandler : IHandler {
		public abstract string[] Path { get; }

		public virtual bool IsActive
			=> true;

		/// <summary>See <see cref="IHandler.IsEditable"/>.</summary>
		public virtual bool IsEditable
			=> _interactable;

		public virtual void OnUpdated(IHandler handler) { }

		public virtual int Order
			=> 0;

		public virtual int CompareTo(IHandler other)
			=> Order.CompareTo(other.Order);

		private Slider _range;
		private TextLanguage _textLabel;
		private TextLanguage _textValue;
		private TextLanguage _textType;
		private float _min;
		private float _max;
		private float _value;
		private float _step;
		private float _shownValue;
		private bool _shown;
		private string _keyLabel;
		private Entry _keyType = "settings.range.type.empty";
		private Entry _keyValue = "settings.range.value.float";
		private bool _interactable = true;

		private float Min
			=> Bound(_min, true);

		private float Max
			=> Bound(_max, false);

		/// <summary>
		/// A bound quantised on the step. The division carries the float noise of the step
		/// (<c>1 / 0.001</c> is 999.9999), so a whole bound was lost: a slider declared from 0 to 1 stopped at
		/// 0.999 and could never reach its maximum.
		/// </summary>
		private float Bound(float value, bool ceil) {
			if (_step <= 0f)
				return value;

			var steps = (double)value / _step;
			var nearest = Math.Round(steps);

			if (Math.Abs(steps - nearest) < 1e-3)
				steps = nearest;

			return (float)((ceil ? Math.Ceiling(steps) : Math.Floor(steps)) * _step);
		}

		public float Value
			=> Mathf.Round(Mathf.Clamp(_value, Min, Max) / Step) * Step;

		object IHandler.Value
			=> Value;

		private float Step
			=> _step > 0
				? _step
				: float.Epsilon;

		abstract protected GameObject GetPrefab();

		/// <summary>
		/// Declarative content of the entry: its label, the value it holds and the slider, between the bounds
		/// and with the step the derived handler declared.
		/// </summary>
		public virtual UiNode GetUi(Nox.Settings.IContext context) {
			var widgets = new List<UiNode>(2) {
				Ui.Slider(Value, OnInternalValueChanged, Ui.Props(
					("style", UiLayout.SETTING_RANGE_STYLE),
					("min", Min),
					("max", Max),
					("whole", _step % 1 == 0),
					("value-text", _keyValue),
					("unit-text", _keyType),
					("width", "fill"),
					("height", "@number/height-control"),
					("disabled", !IsEditable)
				))
			};

			if (HasToggle)
				widgets.Add(Ui.Switch(ToggleValue, OnToggleToggled, Ui.Props(
					("style", UiLayout.SETTING_SWITCH_STYLE),
					("disabled", !IsEditable)
				)));

			return SettingsUi.SliderRow(_keyLabel, widgets.ToArray());
		}

		/// <summary>Whether the entry pairs its slider with a mute switch (the volume rows).</summary>
		protected virtual bool HasToggle
			=> false;

		/// <summary>State of the companion switch.</summary>
		protected virtual bool ToggleValue
			=> false;

		/// <summary>Called when the user flips the companion switch.</summary>
		protected virtual void OnToggleValueChanged(bool value) { }

		private void OnToggleToggled(bool value) {
			OnToggleValueChanged(value);
			SettingsNotifier.NotifyUpdated(this);
		}

		public virtual GameObject GetContent(RectTransform transform, IMenu menu) {
			var asset = GetPrefab();
			var go = asset.Instantiate(transform);
			var destroy = go.GetOrAddComponent<DestroyComponent>();
			destroy.Destroyed.AddListener(OnDestroy);
			_range = Reference.GetComponent<Slider>("range", go);
			_textLabel = Reference.GetComponent<TextLanguage>("label", go);
			_textValue = Reference.GetComponent<TextLanguage>("value", go);
			_textType = Reference.GetComponent<TextLanguage>("type", go);
			_shown = false;
			UpdateSlider();
			UpdateValue();
			SetLabelKey(_keyLabel);
			_textType?.UpdateText(_keyType.Key);
			_textValue?.UpdateText(_keyValue.Key);
			_range.onValueChanged.AddListener(OnInternalValueChanged);
			RefreshEditable();

			ThemeManager.Apply(go);
			return go;
		}

		private void OnInternalValueChanged(float value) {
			if (Mathf.Approximately(_value, value))
				return;
			_value = value;
			UpdateValue();
			OnValueChanged(Value);
			SettingsNotifier.NotifyUpdated(this);
		}

		protected void SetLabelKey(string key) {
			_keyLabel = key;
			if (_textLabel)
				_textLabel.UpdateText(key);
		}

		protected void SetTypeKey(Entry key) {
			var changed = _keyType.ToString() != key.ToString();

			_keyType = key;

			if (_textType)
				_textType.UpdateText(key.Key, key.Arguments == null
					? null
					: Array.ConvertAll(
						key.Arguments,
						argument => Convert.ToString(argument)
					));

			if (changed)
				SettingsNotifier.NotifyUpdated(this);
		}

		protected void SetValueKey(Entry key) {
			_keyValue = key;
			_shown = false;
			if (_textValue)
				_textValue.UpdateText(
					key.Key,
					key.Arguments == null
						? null
						: Array.ConvertAll(
							key.Arguments,
							argument => Convert.ToString(argument)
						));
		}

		virtual protected void SetInteractable(bool interactable) {
			_interactable = interactable;
			RefreshEditable();
		}

		/// <summary>Re-applies <see cref="IsEditable"/> on the widget, after the availability changed.</summary>
		protected void RefreshEditable() {
			if (_range)
				_range.interactable = IsEditable;
		}

		virtual protected void OnDestroy() {
			_range.onValueChanged.RemoveListener(OnInternalValueChanged);
			_range = null;
			_textLabel = null;
			_textValue = null;
			_textType = null;
		}


		abstract protected void OnValueChanged(float value);

		/// <summary>See <see cref="IHandler.Apply"/>.</summary>
		public bool Apply(object value) {
			if (value == null)
				return false;

			try {
				SetValue(System.Convert.ToSingle(value, System.Globalization.CultureInfo.InvariantCulture));
				return true;
			} catch (System.Exception) {
				return false;
			}
		}

		public UniTask<GameObject> GetContentAsync(RectTransform transform, IMenu menu, CancellationToken cancellationToken = default) {
			cancellationToken.ThrowIfCancellationRequested();
			return UniTask.FromResult(GetContent(transform, menu));
		}

		/// <summary>
		/// Applies the bounds of the entry to the slider, and the stored value only when the slider is not
		/// already there. The page rereads every entry after each change and the slider is driven by the
		/// pointer while it is held: writing the value back on every pass fought the drag, since the value the
		/// entry keeps is quantised on the step and the one the slider holds is not.
		/// </summary>
		private void UpdateSlider() {
			if (!_range)
				return;

			_range.minValue = Min;
			_range.maxValue = Max;
			_range.wholeNumbers = _step % 1 == 0;

			var value = Value;

			if (Mathf.Abs(_range.value - value) <= Step * 0.5f)
				return;

			_range.SetValueWithoutNotify(value);
		}

		/// <summary>
		/// Writes the value into the row. The page rereads every entry after each change, so the row is asked
		/// again for a value that usually did not move: rebuilding the six forms of an unchanged value marked
		/// its text dirty and made the whole canvas redraw for nothing.
		/// </summary>
		private void UpdateValue() {
			if (!_textValue)
				return;

			var value = Value;

			if (_shown && Mathf.Approximately(_shownValue, value))
				return;

			_shown = true;
			_shownValue = value;

			_textValue.UpdateText(
				new[] {
					value.ToString("0"),
					value.ToString("0.00"),
					(value * 100).ToString("0"),
					(value * 100).ToString("0.00"),
					string.Concat(BitConverter.GetBytes(value).Select(b => Convert.ToString(b, 2).PadLeft(8, '0'))),
					string.Concat(BitConverter.GetBytes(value).Select(b => b.ToString("X2"))),
				}
			);
		}

		virtual protected void SetStep(float step) {
			_step = step;
			UpdateSlider();
		}

		virtual protected void SetRange(float min, float max) {
			_min = min;
			_max = max;
			UpdateSlider();
		}

		virtual protected void SetValue(float value, bool notify = true) {
			_value = value;
			UpdateSlider();
			UpdateValue();
			if (notify)
				OnValueChanged(Value);
		}
	}
}
