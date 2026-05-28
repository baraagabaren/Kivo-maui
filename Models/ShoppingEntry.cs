namespace Kivo;

public sealed class ShoppingEntry
{
	public long Id { get; set; }
	public string Name { get; set; } = string.Empty;
	public double Quantity { get; set; }
	public string Unit { get; set; } = string.Empty;
	public double Price { get; set; }
	public bool Checked { get; set; }
	public string QuantityLabel => FormatQuantity(Quantity, Unit);
	public string PriceLabel => Price > 0 ? AppMoneyFormatter.Format(Price) : LocalizationResourceManager.Instance["Common_NoPrice"];
	public string TotalPriceLabel => Price > 0
		? AppMoneyFormatter.Format(Price * Math.Max(1, Quantity))
		: LocalizationResourceManager.Instance["Common_NoTotal"];

	private static string FormatQuantity(double quantity, string unit)
	{
		string number = Math.Abs(quantity - Math.Round(quantity)) < 0.0001
			? ((long)Math.Round(quantity)).ToString(System.Globalization.CultureInfo.InvariantCulture)
			: quantity.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
		return string.IsNullOrWhiteSpace(unit) ? number : $"{number} {unit.Trim()}";
	}
}
