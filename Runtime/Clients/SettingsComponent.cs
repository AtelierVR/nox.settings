using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using Nox.CCK.Language;
using Nox.CCK.Theme;
using Nox.CCK.Utils;
using Nox.Settings.Runtime;
using Nox.UI.Keyboards;
using UnityEngine;
using UnityEngine.UI;

namespace Nox.Settings.Clients {
	public class SettingsComponent : MonoBehaviour, IKeyboardSuggestions {
		public Image labelIcon;
		public RectTransform content;
		public GameObject header;
		public TextLanguage title;
		private CancellationTokenSource _token;
		public RectTransform navigation;
		public GameObject leftContainer;
		public TMPro.TMP_InputField searchField;
		public Button searchButton;
		public Image searchImage;
		private CancellationTokenSource _searchToken;

		public SettingsPage Page;

		private readonly Dictionary<IHandler, GameObject> _handlerBoxes = new();
		private readonly Dictionary<GameObject, IHandler[]> _groupBoxes = new();
		private readonly Dictionary<string, GameObject> _navigationButtons = new();

		public static (GameObject, SettingsComponent) Generate(SettingsPage settingsPage, RectTransform parent) {
			var iconAsset = Client.GetAsset<GameObject>("ui:prefabs/header_icon.prefab");
			var labelAsset = Client.GetAsset<GameObject>("ui:prefabs/header_label.prefab");
			var withTitleAsset = Client.GetAsset<GameObject>("ui:prefabs/with_title.prefab");
			var listAsset = Client.GetAsset<GameObject>("ui:prefabs/list.prefab");
			var scrollAsset = Client.GetAsset<GameObject>("ui:prefabs/scroll.prefab");
			var containerAsset = Client.GetAsset<GameObject>("ui:prefabs/container.prefab");

			var content = Instantiate(Client.GetAsset<GameObject>("ui:prefabs/split.prefab"), parent);

			var component = content.AddComponent<SettingsComponent>();
			component.Page = settingsPage;
			content.name = $"[{settingsPage.GetKey()}_{content.GetId()}]";

			var splitContent = Reference.GetComponent<RectTransform>("content", content);

			// left container
			component.leftContainer = Instantiate(containerAsset, splitContent);

			var withSearch = Instantiate(
				Client.GetAsset<GameObject>("ui:prefabs/with_search.prefab"),
				Reference.GetComponent<RectTransform>("content", component.leftContainer)
			);
			var searchHeader = Reference.GetReference("header", withSearch);
			component.searchField = Reference.GetComponent<TMPro.TMP_InputField>("input", searchHeader);
			component.searchButton = Reference.GetComponent<Button>("submit", searchHeader);
			component.searchImage = component.searchButton
				? Reference.GetComponent<Image>("image", component.searchButton.gameObject)
				: null;

			if (component.searchImage)
				component.searchImage.sprite = Client.GetAsset<Sprite>("ui:icons/search.png");
			if (component.searchField) {
				component.searchField.gameObject
					.GetOrAddComponent<Nox.UI.Keyboards.KeyboardSuggestionSource>()
					.Source = component;

				component.searchField.onSubmit.AddListener(component.OnSearchSubmit);
				component.searchField.onValueChanged.AddListener(component.OnSearchChanged);
				var placeholder = component.searchField.placeholder
					? component.searchField.placeholder.GetComponent<TextLanguage>()
					: null;
				placeholder?.UpdateText("settings.search.placeholder");
				var inputImageContainer = Reference.GetReference(
					"image_container",
					component.searchField.gameObject
				);
				inputImageContainer?.SetActive(false);
			}
			component.searchButton?.onClick.AddListener(component.OnSearchButton);

			var navigation = Instantiate(
				scrollAsset,
				Reference.GetComponent<RectTransform>("content", withSearch)
			);

			component.navigation = Reference.GetComponent<RectTransform>(
				"content", Instantiate(
					listAsset,
					Reference.GetComponent<RectTransform>("content", navigation)
				)
			);

			// container
			var container = Instantiate(Client.GetAsset<GameObject>("ui:prefabs/container_full.prefab"), splitContent);
			var withTitle = Instantiate(withTitleAsset, Reference.GetComponent<RectTransform>("content", container));

			component.header = Reference.GetReference("header", withTitle);
			var icon = Instantiate(iconAsset, Reference.GetComponent<RectTransform>("before", component.header));
			var title = Instantiate(labelAsset, Reference.GetComponent<RectTransform>("content", component.header));

			component.labelIcon = Reference.GetComponent<Image>("image", icon);
			component.title = Reference.GetComponent<TextLanguage>("text", title);
			component.labelIcon.sprite = Client.GetAsset<Sprite>("ui:icons/globe.png");

			var contentDash = Reference.GetComponent<RectTransform>("content", withTitle);
			// setup scroll + list
			var scroll = Instantiate(scrollAsset, contentDash);
			var list = Instantiate(listAsset, Reference.GetComponent<RectTransform>("content", scroll));
			component.content = Reference.GetComponent<RectTransform>("content", list);


			return (content, component);
		}


