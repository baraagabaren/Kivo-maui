namespace Kivo;

public sealed class TopBoughtItem
{
	public string Name { get; set; } = string.Empty;
	public double Quantity { get; set; }
	public string Unit { get; set; } = string.Empty;
	public double TotalSpent { get; set; }
	public string QuantityLabel => string.IsNullOrWhiteSpace(Unit)
		? Quantity.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)
		: $"{Quantity:0.##} {Unit}";
	public string TotalSpentLabel => AppMoneyFormatter.Format(TotalSpent);
}
