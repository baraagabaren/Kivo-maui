using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Android.Content;
using Android.Database;
using Android.Database.Sqlite;
using AndroidApp = Android.App.Application;

namespace Kivo;

public sealed class AndroidKivoStore : IKivoStore, IDisposable
{
	private const string DatePattern = "yyyy-MM-dd";
	private static readonly Regex IngredientWithUnit = new("^([0-9]+(?:\\.[0-9]+)?)\\s+([A-Za-z]+)\\s+(.+)$", RegexOptions.Compiled);
	private static readonly Regex IngredientAmountOnly = new("^([0-9]+(?:\\.[0-9]+)?)\\s+(.+)$", RegexOptions.Compiled);
	private readonly KivoOpenHelper helper;

	public AndroidKivoStore()
	{
		helper = new KivoOpenHelper(AndroidApp.Context);
		MergeDuplicateInventoryItems(helper.WritableDatabase!);
	}

	public IReadOnlyList<InventoryItem> GetInventoryItems()
	{
		SQLiteDatabase db = helper.ReadableDatabase!;
		List<InventoryItem> items = new();
		using CursorLease cursorLease = Query(
			db,
			"SELECT id, name, category, unit, quantity, low_stock_threshold, price, expires_at, notes FROM items ORDER BY LOWER(name) ASC",
			null);
		ICursor cursor = cursorLease.Cursor;

		while (cursor.MoveToNext())
		{
			InventoryItem item = new()
			{
				Id = cursor.GetLong(0),
				Name = GetString(cursor, 1),
				Category = GetString(cursor, 2),
				Unit = GetString(cursor, 3),
				Quantity = cursor.GetDouble(4),
				LowStockThreshold = cursor.GetDouble(5),
				Price = cursor.GetDouble(6),
				ExpiresAt = GetString(cursor, 7),
				Notes = GetString(cursor, 8)
			};

			Prediction prediction = CalculatePrediction(db, item.Id, item.Quantity);
			item.AverageDailyUse = prediction.AverageDailyUse;
			item.DaysUntilRunOut = prediction.DaysUntilRunOut;
			item.RunOutLabel = prediction.Label;
			item.IsOutOfStock = item.Quantity <= 0;
			item.IsLowStock = item.Quantity <= item.LowStockThreshold;
			item.IsExpiringSoon = IsExpiringSoon(item.ExpiresAt, 7);
			items.Add(item);
		}

		return items;
	}

	public IReadOnlyList<InventoryItem> GetExpiringSoonItems(int daysAhead)
	{
		return GetInventoryItems()
			.Where(item => item.IsExpiringSoon || IsExpiringSoon(item.ExpiresAt, daysAhead))
			.OrderBy(item => item.ExpiresAt)
			.Take(10)
			.ToList();
	}

	public void AddInventoryItem(string name, string? category, string? unit, double quantity, double lowStockThreshold, double price, string? expiresAt, string? notes)
	{
		string cleanName = Safe(name);
		if (cleanName.Length == 0)
		{
			return;
		}

		SQLiteDatabase db = helper.WritableDatabase!;
		db.BeginTransaction();
		try
		{
			using CursorLease cursorLease = Query(
				db,
				"SELECT id, category, unit, quantity, low_stock_threshold, price, expires_at, notes FROM items WHERE LOWER(name) = LOWER(?) LIMIT 1",
				new[] { cleanName });
			ICursor cursor = cursorLease.Cursor;

			if (cursor.MoveToFirst())
			{
				long existingId = cursor.GetLong(0);
				string existingCategory = GetString(cursor, 1);
				string existingUnit = GetString(cursor, 2);
				double existingQuantity = cursor.GetDouble(3);
				double existingLowStockThreshold = cursor.GetDouble(4);
				double existingPrice = cursor.GetDouble(5);
				string existingExpiresAt = GetString(cursor, 6);
				string existingNotes = GetString(cursor, 7);

				ContentValues values = new();
				values.Put("category", string.IsNullOrWhiteSpace(category) ? existingCategory : Safe(category));
				values.Put("unit", string.IsNullOrWhiteSpace(unit) ? existingUnit : Safe(unit));
				values.Put("quantity", existingQuantity + Math.Max(0, quantity));
				values.Put("low_stock_threshold", lowStockThreshold > 0 ? lowStockThreshold : existingLowStockThreshold);
				values.Put("price", price > 0 ? price : existingPrice);
				values.Put("expires_at", string.IsNullOrWhiteSpace(expiresAt) ? existingExpiresAt : Safe(expiresAt));
				values.Put("notes", string.IsNullOrWhiteSpace(notes) ? existingNotes : Safe(notes));
				values.Put("updated_at", Today());
				db.Update("items", values, "id = ?", new[] { existingId.ToString(CultureInfo.InvariantCulture) });
			}
			else
			{
				InsertItem(db, cleanName, category, unit, quantity, lowStockThreshold, price, expiresAt, notes);
			}

			db.SetTransactionSuccessful();
		}
		finally
		{
			db.EndTransaction();
		}
	}

	public void DeleteInventoryItem(long itemId)
	{
		SQLiteDatabase db = helper.WritableDatabase!;
		db.Delete("items", "id = ?", new[] { itemId.ToString(CultureInfo.InvariantCulture) });
	}