		public void UpdateTitles() {
			var settings = Page.GetCategory();
			if (settings == null) {
				title.UpdateText("settings.no_settings.title");
				return;
			}

			title.UpdateText(settings.GetTitle());
		}

		public async UniTask UpdateIcon() {
			var settings = Page.GetCategory();

			var sprite = settings != null
				? await settings.GetIcon()
				: null;

			labelIcon.sprite = sprite
				?? await Client.GetAssetAsync<Sprite>("ui:icons/settings.png");
		}

		public async UniTask UpdateNavigation() {
			var btn = await Client.GetAssetAsync<GameObject>("ui:prefabs/btn_icon.prefab");

			var pages = Page.GetCategories();
			var ids = new HashSet<string>(pages.Select(p => p.GetId()));

			// Keep the buttons that are still needed: only the ones that must go are
			// removed, so a kept page does not reload its icon.
			foreach (var child in navigation.gameObject.GetChilds()) {
				if (child == null)
					continue;

				string id = null;
				foreach (var pair in _navigationButtons)
					if (pair.Value == child) {
						id = pair.Key;
						break;
					}

				// Still wanted and still tracked: keep it as is.
				if (id != null && ids.Contains(id))
					continue;

				if (id != null)
					_navigationButtons.Remove(id);

				// Destroy is deferred to the end of the frame: an active child would still
				// count in the layout, leaving the scroll content sized for the old list.
				child.SetActive(false);
				child.Destroy();
			}

			// Forget the buttons that were destroyed elsewhere (whole page rebuild).
			foreach (var id in _navigationButtons.Keys.ToArray())
				if (!_navigationButtons[id])
					_navigationButtons.Remove(id);

			for (var i = 0; i < pages.Length; i++) {
				var id = pages[i].GetId();

				if (!_navigationButtons.TryGetValue(id, out var o) || !o) {
					o = Instantiate(btn, navigation);
					_navigationButtons[id] = o;
					UpdateIcon(pages[i], o).Forget();
					var text = Reference.GetComponent<TextLanguage>("text", o);
					text.UpdateText(pages[i].GetLabel());

					var button = o.GetComponent<Button>();
					button.onClick.AddListener(() => OnChangePage(id));

					o.name = $"{id}_{o.GetId()}";
					o.SetActive(true);
				}

				o.transform.SetSiblingIndex(i);
			}

			if (navigation)
				ThemeManager.Apply(navigation.gameObject);

			UpdateLayout.UpdateImmediate(leftContainer);
		}

		private static async UniTask UpdateIcon(CategoryDetails category, GameObject o) {
			var image = Reference.GetComponent<Image>("image", o);
			var imageContainer = Reference.GetComponent<RectTransform>("image_container", o);
			if (!image.sprite)
				imageContainer.gameObject.SetActive(false);
			var icon = await category.GetIcon();
			if (icon) {
				image.sprite = icon;
				imageContainer.gameObject.SetActive(true);
			} else imageContainer.gameObject.SetActive(false);

			UpdateLayout.UpdateImmediate(o);
		}

