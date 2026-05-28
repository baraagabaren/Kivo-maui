using Microsoft.Maui.Storage; 

namespace Kivo.Pages;

public partial class LegalIntroPage : ContentPage
{
    public LegalIntroPage()
    {
        InitializeComponent();
    }

    private async void OnPrivacyClicked(object? sender, EventArgs e)
    {
        await Navigation.PushAsync(new PrivacyPolicyPage());
    }

    private async void OnTermsClicked(object? sender, EventArgs e)
    {
        await Navigation.PushAsync(new TermsPage());
    }

    private async void OnDisclaimerClicked(object? sender, EventArgs e)
    {
        await Navigation.PushAsync(new DisclaimerPage());
    }

    private async void OnPermissionsClicked(object? sender, EventArgs e)
    {
        await Navigation.PushAsync(new PermissionsPage());
    }

    private async void OnContactUsClicked(object? sender, EventArgs e)
    {
        await Navigation.PushAsync(new ContactUsPage());
    }

    private async void OnDeleteDataClicked(object? sender, EventArgs e)
    {
        await Navigation.PushAsync(new DeleteDataPage());
    }

    private async void OnAcceptClicked(object? sender, EventArgs e)
    {
        Preferences.Set("LegalIntroAccepted", true);
        if (Application.Current?.Windows.Count > 0)
        {
            Application.Current.Windows[0].Page = new NavigationPage(new AppTabs());
        }
        else
        {
            await Navigation.PopToRootAsync();
        }
    }
}
