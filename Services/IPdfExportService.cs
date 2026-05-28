namespace Kivo;

public interface IPdfExportService
{
	Task<string> ExportShoppingListAsync(IReadOnlyList<ShoppingEntry> items);
	Task<string> ExportInventoryInStockAsync(IReadOnlyList<InventoryItem> items);
}