	public void LogUsage(long itemId, double amount, string? note)
	{
		SQLiteDatabase db = helper.WritableDatabase!;
		db.BeginTransaction();
		try
		{
			ItemSnapshot item = ReadItemSnapshot(db, itemId);
			InsertUsageAndReduceItem(db, item.Id, item.Name, item.Unit, item.Quantity, amount, note, true);
			db.SetTransactionSuccessful();
		}
		finally
		{
			db.EndTransaction();
		}
	}

	public double GetSuggestedUsageAmount(long itemId)
	{
		SQLiteDatabase db = helper.ReadableDatabase!;
		using CursorLease cursorLease = Query(
			db,
			"SELECT amount FROM usage_log WHERE item_id = ? ORDER BY used_at DESC, id DESC LIMIT 1",
			new[] { itemId.ToString(CultureInfo.InvariantCulture) });
		ICursor cursor = cursorLease.Cursor;

		return cursor.MoveToFirst() && !cursor.IsNull(0)
			? Math.Max(0, cursor.GetDouble(0))
			: 1;
	}

	public IReadOnlyList<UsageEntry> GetUsageLog()
	{
		SQLiteDatabase db = helper.ReadableDatabase!;
		List<UsageEntry> entries = new();
		using CursorLease cursorLease = Query(
			db,
			"SELECT id, item_id, item_name, amount, unit, note, used_at FROM usage_log ORDER BY used_at DESC, id DESC",
			null);
		ICursor cursor = cursorLease.Cursor;

		while (cursor.MoveToNext())
		{
			entries.Add(new UsageEntry
			{
				Id = cursor.GetLong(0),
				ItemId = cursor.GetLong(1),
				ItemName = GetString(cursor, 2),
				Amount = cursor.GetDouble(3),
				Unit = GetString(cursor, 4),
				Note = GetString(cursor, 5),
				UsedAt = GetString(cursor, 6)
			});
		}

		return entries;
	}

	public IReadOnlyList<Recipe> GetRecipes()
	{
		SQLiteDatabase db = helper.ReadableDatabase!;
		List<Recipe> recipes = new();
		using CursorLease cursorLease = Query(
			db,
			"SELECT id, name, instructions, created_at FROM recipes ORDER BY LOWER(name) ASC",
			null);
		ICursor cursor = cursorLease.Cursor;

		while (cursor.MoveToNext())
		{
			long recipeId = cursor.GetLong(0);
			recipes.Add(new Recipe
			{
				Id = recipeId,
				Name = GetString(cursor, 1),
				Instructions = GetString(cursor, 2),
				CreatedAt = GetString(cursor, 3),
				Ingredients = ReadRecipeIngredientSummary(db, recipeId)
			});
		}

		return recipes;
	}

	public void AddRecipe(string name, string? ingredientText, string? instructions)
	{
		SQLiteDatabase db = helper.WritableDatabase!;
		db.BeginTransaction();
		try
		{
			ContentValues recipeValues = new();
			recipeValues.Put("name", name.Trim());
			recipeValues.Put("instructions", Safe(instructions));
			recipeValues.Put("created_at", Today());
			long recipeId = db.InsertOrThrow("recipes", null, recipeValues);
			InsertRecipeIngredients(db, recipeId, ingredientText);
			db.SetTransactionSuccessful();
		}
		finally
		{
			db.EndTransaction();
		}
	}

	public void UpdateRecipe(long recipeId, string name, string? ingredientText, string? instructions)
	{
		string cleanName = Safe(name);
		if (cleanName.Length == 0)
		{
			return;
		}

		SQLiteDatabase db = helper.WritableDatabase!;
		db.BeginTransaction();
		try
		{
			ContentValues recipeValues = new();
			recipeValues.Put("name", cleanName);
			recipeValues.Put("instructions", Safe(instructions));
			db.Update("recipes", recipeValues, "id = ?", new[] { recipeId.ToString(CultureInfo.InvariantCulture) });

			db.Delete("recipe_ingredients", "recipe_id = ?", new[] { recipeId.ToString(CultureInfo.InvariantCulture) });
			InsertRecipeIngredients(db, recipeId, ingredientText);

			db.SetTransactionSuccessful();
		}
		finally
		{
			db.EndTransaction();
		}
	}

	public void DeleteRecipe(long recipeId)
	{
		SQLiteDatabase db = helper.WritableDatabase!;
		db.Delete("recipes", "id = ?", new[] { recipeId.ToString(CultureInfo.InvariantCulture) });
	}

	public IReadOnlyList<RecipeUseIngredient> GetRecipeUseIngredients(long recipeId)
	{
		SQLiteDatabase db = helper.ReadableDatabase!;
		List<RecipeUseIngredient> ingredients = new();
		using CursorLease cursorLease = Query(
			db,
			"SELECT item_name, amount, unit FROM recipe_ingredients WHERE recipe_id = ? ORDER BY id ASC",
			new[] { recipeId.ToString(CultureInfo.InvariantCulture) });
		ICursor cursor = cursorLease.Cursor;

		while (cursor.MoveToNext())
		{
			ingredients.Add(new RecipeUseIngredient
			{
				ItemName = GetString(cursor, 0),
				Amount = cursor.GetDouble(1),
				Unit = GetString(cursor, 2),
				Included = true
			});
		}

		return ingredients;
	}

