using Microsoft.Maui.Storage;
using Kivo.Pages;
using Microsoft.Extensions.DependencyInjection;


namespace Kivo;


public partial class App : Application
{
	public App()
	{
		InitializeComponent();
		int themeIndex = Preferences.Default.Get("app_theme_index", 0);
		UserAppTheme = themeIndex switch
		{
			1 => AppTheme.Light,
			2 => AppTheme.Dark,
			_ => AppTheme.Unspecified
		};
    }

	protected override Window CreateWindow(IActivationState? activationState)
	{
		// Show the legal intro the first time the user opens the app
		var accepted = Preferences.Get("LegalIntroAccepted", false);
		if (!accepted)
		{
			var window = new Window(new NavigationPage(new LegalIntroPage()));
			IPlatformApplication.Current?.Services.GetService<IAppLanguageService>()?.ApplyFlowDirection();
			return window;
		}

		{
			var window = new Window(new NavigationPage(new AppTabs()));
			IPlatformApplication.Current?.Services.GetService<IAppLanguageService>()?.ApplyFlowDirection();
			return window;
		}
	}
}
