using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Kivo;

public sealed class RecipesViewModel : BaseViewModel
{
	private readonly IKivoStore store;
	private readonly IUserDialogService dialog;
	private string recipeName = string.Empty;
	private string ingredients = string.Empty;
	private string instructions = string.Empty;
	private string recipesCountLabel = string.Empty;

	public RecipesViewModel(IKivoStore store, IUserDialogService dialog)
	{
		this.store = store;
		this.dialog = dialog;
		AddRecipeCommand = new Command(AddRecipe);
		AddRecipeToShoppingListCommand = new Command<Recipe>(AddRecipeToShoppingList);
		EditRecipeCommand = new Command<Recipe>(async recipe => await RequestEditAsync(recipe));
		DeleteRecipeCommand = new Command<Recipe>(async recipe => await DeleteRecipeAsync(recipe));
		Refresh();
	}

	public ObservableCollection<Recipe> Recipes { get; } = new();

	public ICommand AddRecipeCommand { get; }
	public ICommand AddRecipeToShoppingListCommand { get; }
	public ICommand EditRecipeCommand { get; }
	public ICommand DeleteRecipeCommand { get; }
	public bool HasRecipes => Recipes.Count > 0;
	public bool IsRecipesEmpty => !HasRecipes;
	public string RecipesCountLabel
	{
		get => recipesCountLabel;
		private set => SetProperty(ref recipesCountLabel, value);
	}

	public string RecipeName { get => recipeName; set => SetProperty(ref recipeName, value); }
	public string Ingredients { get => ingredients; set => SetProperty(ref ingredients, value); }
	public string Instructions { get => instructions; set => SetProperty(ref instructions, value); }

	public void Refresh()
	{
		Recipes.Clear();
		foreach (Recipe recipe in store.GetRecipes())
		{
			Recipes.Add(recipe);
		}
		RecipesCountLabel = string.Format(
			System.Globalization.CultureInfo.CurrentCulture,
			T("Recipes_CountFormat"),
			Recipes.Count);
		OnPropertyChanged(nameof(HasRecipes));
		OnPropertyChanged(nameof(IsRecipesEmpty));
	}

	private void AddRecipe()
	{
		if (string.IsNullOrWhiteSpace(RecipeName))
		{
			return;
		}

		store.AddRecipe(RecipeName, Ingredients, Instructions);
		RecipeName = string.Empty;
		Ingredients = string.Empty;
		Instructions = string.Empty;
		Refresh();
	}

	private void AddRecipeToShoppingList(Recipe? recipe)
	{
		if (recipe is null)
		{
			return;
		}

		store.AddRecipeToShoppingList(recipe.Id);
	}

	public event Func<Recipe, Task>? EditRecipeRequested;

	private async Task RequestEditAsync(Recipe? recipe)
	{
		if (recipe is null)
		{
			return;
		}

		if (EditRecipeRequested is null)
		{
			await dialog.AlertAsync(T("Recipes_EditTitle"), T("Recipes_EditUnavailable"), T("Common_OK"));
			return;
		}

		await EditRecipeRequested(recipe);
	}

	private async Task DeleteRecipeAsync(Recipe? recipe)
	{
		if (recipe is null)
		{
			return;
		}

		bool confirm = await dialog.ConfirmAsync(
			T("Recipes_DeleteTitle"),
			string.Format(System.Globalization.CultureInfo.CurrentCulture, T("Recipes_DeleteConfirmFormat"), recipe.Name),
			T("Common_Delete"),
			T("Common_Cancel"));
		if (!confirm)
		{
			return;
		}

		store.DeleteRecipe(recipe.Id);
		Refresh();
	}

	private static string T(string key) => LocalizationResourceManager.Instance[key];
}