	public RecipeUsageResult LogRecipeUsage(string recipeName, IReadOnlyList<RecipeUseIngredient> ingredients)
	{
		SQLiteDatabase db = helper.WritableDatabase!;
		RecipeUsageResult result = new();
		HashSet<string> missing = new(StringComparer.OrdinalIgnoreCase);
		db.BeginTransaction();
		try
		{
			foreach (RecipeUseIngredient ingredient in ingredients)
			{
				string itemName = Safe(ingredient.ItemName);
				if (!ingredient.Included || itemName.Length == 0 || ingredient.Amount <= 0)
				{
					continue;
				}

				ItemSnapshot? item = TryReadItemSnapshotByName(db, itemName);
				if (item is null)
				{
					missing.Add(itemName);
					continue;
				}

				InsertUsageAndReduceItem(db, item.Id, item.Name, item.Unit, item.Quantity, ingredient.Amount, $"Recipe: {recipeName}", true);
				result.AddedToShopping.Add(item.Name);
				result.LoggedCount++;
			}

			foreach (string itemName in missing)
			{
				result.MissingItems.Add(itemName);
			}

			db.SetTransactionSuccessful();
			return result;
		}
		finally
		{
			db.EndTransaction();
		}
	}

	public int AddRecipeToShoppingList(long recipeId)
	{
		SQLiteDatabase db = helper.WritableDatabase!;
		int added = 0;
		db.BeginTransaction();
		try
		{
			using CursorLease cursorLease = Query(
				db,
				"SELECT item_name, amount, unit FROM recipe_ingredients WHERE recipe_id = ? ORDER BY id ASC",
				new[] { recipeId.ToString(CultureInfo.InvariantCulture) });
			ICursor cursor = cursorLease.Cursor;

			while (cursor.MoveToNext())
			{
				string name = GetString(cursor, 0);
				double amount = cursor.GetDouble(1);
				string unit = GetString(cursor, 2);
				if (!string.IsNullOrWhiteSpace(name))
				{
					double price = ReadInventoryPrice(db, name);
					InsertShoppingEntry(db, name, amount > 0 ? amount : 1, unit, price);
					added++;
				}
			}

			db.SetTransactionSuccessful();
			return added;
		}
		finally
		{
			db.EndTransaction();
		}
	}

	public IReadOnlyList<ShoppingEntry> GetShoppingEntries()
	{
		SQLiteDatabase db = helper.ReadableDatabase!;
		List<ShoppingEntry> entries = new();
		using CursorLease cursorLease = Query(
			db,
			"SELECT id, name, quantity, unit, price, checked FROM shopping_list ORDER BY checked ASC, LOWER(name) ASC",
			null);
		ICursor cursor = cursorLease.Cursor;

		while (cursor.MoveToNext())
		{
			entries.Add(new ShoppingEntry
			{
				Id = cursor.GetLong(0),
				Name = GetString(cursor, 1),
				Quantity = cursor.GetDouble(2),
				Unit = GetString(cursor, 3),
				Price = cursor.GetDouble(4),
				Checked = cursor.GetInt(5) == 1
			});
		}

		return entries;
	}

	public void AddShoppingEntry(string name, double quantity, string? unit, double price)
	{
		SQLiteDatabase db = helper.WritableDatabase!;
		double resolvedPrice = price > 0 ? price : ReadInventoryPrice(db, name);
		InsertShoppingEntry(db, name, quantity, unit, resolvedPrice);
	}

	public void SetShoppingEntryChecked(long id, bool checkedValue)
	{
		ContentValues values = new();
		values.Put("checked", checkedValue ? 1 : 0);
		helper.WritableDatabase!.Update("shopping_list", values, "id = ?", new[] { id.ToString(CultureInfo.InvariantCulture) });
	}

	public void UpdateShoppingEntryQuantity(long id, double quantity)
	{
		ContentValues values = new();
		values.Put("quantity", Math.Max(0, quantity));
		helper.WritableDatabase!.Update("shopping_list", values, "id = ?", new[] { id.ToString(CultureInfo.InvariantCulture) });
	}

	public int ClearBoughtShoppingItems()
	{
		SQLiteDatabase db = helper.WritableDatabase!;
		List<ShoppingPurchase> purchases = new();
		db.BeginTransaction();
		try
		{
			using (CursorLease cursorLease = Query(
				db,
				"SELECT name, quantity, unit, price FROM shopping_list WHERE checked = 1",
				null))
			{
				ICursor cursor = cursorLease.Cursor;
				while (cursor.MoveToNext())
				{
					purchases.Add(new ShoppingPurchase(
						GetString(cursor, 0),
						cursor.GetDouble(1),
						GetString(cursor, 2),
						cursor.GetDouble(3)));
				}
			}

			foreach (ShoppingPurchase purchase in purchases)
			{
				RestockInventoryItem(db, purchase.Name, purchase.Quantity, purchase.Unit, purchase.Price);
				InsertPurchaseHistory(db, purchase.Name, purchase.Quantity, purchase.Unit, purchase.Price);
			}

			int cleared = db.Delete("shopping_list", "checked = 1", null);
			db.SetTransactionSuccessful();
			return cleared;
		}
		finally
		{
			db.EndTransaction();
		}
	}

	public int AddLowStockSuggestions()
	{
		IReadOnlyList<InventoryItem> inventory = GetInventoryItems();
		SQLiteDatabase db = helper.WritableDatabase!;
		int added = 0;
		db.BeginTransaction();
		try
		{
			foreach (InventoryItem item in inventory)
			{
				bool predictedSoon = item.DaysUntilRunOut >= 0 && item.DaysUntilRunOut <= 7;
				if ((item.IsLowStock || predictedSoon) && !UncheckedShoppingItemExists(db, item.Name))
				{
					double usual = ReadUsualPurchaseQuantity(db, item.Name, item.Unit);
					double amountToBuy = usual > 0
						? usual
						: Math.Max(1, Math.Max(1, (item.LowStockThreshold > 0 ? item.LowStockThreshold * 2 : 1) - item.Quantity));
					InsertShoppingEntry(db, item.Name, amountToBuy, item.Unit, item.Price);
					added++;
				}
			}

			db.SetTransactionSuccessful();
			return added;
		}
		finally
		{
			db.EndTransaction();
		}
	}

