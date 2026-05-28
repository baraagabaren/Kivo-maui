using Microsoft.Extensions.DependencyInjection;

namespace Kivo;

public partial class UsageLogPage : ContentPage
{
	private readonly UsageLogViewModel viewModel;

	public UsageLogPage()
	{
		InitializeComponent();
		viewModel = IPlatformApplication.Current!.Services.GetRequiredService<UsageLogViewModel>();
		BindingContext = viewModel;
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		viewModel.Refresh();
		Opacity = 0;
		await this.FadeToAsync(1, 140, Easing.CubicOut);
	}
}

