using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Nox.UI;
using Nox.UI.Declarative;
using UnityEngine;

namespace Nox.Settings {
	/// <summary>
	/// Interface for settings handlers,
	/// which can be used to create UI elements
	/// and handle user interactions.
	/// </summary>
	public interface IHandler : IComparable<IHandler> {
		/// <summary>
		/// Path of the handler in the settings hierarchy.
		/// </summary>
		public string[] Path { get; }

		/// <summary>
		/// Get the value of the handler.
		/// </summary>
		public object Value { get; }

		/// <summary>
		/// Whether the handler exposes a value. An information row (a text, a tip) has none: the page never
		/// reads, displays or stores a value for it, and such a handler is only ever drawn.
		/// </summary>
		public bool HasValue => Value != null;

		/// <summary>
		/// Whether the handler is active.
		/// </summary>
		public bool IsActive { get; }

		/// <summary>
		/// Whether the handler can be edited. An active handler that is not editable stays visible but
		/// is shown disabled, which is how a feature that is currently unavailable is presented
		/// (missing headset, system not running...) instead of vanishing from the page.
		/// </summary>
		public bool IsEditable => true;

		/// <summary>
		/// Order of the handler for sorting.
		/// </summary>
		public int Order { get; }

		/// <summary>
		/// Check if the handler can be triggered by a command.
		/// </summary>
		public bool IsTriggerable => false;

		/// <summary>
		/// Applies a value coming from outside the UI (terminal, config...), so the change takes effect
		/// instead of only being stored. Returns false when the handler cannot take a value that way.
		/// </summary>
		public bool Apply(object value) => false;

		/// <summary>
		/// Adds elements to a handler that holds <b>several values at once</b>, so the rest of its value is
		/// kept. Returns false when the handler holds a single value.
		/// </summary>
		/// <param name="value">Elements to add, space separated.</param>
		public bool Add(object value) => false;

		/// <summary>
		/// Removes elements from a handler that holds <b>several values at once</b>, leaving the other ones
		/// untouched. Returns false when the handler holds a single value.
		/// </summary>
		/// <param name="value">Elements to remove, space separated.</param>
		public bool Remove(object value) => false;

		/// <summary>
		/// Values this handler accepts, for completion (<c>settings set &lt;path&gt; ...</c>). Empty when the value
		/// is free (a range, a text): there is nothing to enumerate.
		/// </summary>
		public string[] Suggestions => Array.Empty<string>();

		/// <summary>
		/// Handle a click event on the handler.
		/// </summary>
		public void OnClick(IContext context) { }

		/// <summary>
		/// Get the content of the handler as a GameObject.
		/// </summary>
		public GameObject GetContent(RectTransform transform, IMenu menu);

		/// <summary>
		/// Content of the handler as a declarative node, drawn by the settings page.
		/// <para>
		/// Returns <c>null</c> when the handler has no declarative content: the page then falls back to
		/// <see cref="GetContent"/> (a handler that only ships a prefab).
		/// </para>
		/// <para>
		/// The node is rebuilt on every refresh of the page, so it reads the current value. It may hold no
		/// value at all: see <see cref="HasValue"/>.
		/// </para>
		/// </summary>
		/// <param name="context">Context of the page, holding the menu it is displayed in.</param>
		public UiNode GetUi(IContext context) => null;

		/// <summary>
		/// Get the content of the handler as a GameObject asynchronously.
		/// </summary>
		/// <param name="transform"></param>
		/// <param name="menu"></param>
		/// <param name="cancellationToken"></param>
		public UniTask<GameObject> GetContentAsync(RectTransform transform, IMenu menu, CancellationToken cancellationToken = default);

		/// <summary>
		/// Handle updates to the handler.
		/// </summary>
		public void OnUpdated(IHandler handler);
	}
}