	public ShoppingStatistics GetShoppingStatistics()
	{
		SQLiteDatabase db = helper.ReadableDatabase!;
		DateTime today = DateTime.Today;
		DateTime thisMonthStart = new(today.Year, today.Month, 1);
		DateTime nextMonthStart = thisMonthStart.AddMonths(1);
		DateTime lastMonthStart = thisMonthStart.AddMonths(-1);

		return new ShoppingStatistics
		{
			ThisMonthTotal = ReadPurchaseTotal(db, thisMonthStart, nextMonthStart),
			LastMonthTotal = ReadPurchaseTotal(db, lastMonthStart, thisMonthStart),
			TopBoughtItems = ReadTopBoughtItems(db, thisMonthStart, nextMonthStart)
		};
	}

	public void ClearAllData()
	{
		SQLiteDatabase db = helper.WritableDatabase!;
		db.BeginTransaction();
		try
		{
			db.Delete("usage_log", null, null);
			db.Delete("recipe_ingredients", null, null);
			db.Delete("recipes", null, null);
			db.Delete("shopping_list", null, null);
			db.Delete("purchase_history", null, null);
			db.Delete("items", null, null);
			db.SetTransactionSuccessful();
		}
		finally
		{
			db.EndTransaction();
		}
	}

	public void Dispose()
	{
		helper.Dispose();
	}

	private static long InsertItem(SQLiteDatabase db, string name, string? category, string? unit, double quantity, double lowStockThreshold, double price, string? expiresAt, string? notes)
	{
		ContentValues values = new();
		values.Put("name", name.Trim());
		values.Put("category", Safe(category));
		values.Put("unit", Safe(unit));
		values.Put("quantity", quantity);
		values.Put("low_stock_threshold", lowStockThreshold);
		values.Put("price", Math.Max(0, price));
		values.Put("expires_at", Safe(expiresAt));
		values.Put("notes", Safe(notes));
		values.Put("created_at", Today());
		values.Put("updated_at", Today());
		return db.InsertOrThrow("items", null, values);
	}

	private static long InsertShoppingEntry(SQLiteDatabase db, string name, double quantity, string? unit, double price)
	{
		ContentValues values = new();
		values.Put("name", name.Trim());
		values.Put("quantity", Math.Max(0, quantity));
		values.Put("unit", Safe(unit));
		values.Put("price", Math.Max(0, price));
		values.Put("checked", 0);
		values.Put("created_at", Today());
		return db.InsertOrThrow("shopping_list", null, values);
	}

	private static void InsertRecipeIngredients(SQLiteDatabase db, long recipeId, string? ingredientText)
	{
		string normalized = Safe(ingredientText).Replace(",", Environment.NewLine, StringComparison.Ordinal);
		foreach (string line in normalized.Split('\n'))
		{
			Ingredient? ingredient = ParseIngredient(line);
			if (ingredient is null)
			{
				continue;
			}

			ContentValues values = new();
			values.Put("recipe_id", recipeId);
			values.Put("item_name", ingredient.ItemName);
			values.Put("amount", ingredient.Amount);
			values.Put("unit", ingredient.Unit);
			values.Put("raw_line", ingredient.RawLine);
			db.InsertOrThrow("recipe_ingredients", null, values);
		}
	}

	private static Ingredient? ParseIngredient(string line)
	{
		string raw = Safe(line).Trim();
		if (raw.Length == 0)
		{
			return null;
		}

		Match withUnit = IngredientWithUnit.Match(raw);
		if (withUnit.Success)
		{
			return new Ingredient(
				withUnit.Groups[3].Value.Trim(),
				ParseDouble(withUnit.Groups[1].Value, 0),
				withUnit.Groups[2].Value,
				raw);
		}

		Match amountOnly = IngredientAmountOnly.Match(raw);
		if (amountOnly.Success)
		{
			return new Ingredient(
				amountOnly.Groups[2].Value.Trim(),
				ParseDouble(amountOnly.Groups[1].Value, 0),
				string.Empty,
				raw);
		}

		return new Ingredient(raw, 0, string.Empty, raw);
	}

	private static void InsertUsageAndReduceItem(SQLiteDatabase db, long itemId, string itemName, string unit, double quantity, double amount, string? note, bool addToShopping)
	{
		ContentValues logValues = new();
		logValues.Put("item_id", itemId);
		logValues.Put("item_name", itemName);
		logValues.Put("amount", amount);
		logValues.Put("unit", unit);
		logValues.Put("note", Safe(note));
		logValues.Put("used_at", Today());
		db.InsertOrThrow("usage_log", null, logValues);

		ContentValues itemValues = new();
		itemValues.Put("quantity", Math.Max(0, quantity - amount));
		itemValues.Put("updated_at", Today());
		db.Update("items", itemValues, "id = ?", new[] { itemId.ToString(CultureInfo.InvariantCulture) });

		if (addToShopping)
		{
			double price = ReadInventoryPrice(db, itemName);
			AddOrMergeShoppingEntry(db, itemName, amount, unit, price);
		}
	}

