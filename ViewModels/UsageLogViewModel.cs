using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Kivo;

public sealed class UsageLogViewModel : BaseViewModel
{
	private readonly IKivoStore store;
	private bool isChoicePopupVisible;
	private bool isItemPopupVisible;
	private bool isRecipeSearchPopupVisible;
	private bool isRecipeEditPopupVisible;
	private string recipeSearchText = string.Empty;
	private InventoryItem? selectedInventoryItem;
	private Recipe? selectedRecipe;
	private string usageAmount = string.Empty;
	private string usageNote = string.Empty;
	private string usageEntriesCountLabel = string.Empty;

	public UsageLogViewModel(IKivoStore store)
	{
		this.store = store;
		OpenChoicePopupCommand = new Command(() => IsChoicePopupVisible = true);
		OpenItemPopupCommand = new Command(OpenItemPopup);
		OpenRecipeSearchPopupCommand = new Command(OpenRecipeSearchPopup);
		ClosePopupsCommand = new Command(ClosePopups);
		LogQuickItemCommand = new Command<UsageQuickItem>(async item => await LogQuickItemAsync(item));
		LogCustomItemCommand = new Command(async () => await LogCustomItemAsync());
		OpenRecipeDraftCommand = new Command<Recipe>(OpenRecipeDraft);
		AddOneTimeIngredientCommand = new Command(AddOneTimeIngredient);
		LogRecipeDraftCommand = new Command(async () => await LogRecipeDraftAsync());
		Refresh();
	}

	public ObservableCollection<InventoryItem> InventoryItems { get; } = new();
	public ObservableCollection<UsageQuickItem> QuickItems { get; } = new();
	public ObservableCollection<UsageEntry> UsageEntries { get; } = new();
	public ObservableCollection<Recipe> Recipes { get; } = new();
	public ObservableCollection<Recipe> FilteredRecipes { get; } = new();
	public ObservableCollection<RecipeUseIngredientDraft> RecipeDraft { get; } = new();

	public ICommand OpenChoicePopupCommand { get; }
	public ICommand OpenItemPopupCommand { get; }
	public ICommand OpenRecipeSearchPopupCommand { get; }
	public ICommand ClosePopupsCommand { get; }
	public ICommand LogQuickItemCommand { get; }
	public ICommand LogCustomItemCommand { get; }
	public ICommand OpenRecipeDraftCommand { get; }
	public ICommand AddOneTimeIngredientCommand { get; }
	public ICommand LogRecipeDraftCommand { get; }

	public bool IsAnyPopupVisible => IsChoicePopupVisible || IsItemPopupVisible || IsRecipeSearchPopupVisible || IsRecipeEditPopupVisible;

	public string UsageEntriesCountLabel
	{
		get => usageEntriesCountLabel;
		private set => SetProperty(ref usageEntriesCountLabel, value);
	}

	public bool IsChoicePopupVisible
	{
		get => isChoicePopupVisible;
		set
		{
			if (SetProperty(ref isChoicePopupVisible, value))
			{
				OnPropertyChanged(nameof(IsAnyPopupVisible));
			}
		}
	}

	public bool IsItemPopupVisible
	{
		get => isItemPopupVisible;
		set
		{
			if (SetProperty(ref isItemPopupVisible, value))
			{
				OnPropertyChanged(nameof(IsAnyPopupVisible));
			}
		}
	}

	public bool IsRecipeSearchPopupVisible
	{
		get => isRecipeSearchPopupVisible;
		set
		{
			if (SetProperty(ref isRecipeSearchPopupVisible, value))
			{
				OnPropertyChanged(nameof(IsAnyPopupVisible));
			}
		}
	}

	public bool IsRecipeEditPopupVisible
	{
		get => isRecipeEditPopupVisible;
		set
		{
			if (SetProperty(ref isRecipeEditPopupVisible, value))
			{
				OnPropertyChanged(nameof(IsAnyPopupVisible));
			}
		}
	}

	public string RecipeSearchText
	{
		get => recipeSearchText;
		set
		{
			if (SetProperty(ref recipeSearchText, value))
			{
				RefreshFilteredRecipes();
			}
		}
	}

	public InventoryItem? SelectedInventoryItem
	{
		get => selectedInventoryItem;
		set => SetProperty(ref selectedInventoryItem, value);
	}

	public Recipe? SelectedRecipe
	{
		get => selectedRecipe;
		set => SetProperty(ref selectedRecipe, value);
	}

