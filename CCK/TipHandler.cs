using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Nox.CCK.Language;
using Nox.Settings;
using Nox.UI;
using Nox.UI.Declarative;
using UnityEngine;

namespace Nox.CCK.Settings {
	/// <summary>
	/// Information entry drawn as a notification: a title, a body and an icon on the tip surface, the shape
	/// the rest of the CCK uses to explain or warn.
	/// <para>
	/// It holds <b>no value</b> (see <see cref="IHandler.HasValue"/>) and cannot be interacted with: it exists to
	/// say something in the middle of the settings, like a note about the entry below it. A derived handler
	/// declares its path and refreshes its text with <see cref="SetText"/>.
	/// </para>
	/// </summary>
	public class TipHandler : IHandler {
		private string[] _path;
		private string[] _arguments = Array.Empty<string>();
		private string _textKey;
		private string _titleKey;
		private string _icon;
		private int _order;

		public TipHandler() {
		}

		public TipHandler(string[] path, string textKey, params string[] arguments) {
			_path      = path;
			_textKey   = textKey;
			_arguments = arguments ?? Array.Empty<string>();
		}

		public virtual string[] Path
			=> _path ??= new[] { "info" };

		/// <summary>A tip carries no value: it is only ever drawn.</summary>
		public virtual object Value
			=> null;

		public virtual bool IsActive
			=> true;

		public virtual bool IsEditable
			=> false;

		public virtual bool IsTriggerable
			=> false;

		public virtual int Order
			=> _order;

		public virtual void OnUpdated(IHandler handler) {
		}

		public virtual int CompareTo(IHandler other)
			=> Order.CompareTo(other.Order);

		/// <summary>Sets the text of the tip, applied the next time the page is drawn.</summary>
		/// <param name="textKey">Language key of the body.</param>
		/// <param name="arguments">Arguments of the body.</param>
		protected void SetText(string textKey, params string[] arguments) {
			_textKey   = textKey;
			_arguments = arguments ?? Array.Empty<string>();
		}

		/// <summary>Sets the title shown above the body.</summary>
		/// <param name="titleKey">Language key of the title, or <c>null</c> for a tip without title.</param>
		protected void SetTitleKey(string titleKey)
			=> _titleKey = titleKey;

		/// <summary>Sets the icon shown in the header of the tip.</summary>
		/// <param name="icon">Path of the icon, or <c>null</c> for a tip without icon.</param>
		protected void SetIcon(string icon)
			=> _icon = icon;

		/// <summary>Sets the order of the tip among the entries of its group.</summary>
		protected void SetOrder(int order)
			=> _order = order;

		/// <summary>Declarative content of the tip: a notification block, without any value.</summary>
		public virtual UiNode GetUi(Nox.Settings.IContext context)
			=> Ui.Tip(
				_textKey == null ? null : LanguageManager.Get(_textKey, _arguments),
				_titleKey == null ? null : LanguageManager.Get(_titleKey),
				_icon
			);

		/// <summary>A tip has no prefab: the declarative page is the only way it is drawn.</summary>
		public virtual GameObject GetContent(RectTransform transform, IMenu menu)
			=> null;

		public virtual UniTask<GameObject> GetContentAsync(RectTransform transform, IMenu menu, CancellationToken cancellationToken = default) {
			cancellationToken.ThrowIfCancellationRequested();
			return UniTask.FromResult(GetContent(transform, menu));
		}
	}
}