	private static void AddOrMergeShoppingEntry(SQLiteDatabase db, string name, double quantity, string? unit, double price)
	{
		string cleanName = Safe(name);
		string cleanUnit = Safe(unit);
		if (cleanName.Length == 0 || quantity <= 0)
		{
			return;
		}

		using CursorLease cursorLease = Query(
			db,
			"SELECT id, quantity, price FROM shopping_list WHERE checked = 0 AND LOWER(name) = LOWER(?) AND LOWER(unit) = LOWER(?) LIMIT 1",
			new[] { cleanName, cleanUnit });
		ICursor cursor = cursorLease.Cursor;

		if (cursor.MoveToFirst())
		{
			long id = cursor.GetLong(0);
			double currentQuantity = cursor.GetDouble(1);
			double currentPrice = cursor.GetDouble(2);
			ContentValues values = new();
			values.Put("quantity", currentQuantity + quantity);
			values.Put("price", price > 0 ? price : currentPrice);
			db.Update("shopping_list", values, "id = ?", new[] { id.ToString(CultureInfo.InvariantCulture) });
			return;
		}

		double usual = ReadUsualPurchaseQuantity(db, cleanName, cleanUnit);
		double initialQuantity = usual > 0 ? usual : quantity;
		InsertShoppingEntry(db, cleanName, initialQuantity, cleanUnit, price);
	}

	private static double ReadUsualPurchaseQuantity(SQLiteDatabase db, string name, string unit)
	{
		string cleanName = Safe(name);
		string cleanUnit = Safe(unit);
		if (cleanName.Length == 0)
		{
			return 0;
		}

		using CursorLease cursorLease = Query(
			db,
			"SELECT COALESCE(AVG(quantity), 0) FROM (" +
			"SELECT quantity FROM purchase_history WHERE quantity > 0 AND LOWER(name) = LOWER(?) AND LOWER(unit) = LOWER(?) ORDER BY purchased_at DESC LIMIT 8" +
			")",
			new[] { cleanName, cleanUnit });
		ICursor cursor = cursorLease.Cursor;
		return cursor.MoveToFirst() && !cursor.IsNull(0) ? cursor.GetDouble(0) : 0;
	}

	private static void RestockInventoryItem(SQLiteDatabase db, string name, double quantity, string? unit, double price)
	{
		string cleanName = Safe(name);
		string cleanUnit = Safe(unit);
		if (cleanName.Length == 0 || quantity <= 0)
		{
			return;
		}

		using CursorLease cursorLease = Query(
			db,
			"SELECT id, unit, quantity FROM items WHERE LOWER(name) = LOWER(?) LIMIT 1",
			new[] { cleanName });
		ICursor cursor = cursorLease.Cursor;

		if (cursor.MoveToFirst())
		{
			long id = cursor.GetLong(0);
			string existingUnit = GetString(cursor, 1);
			double currentQuantity = cursor.GetDouble(2);

			ContentValues values = new();
			values.Put("quantity", currentQuantity + quantity);
			if (existingUnit.Length == 0 && cleanUnit.Length > 0)
			{
				values.Put("unit", cleanUnit);
			}

			if (price > 0)
			{
				values.Put("price", price);
			}

			values.Put("updated_at", Today());
			db.Update("items", values, "id = ?", new[] { id.ToString(CultureInfo.InvariantCulture) });
			return;
		}

		InsertItem(db, cleanName, string.Empty, cleanUnit, quantity, 0, price, string.Empty, string.Empty);
	}

	private static ItemSnapshot ReadItemSnapshot(SQLiteDatabase db, long itemId)
	{
		using CursorLease cursorLease = Query(
			db,
			"SELECT id, name, unit, quantity FROM items WHERE id = ?",
			new[] { itemId.ToString(CultureInfo.InvariantCulture) });
		ICursor cursor = cursorLease.Cursor;

		if (!cursor.MoveToFirst())
		{
			throw new InvalidOperationException($"Missing inventory item {itemId}.");
		}

		return new ItemSnapshot(cursor.GetLong(0), GetString(cursor, 1), GetString(cursor, 2), cursor.GetDouble(3));
	}

	private static ItemSnapshot? TryReadItemSnapshotByName(SQLiteDatabase db, string itemName)
	{
		using CursorLease cursorLease = Query(
			db,
			"SELECT id, name, unit, quantity FROM items WHERE LOWER(name) = LOWER(?) LIMIT 1",
			new[] { itemName });
		ICursor cursor = cursorLease.Cursor;

		return cursor.MoveToFirst()
			? new ItemSnapshot(cursor.GetLong(0), GetString(cursor, 1), GetString(cursor, 2), cursor.GetDouble(3))
			: null;
	}

	private static double ReadInventoryPrice(SQLiteDatabase db, string itemName)
	{
		using CursorLease cursorLease = Query(
			db,
			"SELECT price FROM items WHERE LOWER(name) = LOWER(?) LIMIT 1",
			new[] { itemName });
		ICursor cursor = cursorLease.Cursor;
		return cursor.MoveToFirst() && !cursor.IsNull(0) ? Math.Max(0, cursor.GetDouble(0)) : 0;
	}

	private static void InsertPurchaseHistory(SQLiteDatabase db, string name, double quantity, string? unit, double price)
	{
		string cleanName = Safe(name);
		if (cleanName.Length == 0)
		{
			return;
		}

		double safeQuantity = Math.Max(0, quantity);
		double safePrice = Math.Max(0, price);
		ContentValues values = new();
		values.Put("name", cleanName);
		values.Put("quantity", safeQuantity);
		values.Put("unit", Safe(unit));
		values.Put("unit_price", safePrice);
		values.Put("total_price", safePrice * Math.Max(1, safeQuantity));
		values.Put("purchased_at", Today());
		db.InsertOrThrow("purchase_history", null, values);
	}

