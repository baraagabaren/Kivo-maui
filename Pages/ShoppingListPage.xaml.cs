using Microsoft.Extensions.DependencyInjection;

namespace Kivo;

public partial class ShoppingListPage : ContentPage
{
	private readonly ShoppingListViewModel viewModel;

	public ShoppingListPage()
	{
		InitializeComponent();
		viewModel = IPlatformApplication.Current!.Services.GetRequiredService<ShoppingListViewModel>();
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

