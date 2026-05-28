using Microsoft.Extensions.DependencyInjection;

namespace Kivo;

public partial class StatisticsPage : ContentPage
{
	private readonly StatisticsViewModel viewModel;

	public StatisticsPage()
	{
		InitializeComponent();
		viewModel = IPlatformApplication.Current!.Services.GetRequiredService<StatisticsViewModel>();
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
