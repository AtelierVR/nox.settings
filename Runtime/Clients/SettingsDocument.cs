using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Cysharp.Threading.Tasks;
using Nox.CCK.Language;
using Nox.CCK.Settings;
using Nox.Settings.Runtime;
using Nox.UI;
using Nox.UI.Declarative;
using Nox.UI.Declarative.Layouts;
using UnityEngine;

namespace Nox.Settings.Clients {
	/// <summary>
	/// Settings page of the declarative menu: the categories on the left, the entries of the selected one on
	/// the right.
	/// <para>
	/// Every entry draws itself through <see cref="IHandler.GetUi"/>, so a mod only has to register a handler to
	/// appear here; a handler without declarative content falls back to the prefab it ships. An entry may hold
	/// no value at all (a text, a tip): the page draws it like the others without ever reading or writing one.
	/// </para>
	/// </summary>
	public sealed class SettingsDocument : UiDocument {
		internal SettingsDocument(Nox.UI.Declarative.IContext context) : base(context) { }

		private sealed class Category {
			public string Id;
			public int    Order;

			public string Icon     => $"icons/{Id}.png";
			public string TitleKey => $"settings.page.{Id}.title";

			/// <summary>Label of the category in the navigation list (<c>settings.page.&lt;id&gt;.label</c>).</summary>
			public string LabelKey => $"settings.page.{Id}.label";
		}

		private sealed class Group {
			public string      Name;
			public int         Order;
			public IHandler[]  Handlers;
		}

		public static string GetStaticKey()
			=> "settings";

		internal static IDocument Create(Nox.UI.Declarative.IContext context)
			=> context?.Path == GetStaticKey()
				? new SettingsDocument(context).Build()
				: null;

		public override string Path
			=> GetStaticKey();

		public override string Title
			=> "dashboard.settings.title";

		private readonly Dictionary<string, Sprite> _icons    = new(StringComparer.Ordinal);
		private readonly HashSet<string>            _requested = new(StringComparer.Ordinal);
		private UI.Declarative.IContext _context;
		private string             _filter = string.Empty;
		private string             _category;
		private string             _layout;
		private bool               _subscribed;
		private bool               _disposed;

		public override UiNode Render(UI.Declarative.IContext context) {
			_context = context;
			Subscribe();

			var handlers   = Main.Handlers.Where(h => h != null && h.IsActive && MatchesFilter(h)).ToArray();
			var categories = Categories(handlers);
			var category   = ResolveCategory(categories);

			_layout = Layout();

			var title = category == null ? "@localizations/settings.no_settings.title" : "@localizations/" + category.TitleKey;
			var icon  = category == null ? null : IconOf(category.Id);

			return Ui.Row(
				Ui.Props(("gap", 32), ("width", "fill"), ("height", "fill")),
				Navigation(categories, category),
				UiLayout.Card(
					1f,
					UiLayout.Header(title, icon),
					UiLayout.Body(
						Ui.Column(
							Ui.Props(
								("width", "fill"),
								("height", "auto"),
								("gap", "@dimen/gap-lg"),
								("align", "top-left")
							),
							Groups(category, handlers)
						)
					)
				)
			);
		}

		/// <summary>
		/// What the page draws, minus the continuous values: the selected category, the filter and the ordered
		/// rows with their availability and their discrete state. A slider move leaves it untouched, so the page
		/// is not rebuilt for nothing, while a switch or a choice rebuilds the row it changes.
		/// </summary>
		private string Layout() {
			var builder = new StringBuilder(256)
				.Append(_category)
				.Append('|')
				.Append(_filter)
				.Append('|');

			foreach (var handler in Main.Handlers) {
				if (handler == null || !handler.IsActive || !MatchesFilter(handler))
					continue;

				var (category, group) = Split(handler);

				builder.Append(category)
					.Append('/')
					.Append(group)
					.Append('/')
					.Append(string.Join(".", handler.Path))
					.Append('/')
					.Append(handler.IsEditable ? '1' : '0')
					.Append('/')
					.Append(State(handler))
					.Append(';');
			}

			return builder.ToString();
		}

		/// <summary>
		/// The state a row draws besides its value. A slider is left out: it moves continuously and repaints
		/// itself, so the page must not be rebuilt while it is dragged.
		/// </summary>
		private static object State(IHandler handler) {
			if (!handler.HasValue || handler.Value is float)
				return null;

			return handler.Value;
		}