	private static double ReadPurchaseTotal(SQLiteDatabase db, DateTime start, DateTime end)
	{
		using CursorLease cursorLease = Query(
			db,
			"SELECT COALESCE(SUM(total_price), 0) FROM purchase_history WHERE purchased_at >= ? AND purchased_at < ?",
			new[] { FormatDate(start), FormatDate(end) });
		ICursor cursor = cursorLease.Cursor;
		return cursor.MoveToFirst() && !cursor.IsNull(0) ? cursor.GetDouble(0) : 0;
	}

	private static IReadOnlyList<TopBoughtItem> ReadTopBoughtItems(SQLiteDatabase db, DateTime start, DateTime end)
	{
		List<TopBoughtItem> items = new();
		using CursorLease cursorLease = Query(
			db,
			"SELECT name, unit, SUM(quantity), SUM(total_price) FROM purchase_history WHERE purchased_at >= ? AND purchased_at < ? GROUP BY LOWER(name), unit ORDER BY SUM(quantity) DESC, SUM(total_price) DESC LIMIT 3",
			new[] { FormatDate(start), FormatDate(end) });
		ICursor cursor = cursorLease.Cursor;
		while (cursor.MoveToNext())
		{
			items.Add(new TopBoughtItem
			{
				Name = GetString(cursor, 0),
				Unit = GetString(cursor, 1),
				Quantity = cursor.GetDouble(2),
				TotalSpent = cursor.GetDouble(3)
			});
		}

		return items;
	}

	private static string ReadRecipeIngredientSummary(SQLiteDatabase db, long recipeId)
	{
		StringBuilder builder = new();
		using CursorLease cursorLease = Query(
			db,
			"SELECT raw_line FROM recipe_ingredients WHERE recipe_id = ? ORDER BY id ASC",
			new[] { recipeId.ToString(CultureInfo.InvariantCulture) });
		ICursor cursor = cursorLease.Cursor;

		while (cursor.MoveToNext())
		{
			if (builder.Length > 0)
			{
				builder.AppendLine();
			}

			builder.Append(GetString(cursor, 0));
		}

		return builder.ToString();
	}

	private static bool UncheckedShoppingItemExists(SQLiteDatabase db, string name)
	{
		using CursorLease cursorLease = Query(
			db,
			"SELECT 1 FROM shopping_list WHERE checked = 0 AND LOWER(name) = LOWER(?) LIMIT 1",
			new[] { name });
		ICursor cursor = cursorLease.Cursor;
		return cursor.MoveToFirst();
	}

	private static Prediction CalculatePrediction(SQLiteDatabase db, long itemId, double quantity)
	{
		using CursorLease cursorLease = Query(
			db,
			"SELECT SUM(amount), MIN(used_at) FROM usage_log WHERE item_id = ? AND used_at >= ?",
			new[] { itemId.ToString(CultureInfo.InvariantCulture), DateOffset(-30) });
		ICursor cursor = cursorLease.Cursor;

		if (!cursor.MoveToFirst() || cursor.IsNull(0))
		{
			return Prediction.Unknown();
		}

		double totalUsed = cursor.GetDouble(0);
		DateTime firstUsed = ParseDate(GetString(cursor, 1));
		int daysObserved = Math.Max(1, (DateTime.Today - firstUsed.Date).Days + 1);
		double averageDailyUse = totalUsed / daysObserved;
		if (averageDailyUse <= 0)
		{
			return Prediction.Unknown();
		}

		int daysLeft = quantity <= 0 ? 0 : (int)Math.Ceiling(quantity / averageDailyUse);
		string label = daysLeft == 0
			? LocalizationResourceManager.Instance["Inventory_RunOut_OutNow"]
			: string.Format(
				CultureInfo.CurrentCulture,
				LocalizationResourceManager.Instance["Inventory_RunOut_Format"],
				DateOffset(daysLeft),
				daysLeft);

		return new Prediction(averageDailyUse, daysLeft, label);
	}

	private static void Seed(SQLiteDatabase db)
	{
		long milkId = InsertItem(db, "Milk", "Dairy", "liters", 2.0, 1.0, 2.49, DateOffset(4), "Whole milk");
		long riceId = InsertItem(db, "Rice", "Pantry", "kg", 1.5, 1.0, 4.99, string.Empty, "Basmati");
		long coffeeId = InsertItem(db, "Coffee", "Pantry", "g", 180, 100, 7.50, string.Empty, "Beans");
		InsertItem(db, "Eggs", "Dairy", "count", 6, 4, 3.20, DateOffset(6), string.Empty);

		InsertUsageAt(db, milkId, "Milk", 0.5, "liters", "Breakfast", DateOffset(-6));
		InsertUsageAt(db, milkId, "Milk", 0.5, "liters", "Coffee", DateOffset(-2));
		InsertUsageAt(db, riceId, "Rice", 0.4, "kg", "Dinner", DateOffset(-9));
		InsertUsageAt(db, riceId, "Rice", 0.3, "kg", "Lunch bowls", DateOffset(-3));
		InsertUsageAt(db, coffeeId, "Coffee", 20, "g", "Morning brew", DateOffset(-5));
		InsertUsageAt(db, coffeeId, "Coffee", 18, "g", "Morning brew", DateOffset(-1));

		long recipeId = InsertSeedRecipe(db, "Rice Bowl", "0.3 kg Rice\n2 count Eggs\n0.2 liters Milk",
			"Cook rice, top with eggs, and add a small milk-based sauce.");
		if (recipeId > 0)
		{
			InsertShoppingEntry(db, "Spinach", 1, "bag", 2.10);
		}
	}

