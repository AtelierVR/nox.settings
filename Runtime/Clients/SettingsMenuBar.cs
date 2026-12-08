using Nox.UI.Declarative;
using Nox.UI.Declarative.Layouts;
using UiContext = Nox.UI.Declarative.IContext;

namespace Nox.Settings.Clients {
	/// <summary>
	/// Entry of the menu bar of the settings: it only renders the icon the bar shows, the page itself is
	/// <see cref="SettingsDocument"/>.
	/// </summary>
	internal sealed class SettingsMenuBar : UiPartDocument {
		private SettingsMenuBar(UiContext context) : base(context) { }

		internal static IDocument Create(UiContext context)
			=> context != null
			? new SettingsMenuBar(context).Build()
			: null;

		public override string Path
			=> SettingsDocument.GetStaticKey();

		public override string Title
			=> "dashboard.settings.title";

		public override void OnClick(UiContext context)
			=> context?.Tab?.Navigate(SettingsDocument.GetStaticKey());

		public override bool Active
			=> Context?.Tab?.Document?.Path == SettingsDocument.GetStaticKey();
		public override UiNode Render(UiContext context)
			=> UiLayout.NavIcon("icons/settings.png");
	}
}