		/// <summary>
		/// A value changed: only the rows whose <see cref="IHandler.IsActive"/> depends on it are shown or
		/// hidden, and the page is laid out again only when one of them actually changed. Sliding a value used
		/// to rebuild the whole page on every tick, which cost several milliseconds per frame.
		/// </summary>
		private void OnHandlerValueChanged(IHandler _) {
			var changed = false;

			foreach (var (h, go) in _handlerBoxes)
				if (go && go.activeSelf != h.IsActive) {
					go.SetActive(h.IsActive);
					changed = true;
				}

			foreach (var (groupBox, handlers) in _groupBoxes)
				if (groupBox) {
					var active = handlers.Any(h => h.IsActive);
					if (groupBox.activeSelf == active)
						continue;
					groupBox.SetActive(active);
					changed = true;
				}

			if (changed)
				UpdateLayout.UpdateImmediate(content);
		}

		private void OnDestroy() {
			Main.OnHandlerUpdated.RemoveListener(OnHandlerValueChanged);
			_token?.Cancel();
			_token?.Dispose();
			_token = null;
			_searchToken?.Cancel();
			_searchToken?.Dispose();
			_searchToken = null;
			searchField?.onSubmit.RemoveListener(OnSearchSubmit);
			searchField?.onValueChanged.RemoveListener(OnSearchChanged);
			searchButton?.onClick.RemoveListener(OnSearchButton);
		}

		/// <summary>Applied when the search field is submitted (Enter or the search button).</summary>
		public void OnSearchSubmit(string query)
			=> ApplyFilter(query);

		/// <summary>Applied when the search button is clicked.</summary>
		public void OnSearchButton()
			=> ApplyFilter(searchField ? searchField.text : null);

		private void OnSearchChanged(string query) {
			if (Page == null)
				return;
			_searchToken?.Cancel();
			_searchToken?.Dispose();
			_searchToken = new CancellationTokenSource();
			DebounceFilter(query, _searchToken.Token).Forget();
		}

		private async UniTaskVoid DebounceFilter(string query, CancellationToken token) {
			var cancelled = await UniTask.Delay(200, ignoreTimeScale: true, cancellationToken: token)
				.SuppressCancellationThrow();
			if (cancelled || Page == null)
				return;
			ApplyFilter(query);
		}

		private void ApplyFilter(string query) {
			if (Page == null)
				return;
			query = (query ?? string.Empty).Trim();
			if (Page.Filter == query)
				return;
			Page.Filter = query;
			ApplyFilterAsync().Forget();
		}

		/// <summary>
		/// Rebuilds the settings after a search, then forces the layout of the page,
		/// its page list and its content page once the async rebuilds have settled.
		/// </summary>
		private async UniTaskVoid ApplyFilterAsync() {
			await Page.RefreshAsync();
			if (!this)
				return;
			UpdateLayout.UpdateImmediate(gameObject);
			if (leftContainer)
				UpdateLayout.UpdateImmediate(leftContainer);
			if (content)
				UpdateLayout.UpdateImmediate(content);
		}

