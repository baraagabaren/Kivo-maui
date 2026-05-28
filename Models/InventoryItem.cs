namespace Kivo;

public sealed class InventoryItem
{
	public long Id { get; set; }
	public string Name { get; set; } = string.Empty;
	public string Category { get; set; } = string.Empty;
	public string Unit { get; set; } = string.Empty;
	public double Quantity { get; set; }
	public double LowStockThreshold { get; set; }
	public double Price { get; set; }
	public string ExpiresAt { get; set; } = string.Empty;
	public string Notes { get; set; } = string.Empty;
	public bool IsLowStock { get; set; }
	public bool IsOutOfStock { get; set; }
	public bool IsExpiringSoon { get; set; }
	public double AverageDailyUse { get; set; }
	public int DaysUntilRunOut { get; set; } = -1;
	public string RunOutLabel { get; set; } = LocalizationResourceManager.Instance["Inventory_RunOut_AddUsage"];
	public string QuantityLabel => FormatQuantity(Quantity, Unit);
	public string LowStockLabel => FormatQuantity(LowStockThreshold, Unit);
	public string AverageDailyUseLabel => AverageDailyUse > 0 ? FormatQuantity(AverageDailyUse, Unit) : string.Empty;
	public string StockStatusLabel => IsOutOfStock
		? LocalizationResourceManager.Instance["Inventory_Status_OutOfStock"]
		: IsLowStock
			? LocalizationResourceManager.Instance["Inventory_Status_LowStock"]
			: LocalizationResourceManager.Instance["Inventory_Status_InStock"];
	public string PriceLabel => Price > 0 ? AppMoneyFormatter.Format(Price) : LocalizationResourceManager.Instance["Common_NoPrice"];
	public string ExpirationLabel => FormatExpiration(ExpiresAt);

	private static string FormatQuantity(double quantity, string unit)
	{
		string number = Math.Abs(quantity - Math.Round(quantity)) < 0.0001
			? ((long)Math.Round(quantity)).ToString(System.Globalization.CultureInfo.InvariantCulture)
			: quantity.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
		return string.IsNullOrWhiteSpace(unit) ? number : $"{number} {unit.Trim()}";
	}

	private static string FormatExpiration(string value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			return LocalizationResourceManager.Instance["Common_NoExpirationDate"];
		}

		if (DateTime.TryParseExact(value, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out DateTime expiresAt)
			&& expiresAt.Date < DateTime.Today)
		{
			return string.Format(System.Globalization.CultureInfo.CurrentCulture, LocalizationResourceManager.Instance["Common_ExpiredFormat"], value);
		}

		return string.Format(System.Globalization.CultureInfo.CurrentCulture, LocalizationResourceManager.Instance["Common_ExpiresFormat"], value);
	}
}