	private static void InsertUsageAt(SQLiteDatabase db, long itemId, string itemName, double amount, string unit, string note, string usedAt)
	{
		ContentValues values = new();
		values.Put("item_id", itemId);
		values.Put("item_name", itemName);
		values.Put("amount", amount);
		values.Put("unit", unit);
		values.Put("note", note);
		values.Put("used_at", usedAt);
		db.InsertOrThrow("usage_log", null, values);
	}

	private static long InsertSeedRecipe(SQLiteDatabase db, string name, string ingredients, string instructions)
	{
		ContentValues values = new();
		values.Put("name", name);
		values.Put("instructions", instructions);
		values.Put("created_at", Today());
		long recipeId = db.InsertOrThrow("recipes", null, values);
		InsertRecipeIngredients(db, recipeId, ingredients);
		return recipeId;
	}

	private static void MergeDuplicateInventoryItems(SQLiteDatabase db)
	{
		List<DuplicateInventoryGroup> groups = new();
		using (CursorLease cursorLease = Query(
			db,
			"SELECT LOWER(name), MIN(id), SUM(quantity), MAX(low_stock_threshold) FROM items GROUP BY LOWER(name) HAVING COUNT(*) > 1",
			null))
		{
			ICursor cursor = cursorLease.Cursor;
			while (cursor.MoveToNext())
			{
				groups.Add(new DuplicateInventoryGroup(
					GetString(cursor, 0),
					cursor.GetLong(1),
					cursor.GetDouble(2),
					cursor.GetDouble(3)));
			}
		}

		if (groups.Count == 0)
		{
			return;
		}

		db.BeginTransaction();
		try
		{
			foreach (DuplicateInventoryGroup group in groups)
			{
				ContentValues itemValues = new();
				itemValues.Put("quantity", group.TotalQuantity);
				itemValues.Put("low_stock_threshold", group.LowStockThreshold);
				itemValues.Put("updated_at", Today());
				db.Update("items", itemValues, "id = ?", new[] { group.KeepId.ToString(CultureInfo.InvariantCulture) });

				ContentValues usageValues = new();
				usageValues.Put("item_id", group.KeepId);
				db.Update("usage_log", usageValues, "item_id IN (SELECT id FROM items WHERE LOWER(name) = ? AND id <> ?)",
					new[] { group.NormalizedName, group.KeepId.ToString(CultureInfo.InvariantCulture) });

				db.Delete("items", "LOWER(name) = ? AND id <> ?", new[] { group.NormalizedName, group.KeepId.ToString(CultureInfo.InvariantCulture) });
			}

			db.SetTransactionSuccessful();
		}
		finally
		{
			db.EndTransaction();
		}
	}

	private static CursorLease Query(SQLiteDatabase db, string sql, string[]? selectionArgs)
	{
		return new CursorLease(db.RawQuery(sql, selectionArgs)
			?? throw new InvalidOperationException("SQLite query did not return a cursor."));
	}

	private static string GetString(ICursor cursor, int index)
	{
		return cursor.IsNull(index) ? string.Empty : cursor.GetString(index) ?? string.Empty;
	}

	private static string Safe(string? value)
	{
		return value?.Trim() ?? string.Empty;
	}

