using Microsoft.Extensions.DependencyInjection;

namespace Kivo;

public partial class InventoryPage : ContentPage
{
	private readonly InventoryViewModel viewModel;

	public InventoryPage()
	{
		InitializeComponent();
		viewModel = IPlatformApplication.Current!.Services.GetRequiredService<InventoryViewModel>();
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