	public string UsageAmount { get => usageAmount; set => SetProperty(ref usageAmount, value); }
	public string UsageNote { get => usageNote; set => SetProperty(ref usageNote, value); }

	public void Refresh()
	{
		InventoryItems.Clear();
		QuickItems.Clear();
		foreach (InventoryItem item in store.GetInventoryItems())
		{
			InventoryItems.Add(item);
			QuickItems.Add(new UsageQuickItem { Item = item, Amount = store.GetSuggestedUsageAmount(item.Id) });
		}

		SelectedInventoryItem ??= InventoryItems.FirstOrDefault();

		UsageEntries.Clear();
		foreach (UsageEntry entry in store.GetUsageLog())
		{
			UsageEntries.Add(entry);
		}
		UsageEntriesCountLabel = string.Format(
			System.Globalization.CultureInfo.CurrentCulture,
			T("UsageLog_EntriesCountFormat"),
			UsageEntries.Count);

		Recipes.Clear();
		foreach (Recipe recipe in store.GetRecipes())
		{
			Recipes.Add(recipe);
		}
		RefreshFilteredRecipes();
	}

	private void OpenItemPopup()
	{
		ClosePopups();
		SelectedInventoryItem = InventoryItems.FirstOrDefault();
		IsItemPopupVisible = true;
	}

	private void OpenRecipeSearchPopup()
	{
		ClosePopups();
		RecipeSearchText = string.Empty;
		RefreshFilteredRecipes();
		IsRecipeSearchPopupVisible = true;
	}

	private async Task LogQuickItemAsync(UsageQuickItem? quickItem)
	{
		if (quickItem is null)
		{
			return;
		}

		store.LogUsage(quickItem.Item.Id, quickItem.Amount, T("UsageLog_QuickUseNote"));
		ClosePopups();
		Refresh();
	}

	private async Task LogCustomItemAsync()
	{
		if (SelectedInventoryItem is null || !TryReadDouble(UsageAmount, out double amount) || amount <= 0)
		{
			return;
		}

		store.LogUsage(SelectedInventoryItem.Id, amount, UsageNote);
		UsageAmount = string.Empty;
		UsageNote = string.Empty;
		ClosePopups();
		Refresh();
	}

	private void OpenRecipeDraft(Recipe? recipe)
	{
		if (recipe is null)
		{
			return;
		}

		SelectedRecipe = recipe;
		RecipeDraft.Clear();
		foreach (RecipeUseIngredient ingredient in store.GetRecipeUseIngredients(recipe.Id))
		{
			RecipeDraft.Add(new RecipeUseIngredientDraft
			{
				Included = ingredient.Included,
				ItemName = ingredient.ItemName,
				AmountText = ingredient.Amount > 0 ? FormatNumber(ingredient.Amount) : string.Empty,
				Unit = ingredient.Unit
			});
		}

		ClosePopups();
		IsRecipeEditPopupVisible = true;
	}

	private void AddOneTimeIngredient()
	{
		RecipeDraft.Add(new RecipeUseIngredientDraft
		{
			Included = true,
			AmountText = "1"
		});
	}

	private async Task LogRecipeDraftAsync()
	{
		if (SelectedRecipe is null)
		{
			return;
		}

		store.LogRecipeUsage(SelectedRecipe.Name, RecipeDraft.Select(draft => draft.ToIngredient()).ToList());
		ClosePopups();
		Refresh();
	}

	private void RefreshFilteredRecipes()
	{
		FilteredRecipes.Clear();
		string search = RecipeSearchText.Trim();
		foreach (Recipe recipe in Recipes.Where(recipe => search.Length == 0 || recipe.Name.Contains(search, StringComparison.OrdinalIgnoreCase)))
		{
			FilteredRecipes.Add(recipe);
		}
	}

	private void ClosePopups()
	{
		IsChoicePopupVisible = false;
		IsItemPopupVisible = false;
		IsRecipeSearchPopupVisible = false;
		IsRecipeEditPopupVisible = false;
	}

	private static bool TryReadDouble(string value, out double result)
	{
		return double.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out result);
	}

	private static string FormatNumber(double value)
	{
		return Math.Abs(value - Math.Round(value)) < 0.0001
			? ((long)Math.Round(value)).ToString(System.Globalization.CultureInfo.InvariantCulture)
			: value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
	}

	private static string T(string key) => LocalizationResourceManager.Instance[key];
}
