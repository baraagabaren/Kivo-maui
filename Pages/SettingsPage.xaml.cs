using Microsoft.Extensions.DependencyInjection;

namespace Kivo.Pages;

public partial class SettingsPage : ContentPage
{
	private readonly SettingsViewModel viewModel;

	public SettingsPage()
	{
		InitializeComponent();
		viewModel = IPlatformApplication.Current!.Services.GetRequiredService<SettingsViewModel>();
		BindingContext = viewModel;
		ToolbarItems.Add(new ToolbarItem(LocalizationResourceManager.Instance["Settings_Close"], null, async () => await Navigation.PopModalAsync()));
		viewModel.LanguageApplied += OnLanguageApplied;
	}

	protected override void OnDisappearing()
	{
		base.OnDisappearing();
		viewModel.LanguageApplied -= OnLanguageApplied;
	}

	private void OnLanguageApplied(object? sender, EventArgs e)
	{
		// Recreate the root page so all pages refresh in the new language.
		Window? window = Application.Current?.Windows.FirstOrDefault();
		if (window is null)
		{
			return;
		}

		window.Page = new NavigationPage(new AppTabs());
		IPlatformApplication.Current?.Services.GetService<IAppLanguageService>()?.ApplyFlowDirection();
	}

	private async void OnPrivacyPolicyClicked(object? sender, EventArgs e)
	{
		await Navigation.PushModalAsync(new NavigationPage(new PrivacyPolicyPage()));
	}

	private async void OnTermsClicked(object? sender, EventArgs e)
	{
		await Navigation.PushModalAsync(new NavigationPage(new TermsPage()));
	}

	private async void OnDisclaimerClicked(object? sender, EventArgs e)
	{
		await Navigation.PushModalAsync(new NavigationPage(new DisclaimerPage()));
	}

	private async void OnPermissionsClicked(object? sender, EventArgs e)
	{
		await Navigation.PushModalAsync(new NavigationPage(new PermissionsPage()));
	}

	private async void OnContactUsClicked(object? sender, EventArgs e)
	{
		await Navigation.PushModalAsync(new NavigationPage(new ContactUsPage()));
	}

	private async void OnDeleteData(object? sender, EventArgs e)
	{
		await Navigation.PushModalAsync(new NavigationPage(new DeleteDataPage()));
	}

	protected override void OnAppearing()
	{
		base.OnAppearing();
		viewModel.Refresh();
	}
}