	private static double ParseDouble(string value, double fallback)
	{
		return double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed)
			? parsed
			: fallback;
	}

	private static string Today()
	{
		return DateTime.Today.ToString(DatePattern, CultureInfo.InvariantCulture);
	}

	private static string DateOffset(int days)
	{
		return DateTime.Today.AddDays(days).ToString(DatePattern, CultureInfo.InvariantCulture);
	}

	private static DateTime ParseDate(string value)
	{
		return DateTime.TryParseExact(value, DatePattern, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsed)
			? parsed
			: DateTime.Today;
	}

	private static string FormatDate(DateTime value)
	{
		return value.ToString(DatePattern, CultureInfo.InvariantCulture);
	}

	private static bool IsExpiringSoon(string value, int daysAhead)
	{
		if (!DateTime.TryParseExact(value, DatePattern, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime expiresAt))
		{
			return false;
		}

		DateTime today = DateTime.Today;
		return expiresAt.Date <= today.AddDays(daysAhead).Date;
	}

	private sealed class KivoOpenHelper : SQLiteOpenHelper
	{
		private const string KivoDatabaseName = "kivo.db";
		private const int DatabaseVersion = 2;

		public KivoOpenHelper(Context context)
			: base(context, KivoDatabaseName, null, DatabaseVersion)
		{
		}

		public override void OnConfigure(SQLiteDatabase? db)
		{
			base.OnConfigure(db);
			db?.SetForeignKeyConstraintsEnabled(true);
		}

		public override void OnCreate(SQLiteDatabase? db)
		{
			if (db is null)
			{
				throw new InvalidOperationException("SQLite database was not available during creation.");
			}

			db.ExecSQL("CREATE TABLE items (" +
				"id INTEGER PRIMARY KEY AUTOINCREMENT, " +
				"name TEXT NOT NULL, " +
				"category TEXT NOT NULL DEFAULT '', " +
				"unit TEXT NOT NULL DEFAULT '', " +
				"quantity REAL NOT NULL DEFAULT 0, " +
				"low_stock_threshold REAL NOT NULL DEFAULT 0, " +
				"price REAL NOT NULL DEFAULT 0, " +
				"expires_at TEXT NOT NULL DEFAULT '', " +
				"notes TEXT NOT NULL DEFAULT '', " +
				"created_at TEXT NOT NULL, " +
				"updated_at TEXT NOT NULL)");

			db.ExecSQL("CREATE TABLE usage_log (" +
				"id INTEGER PRIMARY KEY AUTOINCREMENT, " +
				"item_id INTEGER NOT NULL, " +
				"item_name TEXT NOT NULL, " +
				"amount REAL NOT NULL, " +
				"unit TEXT NOT NULL DEFAULT '', " +
				"note TEXT NOT NULL DEFAULT '', " +
				"used_at TEXT NOT NULL, " +
				"FOREIGN KEY(item_id) REFERENCES items(id) ON DELETE CASCADE)");

			db.ExecSQL("CREATE TABLE recipes (" +
				"id INTEGER PRIMARY KEY AUTOINCREMENT, " +
				"name TEXT NOT NULL, " +
				"instructions TEXT NOT NULL DEFAULT '', " +
				"created_at TEXT NOT NULL)");

			db.ExecSQL("CREATE TABLE recipe_ingredients (" +
				"id INTEGER PRIMARY KEY AUTOINCREMENT, " +
				"recipe_id INTEGER NOT NULL, " +
				"item_name TEXT NOT NULL, " +
				"amount REAL NOT NULL DEFAULT 0, " +
				"unit TEXT NOT NULL DEFAULT '', " +
				"raw_line TEXT NOT NULL, " +
				"FOREIGN KEY(recipe_id) REFERENCES recipes(id) ON DELETE CASCADE)");

			db.ExecSQL("CREATE TABLE shopping_list (" +
				"id INTEGER PRIMARY KEY AUTOINCREMENT, " +
				"name TEXT NOT NULL, " +
				"quantity REAL NOT NULL DEFAULT 0, " +
				"unit TEXT NOT NULL DEFAULT '', " +
				"price REAL NOT NULL DEFAULT 0, " +
				"checked INTEGER NOT NULL DEFAULT 0, " +
				"created_at TEXT NOT NULL)");

			db.ExecSQL("CREATE TABLE purchase_history (" +
				"id INTEGER PRIMARY KEY AUTOINCREMENT, " +
				"name TEXT NOT NULL, " +
				"quantity REAL NOT NULL DEFAULT 0, " +
				"unit TEXT NOT NULL DEFAULT '', " +
				"unit_price REAL NOT NULL DEFAULT 0, " +
				"total_price REAL NOT NULL DEFAULT 0, " +
				"purchased_at TEXT NOT NULL)");

			Seed(db);
		}

		public override void OnUpgrade(SQLiteDatabase? db, int oldVersion, int newVersion)
		{
			if (db is null)
			{
				throw new InvalidOperationException("SQLite database was not available during upgrade.");
			}

			if (oldVersion < 2)
			{
				AddColumnIfMissing(db, "items", "price", "REAL NOT NULL DEFAULT 0");
				AddColumnIfMissing(db, "items", "expires_at", "TEXT NOT NULL DEFAULT ''");
				AddColumnIfMissing(db, "shopping_list", "price", "REAL NOT NULL DEFAULT 0");
				db.ExecSQL("CREATE TABLE IF NOT EXISTS purchase_history (" +
					"id INTEGER PRIMARY KEY AUTOINCREMENT, " +
					"name TEXT NOT NULL, " +
					"quantity REAL NOT NULL DEFAULT 0, " +
					"unit TEXT NOT NULL DEFAULT '', " +
					"unit_price REAL NOT NULL DEFAULT 0, " +
					"total_price REAL NOT NULL DEFAULT 0, " +
					"purchased_at TEXT NOT NULL)");
			}
		}

		private static void AddColumnIfMissing(SQLiteDatabase db, string tableName, string columnName, string definition)
		{
			using CursorLease cursorLease = Query(db, $"PRAGMA table_info({tableName})", null);
			ICursor cursor = cursorLease.Cursor;
			while (cursor.MoveToNext())
			{
				if (string.Equals(GetString(cursor, 1), columnName, StringComparison.OrdinalIgnoreCase))
				{
					return;
				}
			}

			db.ExecSQL($"ALTER TABLE {tableName} ADD COLUMN {columnName} {definition}");
		}
	}

	private sealed record Prediction(double AverageDailyUse, int DaysUntilRunOut, string Label)
	{
		public static Prediction Unknown()
		{
			return new Prediction(0, -1, LocalizationResourceManager.Instance["Inventory_RunOut_AddUsage"]);
		}
	}

	private sealed record ItemSnapshot(long Id, string Name, string Unit, double Quantity);

	private sealed record Ingredient(string ItemName, double Amount, string Unit, string RawLine);

	private sealed record ShoppingPurchase(string Name, double Quantity, string Unit, double Price);

	private sealed record DuplicateInventoryGroup(string NormalizedName, long KeepId, double TotalQuantity, double LowStockThreshold);

	private sealed class CursorLease : IDisposable
	{
		public CursorLease(ICursor cursor)
		{
			Cursor = cursor;
		}

		public ICursor Cursor { get; }

		public void Dispose()
		{
			Cursor.Close();
			Cursor.Dispose();
		}
	}
}
