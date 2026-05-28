using Kivo.Pages;
namespace Kivo;

public partial class AppTabs : TabbedPage
{
	public AppTabs()
	{
		InitializeComponent();
	}

	private async void OnSettingsClicked(object? sender, EventArgs e)
	{
		if (Navigation is not null)
		{
			await Navigation.PushModalAsync(new NavigationPage(new SettingsPage()));
		}
	}
}