		internal async UniTask UpdateContent() {
			_token?.Cancel();
			_token?.Dispose();
			_token = new CancellationTokenSource();
			var token = _token.Token;

			if (!content) return;

			var box = Client.GetAsset<GameObject>("ui:prefabs/box.prefab");
			var list = Client.GetAsset<GameObject>("ui:prefabs/list.prefab");

			Main.OnHandlerUpdated.RemoveListener(OnHandlerValueChanged);
			_handlerBoxes.Clear();
			_groupBoxes.Clear();

			foreach (var child in content.gameObject.GetChilds()) {
				child.SetActive(false);
				child.Destroy();
			}

			var details = Page.GetCategory();
			if (details == null) {
				Debug.LogWarning("No category selected.");
				return;
			}

			var groups = Page.GetGroups(details.GetId());

			foreach (var group in groups) {
				token.ThrowIfCancellationRequested();

				var groupBox = await box.InstantiateAsync(content, cancellationToken: token);
				if (!groupBox) continue;
				groupBox.transform.localPosition = Vector3.zero;
				groupBox.transform.localRotation = Quaternion.identity;
				groupBox.transform.localScale = Vector3.one;

				var cont = Reference.GetComponent<RectTransform>("content", groupBox);
				var text = Reference.GetComponent<TextLanguage>("text", groupBox);
				text.UpdateText(group.GetLabel());
				var listBox = await list.InstantiateAsync(cont, cancellationToken: token);
				if (!listBox) continue;
				listBox.transform.localPosition = Vector3.zero;
				listBox.transform.localRotation = Quaternion.identity;
				listBox.transform.localScale = Vector3.one;

				cont = Reference.GetComponent<RectTransform>("content", listBox);
				var menu = Page.GetMenu();
				var built = 0;
				foreach (var handler in group.Handlers) {
					token.ThrowIfCancellationRequested();

					if (++built % 4 == 0)
						await UniTask.Yield(token);

					var handlerBox = await handler.GetContentAsync(cont, menu, token)
						?? handler.GetContent(cont, menu);
					token.ThrowIfCancellationRequested();
					if (!handlerBox) {
						Debug.LogWarning($"Handler {handler.ToID()} does not have content.");
						continue;
					}

					handlerBox.name = $"{handler.Path.LastOrDefault()}_{handlerBox.GetId()}";
					_handlerBoxes[handler] = handlerBox;
					handlerBox.SetActive(handler.IsActive);
					handlerBox.transform.localPosition = Vector3.zero;
					handlerBox.transform.localRotation = Quaternion.identity;
					handlerBox.transform.localScale = Vector3.one;
				}

				token.ThrowIfCancellationRequested();
				_groupBoxes[groupBox] = group.Handlers;
				groupBox.SetActive(group.Handlers.Any(h => h.IsActive));
			}

			token.ThrowIfCancellationRequested();
			// Every group box, list and row was built asynchronously, after the page was painted: the theme is
			// applied to the whole content once it is complete.
			ThemeManager.Apply(content.gameObject);
			UpdateLayout.UpdateImmediate(content);
			Main.OnHandlerUpdated.AddListener(OnHandlerValueChanged);
		}


		private void OnChangePage(string page)
			=> Page.SetCurrent(page);

		private readonly List<string> _suggestions = new();

		/// <summary>
		/// Words the search field offers above the keyboard: the titles of the settings of the page, so a value
		/// is reached by typing a few letters instead of the whole name.
		/// <para>
		/// The words are read on every call. They were collected once and kept, but the page is built
		/// asynchronously: the first call could come before any setting existed, and the list then stayed empty
		/// for the whole session.
		/// </para>
		/// </summary>
		IReadOnlyList<string> Nox.UI.Keyboards.IKeyboardSuggestions.Suggest(string word, string text, int count) {
			_suggestions.Clear();

			if (count <= 0 || string.IsNullOrEmpty(word))
				return _suggestions;

			foreach (var handler in _handlerBoxes.Keys) {
				if (_suggestions.Count >= count)
					break;

				var label = LabelOf(handler);

				if (string.IsNullOrEmpty(label) || _suggestions.Contains(label))
					continue;

				if (label.IndexOf(word, System.StringComparison.OrdinalIgnoreCase) < 0)
					continue;

				_suggestions.Add(label);
			}

			return _suggestions;
		}

		/// <summary>
		/// Title of a setting. The last segment of its path names it as well when the page has no translation
		/// for it, so a setting is still suggested instead of silently missing from the list.
		/// </summary>
		private static string LabelOf(IHandler handler) {
			if (handler?.Path == null || handler.Path.Length == 0)
				return null;

			var key   = "settings.entry." + string.Join(".", handler.Path) + ".label";
			var value = LanguageManager.Get(key);

			return string.IsNullOrWhiteSpace(value) || value == key
				? handler.Path[handler.Path.Length - 1]
				: value;
		}
	}
}
