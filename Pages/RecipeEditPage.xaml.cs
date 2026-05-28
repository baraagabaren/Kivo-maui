using Microsoft.Extensions.DependencyInjection;

namespace Kivo.Pages;

public partial class RecipeEditPage : ContentPage
{
	public RecipeEditPage(Recipe recipe)
	{
		InitializeComponent();
		IKivoStore store = IPlatformApplication.Current!.Services.GetRequiredService<IKivoStore>();
		IUserDialogService dialog = IPlatformApplication.Current!.Services.GetRequiredService<IUserDialogService>();
		RecipeEditViewModel viewModel = new(store, dialog, recipe);
		viewModel.CloseRequested += async () =>
		{
			if (Navigation.ModalStack.Count > 0)
			{
				await Navigation.PopModalAsync();
			}
			else
			{
				await Navigation.PopAsync();
			}
		};
		BindingContext = viewModel;
	}
}

