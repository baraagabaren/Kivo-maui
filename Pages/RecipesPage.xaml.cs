using Microsoft.Extensions.DependencyInjection;
using Kivo.Pages;

namespace Kivo;

public partial class RecipesPage : ContentPage
{
	private readonly RecipesViewModel viewModel;

	public RecipesPage()
	{
		InitializeComponent();
		viewModel = IPlatformApplication.Current!.Services.GetRequiredService<RecipesViewModel>();
		viewModel.EditRecipeRequested += async recipe =>
		{
			await Navigation.PushModalAsync(new NavigationPage(new RecipeEditPage(recipe)));
			viewModel.Refresh();
		};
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

