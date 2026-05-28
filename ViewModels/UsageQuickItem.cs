namespace Kivo;

public sealed class UsageQuickItem
{
	public required InventoryItem Item { get; init; }
	public double Amount { get; init; }
	public string Unit => Item.Unit;
	public string Name => Item.Name;
	public string AmountLabel => FormatQuantity(Amount, Unit);
	public string ButtonLabel => $"{Name} - {AmountLabel}";

	private static string FormatQuantity(double quantity, string unit)
	{
		string number = Math.Abs(quantity - Math.Round(quantity)) < 0.0001
			? ((long)Math.Round(quantity)).ToString(System.Globalization.CultureInfo.InvariantCulture)
			: quantity.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
		return string.IsNullOrWhiteSpace(unit) ? number : $"{number} {unit.Trim()}";
	}
}
