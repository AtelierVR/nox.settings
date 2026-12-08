using System;
using Cysharp.Threading.Tasks;
using Nox.CCK.Mods.Cores;
using Nox.CCK.Mods.Events;
using Nox.CCK.Mods.Initializers;
using Nox.CCK.Utils;
using Nox.Settings.Runtime;
using Nox.UI;
using Nox.UI.Declarative;

namespace Nox.Settings.Clients {
	public class Client : IClientModInitializer {
		internal static IUiAPI UiAPI
			=> Main.Instance.CoreAPI.ModAPI
				.GetMod("ui")
				.GetInstance<IUiAPI>();

		public static UniTask<T> GetAssetAsync<T>(ResourceIdentifier path) where T : UnityEngine.Object
			=> Main.Instance.CoreAPI.AssetAPI.GetAssetAsync<T>(path);

		public static T GetAsset<T>(ResourceIdentifier path) where T : UnityEngine.Object
			=> Main.Instance.CoreAPI.AssetAPI.GetAsset<T>(path);

		private EventSubscription[] _events = Array.Empty<EventSubscription>();
		private uint[] _documents = Array.Empty<uint>();

		internal static Client           Instance;
		internal        IClientModCoreAPI CoreAPI;

		public void OnInitializeClient(IClientModCoreAPI api) {
			Instance = this;
			CoreAPI  = api;

			if (UiAPI != null) {
				_documents = new[] {
					UiAPI.Documents.Register(new DocumentGenerator(SettingsDocument.Create)),
					UiAPI.Documents.Register(new PartGenerator(
						SettingsMenuBar.Create,
						compare: document => 1000,
						compatible: part => part.Key == MenuPart.Main
					))
				};
			}
		}

		public void OnDisposeClient() {
			foreach (var document in _documents)
				UiAPI?.Documents?.Unregister(document);

			_documents = Array.Empty<uint>();

			foreach (var e in _events)
				CoreAPI.EventAPI.Unsubscribe(e);

			_events  = Array.Empty<EventSubscription>();
			CoreAPI  = null;
			Instance = null;
		}
	}
}
