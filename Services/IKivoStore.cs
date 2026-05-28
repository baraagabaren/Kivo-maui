namespace Kivo;

public interface IKivoStore
{
	IReadOnlyList<InventoryItem> GetInventoryItems();
	IReadOnlyList<InventoryItem> GetExpiringSoonItems(int daysAhead);
	void AddInventoryItem(string name, string? category, string? unit, double quantity, double lowStockThreshold, double price, string? expiresAt, string? notes);
	void DeleteInventoryItem(long itemId);
	void LogUsage(long itemId, double amount, string? note);
	double GetSuggestedUsageAmount(long itemId);

	IReadOnlyList<UsageEntry> GetUsageLog();

	IReadOnlyList<Recipe> GetRecipes();
	void AddRecipe(string name, string? ingredientText, string? instructions);
	void UpdateRecipe(long recipeId, string name, string? ingredientText, string? instructions);
	void DeleteRecipe(long recipeId);
	IReadOnlyList<RecipeUseIngredient> GetRecipeUseIngredients(long recipeId);
	RecipeUsageResult LogRecipeUsage(string recipeName, IReadOnlyList<RecipeUseIngredient> ingredients);
	int AddRecipeToShoppingList(long recipeId);

	IReadOnlyList<ShoppingEntry> GetShoppingEntries();
	void AddShoppingEntry(string name, double quantity, string? unit, double price);
	void SetShoppingEntryChecked(long id, bool checkedValue);
	void UpdateShoppingEntryQuantity(long id, double quantity);
	int ClearBoughtShoppingItems();
	int AddLowStockSuggestions();
	ShoppingStatistics GetShoppingStatistics();
	void ClearAllData();
}