		/// <summary>
		/// Left rail of the page: the same box as the home and search panels, without a header, holding the
		/// search field then the category list. The entries are spaced out like the rows of a settings list.
		/// </summary>
		private UiNode Navigation(Category[] categories, Category selected) {
			var props = UiLayout.FluidSurface();
			props["width"]   = "@number/width-side-menu";
			props["height"]  = "fill";
			props["padding"] = 0;
			props["gap"]     = 0;
			props["align"]   = "top-left";

			return Ui.Column(
				props,
				FilterBar(),
				Ui.Scroll(
					Ui.Props(
						("vertical", true),
						("gap", 0),
						("width", "fill"),
						("height", "fill"),
						("padding", "@dimen/edge-rail"),
						("scrollbar", "@color/surface"),
						("gradient", "white")
					),
					Ui.Column(
						Ui.Props(
							("width", "fill"),
							("height", "auto"),
							("gap", "@dimen/gap-lg"),
							("align", "top-left")
						),
						NavigationItems(categories, selected)
					)
				)
			);
		}

		private UiNode FilterBar()
			=> Ui.Row(
				Ui.Props(("style", UiLayout.SEARCH_BAR_STYLE)),
				Ui.Element(
					"input",
					Ui.Props(
						("style", UiLayout.SEARCH_CONTROL_STYLE),
						("value", _filter),
						("placeholder", "@localizations/settings.search.placeholder"),
						("width", "fill"),
						("padding", "@dimen/edge-list"),
						("onChanged", new Action<string>(OnFilterChanged)),
						("onSubmit", new Action<string>(OnFilterSubmit))
					),
					null
				),
				Ui.Button(
					Ui.Props(
						("icon", "icons/search.png"),
						("onPress", new Action(OnFilterPressed)),
						("style", UiLayout.SEARCH_CONTROL_STYLE),
						("width", "@number/height-search"),
						("padding", 0)
					)
				)
			);

		private UiNode[] NavigationItems(Category[] categories, Category selected) {
			if (categories.Length == 0)
				return new[] {
					Ui.Text(
						"@localizations/settings.no_settings.label",
						Ui.Props(("style", UiLayout.CAPTION_STYLE))
					)
				};

			var nodes = new UiNode[categories.Length];

			for (var i = 0; i < categories.Length; i++) {
				var id = categories[i].Id;
				nodes[i] = UiLayout.SettingNav(
					LanguageManager.Get(categories[i].LabelKey),
					IconOf(id),
					() => Select(id),
					selected != null && selected.Id == id
				);
			}

			return nodes;
		}

		/// <summary>
		/// Icon of a category, loaded from the settings bundle: <c>icons/&lt;id&gt;.png</c> does not exist in the
		/// ui bundle, and a missing icon must not break the page, so the row is drawn without one until the
		/// sprite arrives and the page refreshes once.
		/// </summary>
		private Sprite IconOf(string id) {
			if (string.IsNullOrEmpty(id))
				return null;

			if (_icons.TryGetValue(id, out var sprite))
				return sprite;

			if (_requested.Add(id))
				LoadIcon(id).Forget();

			return null;
		}

		private async UniTaskVoid LoadIcon(string id) {
			Sprite sprite = null;

			try {
				sprite = await Client.GetAssetAsync<Sprite>("icons/" + id + ".png");
			} catch (Exception) {
				// No icon for that category: the entry keeps its label only.
			}

			if (_disposed || sprite == null)
				return;

			_icons[id] = sprite;

			Refresh();
		}

		private UiNode[] Groups(Category category, IHandler[] handlers) {
			if (category == null)
				return Array.Empty<UiNode>();

			var rows    = new List<UiNode>();
			var context = SettingsUi.ToContext(Menu());

			foreach (var group in GroupsOf(category, handlers)) {
				var entries = new List<UiNode>(group.Handlers.Length);

				foreach (var handler in group.Handlers) {
					var node = handler.GetUi(context);

					if (node == null)
						continue;

					// Stable identity across refreshes: a row is reused instead of rebuilt when its group
					// moves, and the whole page does not flicker when a value changes.
					if (node.Props != null)
						node.Props["key"] = "setting." + string.Join(".", handler.Path);

					entries.Add(node);
				}

				if (entries.Count == 0)
					continue;

				rows.Add(SettingsUi.Group(SettingsUi.GroupKey(category.Id, group.Name), entries));
			}

			if (rows.Count == 0)
				rows.Add(
					Ui.Text(
						"@localizations/settings.no_settings.label",
						Ui.Props(("style", UiLayout.CAPTION_STYLE))
					)
				);

			return rows.ToArray();
		}

		/// <summary>Handlers of the selected category, grouped and ordered the way the page lists them.</summary>
		private static IEnumerable<Group> GroupsOf(Category category, IHandler[] handlers)
			=> handlers
				.Where(h => Split(h).Category == category.Id)
				.GroupBy(h => Split(h).Group)
				.Select(g => {
					var ordered = g.OrderBy(h => h).ToArray();
					return new Group {
						Name     = g.Key,
						Order    = ordered.Length > 0 ? ordered[0].Order : int.MaxValue,
						Handlers = ordered
					};
				})
				.OrderBy(g => g.Order);

