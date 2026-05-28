using System.Windows.Input;

namespace Kivo;

public sealed class RecipeEditViewModel : BaseViewModel
{
	private readonly IKivoStore store;
	private readonly IUserDialogService dialog;
	private readonly long recipeId;
	private string name = string.Empty;
	private string ingredients = string.Empty;
	private string instructions = string.Empty;

	public RecipeEditViewModel(IKivoStore store, IUserDialogService dialog, Recipe recipe)
	{
		this.store = store;
		this.dialog = dialog;
		recipeId = recipe.Id;
		name = recipe.Name;
		ingredients = recipe.Ingredients;
		instructions = recipe.Instructions;

		SaveCommand = new Command(async () => await SaveAsync());
		DeleteCommand = new Command(async () => await DeleteAsync());
	}

	public event Func<Task>? CloseRequested;

	public ICommand SaveCommand { get; }
	public ICommand DeleteCommand { get; }

	public string Name { get => name; set => SetProperty(ref name, value); }
	public string Ingredients { get => ingredients; set => SetProperty(ref ingredients, value); }
	public string Instructions { get => instructions; set => SetProperty(ref instructions, value); }

	private async Task SaveAsync()
	{
		if (string.IsNullOrWhiteSpace(Name))
		{
			await dialog.AlertAsync(T("RecipeEdit_NameTitle"), T("RecipeEdit_NameRequired"), T("Common_OK"));
			return;
		}

		store.UpdateRecipe(recipeId, Name, Ingredients, Instructions);
		if (CloseRequested is not null)
		{
			await CloseRequested();
		}
	}

	private async Task DeleteAsync()
	{
		bool confirm = await dialog.ConfirmAsync(
			T("Recipes_DeleteTitle"),
			string.Format(System.Globalization.CultureInfo.CurrentCulture, T("Recipes_DeleteConfirmFormat"), Name),
			T("Common_Delete"),
			T("Common_Cancel"));
		if (!confirm)
		{
			return;
		}

		store.DeleteRecipe(recipeId);
		if (CloseRequested is not null)
		{
			await CloseRequested();
		}
	}

	private static string T(string key) => LocalizationResourceManager.Instance[key];
}
