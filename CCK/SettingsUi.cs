using System;
using System.Collections.Generic;
using Nox.CCK.Language;
using Nox.Settings;
using Nox.UI;
using Nox.UI.Declarative;
using Nox.UI.Declarative.Layouts;

namespace Nox.CCK.Settings {
	/// <summary>
	/// Building blocks shared by the declarative rows of the settings page: one row per entry, a group box
	/// holding them, and the language key every entry derives from its path.
	/// </summary>
	public static class SettingsUi {
		/// <summary>Language key of the label of an entry.</summary>
		public static string LabelKey(string[] path)
			=> path == null || path.Length == 0
				? null
				: $"settings.entry.{string.Join(".", path)}.label";

		/// <summary>Language key of the label of a group of entries.</summary>
		public static string GroupKey(string category, string group)
			=> $"settings.group.{category}.{group}.label";

		/// <summary>
		/// Text node showing a translated key. The key is resolved right away so the row also works for the
		/// language packs that pick a format from the arguments (the values of the range entries).
		/// </summary>
		public static UiNode Label(string key, string style, params string[] arguments)
			=> Ui.Text(
				string.IsNullOrEmpty(key) ? string.Empty : LanguageManager.Get(key, arguments),
				Ui.Props(("style", style))
			);

		/// <summary>
		/// One entry: its label, then the widgets that edit it. The label takes the free space so the
		/// widgets stay on the right, whatever their width.
		/// </summary>
		public static UiNode Row(string labelKey, params UiNode[] widgets)
			=> Row(labelKey, null, widgets);

		/// <summary>
		/// One entry, with a value shown between the label and the widgets.
		/// </summary>
		public static UiNode Row(string labelKey, string value, params UiNode[] widgets) {
			var children = new List<UiNode>(widgets.Length + 2);

			if (!string.IsNullOrEmpty(labelKey))
				children.Add(Ui.Text(
					LanguageManager.Get(labelKey),
					Ui.Props(("style", UiLayout.SETTING_LABEL_STYLE), ("width", "fill"))
				));

			if (!string.IsNullOrEmpty(value))
				children.Add(Ui.Text(
					value,
					Ui.Props(("style", UiLayout.SETTING_VALUE_STYLE), ("width", "auto"))
				));

			children.AddRange(widgets);

			return Ui.Row(
				Ui.Props(("style", UiLayout.SETTING_ROW_STYLE), ("width", "fill")),
				children.ToArray()
			);
		}

		/// <summary>
		/// One entry whose control fills the row, like <c>range.prefab</c>: the label keeps a fixed 256px
		/// column on the left (it grows with the text if longer) so every slider starts at the same x,
		/// and the widgets take the rest of the width.
		/// </summary>
		public static UiNode SliderRow(string labelKey, params UiNode[] widgets) {
			var children = new List<UiNode>(widgets.Length + 1);

			if (!string.IsNullOrEmpty(labelKey))
				children.Add(Ui.Text(
					LanguageManager.Get(labelKey),
					Ui.Props(
						("style", UiLayout.SETTING_LABEL_STYLE),
						("width", "auto"),
						("min-width", "@number/min-width-control")
					)
				));

			children.AddRange(widgets);

			return Ui.Row(
				Ui.Props(("style", UiLayout.SETTING_ROW_STYLE), ("width", "fill")),
				children.ToArray()
			);
		}

		/// <summary>A row that is only a text: an information entry, without any value.</summary>
		public static UiNode Info(string text)
			=> Ui.Row(
				Ui.Props(("style", UiLayout.SETTING_ROW_STYLE), ("width", "fill"), ("height", "auto")),
				Ui.Text(text, Ui.Props(("style", UiLayout.SETTING_LABEL_STYLE), ("width", "fill")))
			);

		/// <summary>
		/// Group box, built like the boxes of the home and search pages (<c>style/box</c>): the group title then
		/// the entries it holds, 16px apart (the box style brings the padding, the gap and the hover).
		/// </summary>
		public static UiNode Group(string titleKey, IList<UiNode> rows) {
			var children = new List<UiNode>(rows.Count + 1) {
				Ui.Text(
					titleKey == null ? string.Empty : LanguageManager.Get(titleKey),
					Ui.Props(("style", UiLayout.CAPTION_STYLE))
				)
			};
			children.AddRange(rows);

			return Ui.Column(
				Ui.Props(("style", UiLayout.BOX_STYLE), ("width", "fill"), ("height", "auto"), ("align", "top-left")),
				children.ToArray()
			);
		}

		/// <summary>Context handed to <see cref="IHandler.GetUi"/>, carrying the menu the page is shown in.</summary>
		public static Nox.Settings.IContext ToContext(IMenu menu)
			=> new Context().Set("menu", menu);

		/// <summary>Runs an action entry, but only while the page is shown in a menu.</summary>
		public static Action OnMenu(Nox.Settings.IContext context, Action<Nox.Settings.IContext> action)
			=> () => {
				if (context != null && context.Get<IMenu>("menu") != null)
					action(context);
			};
	}
}