		/// <summary>
		/// Categories that hold at least one active handler matching the filter, ordered by the greatest
		/// <see cref="IHandler.Order"/> of their handlers (stable: categories sharing an order keep their
		/// registration order). A category without any visible setting never appears in the list.
		/// </summary>
		private Category[] Categories(IHandler[] handlers)
			=> handlers
				.Select(h => Split(h).Category)
				.Where(id => !string.IsNullOrEmpty(id))
				.Distinct()
				.Select(id => new Category {
					Id    = id,
					Order = handlers.Where(h => Split(h).Category == id).Max(h => h.Order)
				})
				.OrderBy(c => c.Order)
				.ToArray();

		private Category ResolveCategory(Category[] categories) {
			if (categories.Length == 0)
				return null;

			var requested = _context?.Get<string>("category");

			var current = categories.FirstOrDefault(c => c.Id == _category)
				?? categories.FirstOrDefault(c => c.Id == requested)
				?? categories[0];

			_category = current.Id;
			return current;
		}

		private IMenu Menu()
      		=> _context?.Tab?.Menu;

		/// <summary>
		/// Category and group of a handler, from its path. A two-segment path is <c>category.setting</c> and
		/// belongs to the <c>general</c> group; a three-segment path is <c>category.group.setting</c>.
		/// </summary>
		private static (string Category, string Group) Split(IHandler handler) {
			var path = handler?.Path ?? Array.Empty<string>();
			var category = path.Length > 0 ? path[0] : string.Empty;
			var group    = path.Length > 2 ? path[1] : "general";
			return (category, group);
		}

		/// <summary>
		/// Whether a handler matches the filter: its path or its label. A text or a tip has no label key of its
		/// own, so only its path can match it.
		/// </summary>
		private bool MatchesFilter(IHandler handler) {
			if (string.IsNullOrWhiteSpace(_filter))
				return true;

			var query = _filter.Trim();
			var path  = string.Join(".", handler.Path ?? Array.Empty<string>());

			if (Contains(path, query))
				return true;

			var labelKey = SettingsUi.LabelKey(handler.Path);

			if (string.IsNullOrEmpty(labelKey))
				return false;

			// Match the label in the current language and in the fallback language, so a setting can be
			// found by its name whatever the language the player is in.
			return Contains(LanguageManager.Get(labelKey), query)
				|| Contains(LanguageManager.Get(LanguageManager.FallbackLanguage, labelKey), query);
		}

		private static bool Contains(string value, string query)
			=> !string.IsNullOrEmpty(value) && value.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;

		private void OnFilterChanged(string query) {
			var value = query ?? string.Empty;

			if (value == _filter)
				return;

			_filter = value;
			RefreshIfLayoutChanged();
		}

		private void OnFilterSubmit(string query) {
			_filter = query ?? string.Empty;
			Refresh();
		}

		private void OnFilterPressed()
			=> Refresh();

		private void Select(string category) {
			if (_category == category)
				return;

			_category = category;
			Refresh();
		}

		private void Refresh() {
			if (_disposed)
				return;

			Invalidate();
		}

		/// <summary>
		/// Rebuilds the page only when the rows it would draw changed. A value notification is not a reason to
		/// rebuild: the entry already updated its own widgets through <see cref="IHandler.OnUpdated"/>, and a
		/// dragged slider notifies on every tick.
		/// </summary>
		private void RefreshIfLayoutChanged() {
			if (_disposed || Layout() == _layout)
				return;

			Refresh();
		}

		private void Subscribe() {
			if (_subscribed)
				return;

			_subscribed = true;
			Main.OnHandlerAdded.AddListener(OnHandlersChanged);
			Main.OnHandlerRemoved.AddListener(OnHandlersChanged);
			Main.OnHandlerUpdated.AddListener(OnHandlerUpdated);
			LanguageManager.OnLanguageChanged.AddListener(OnLanguageChanged);
		}

		private void OnHandlersChanged(IHandler handler)
			=> RefreshIfLayoutChanged();

		private void OnHandlerUpdated(IHandler handler)
			=> RefreshIfLayoutChanged();

		private void OnLanguageChanged(string language)
			=> Refresh();

		/// <summary>Stops following the settings and the language: called when the page is unregistered.</summary>
		public override void Dispose() {
			if (_disposed)
				return;

			_disposed = true;

			if (!_subscribed)
				return;

			_subscribed = false;
			Main.OnHandlerAdded.RemoveListener(OnHandlersChanged);
			Main.OnHandlerRemoved.RemoveListener(OnHandlersChanged);
			Main.OnHandlerUpdated.RemoveListener(OnHandlerUpdated);
			LanguageManager.OnLanguageChanged.RemoveListener(OnLanguageChanged);
			_context = null;
		}
	}
}
