namespace Kivo;

public sealed class UsageEntry
{
	public long Id { get; set; }
	public long ItemId { get; set; }
	public string ItemName { get; set; } = string.Empty;
	public double Amount { get; set; }
	public string Unit { get; set; } = string.Empty;
	public string Note { get; set; } = string.Empty;
	public string UsedAt { get; set; } = string.Empty;
	public string AmountLabel => FormatQuantity(Amount, Unit);

	private static string FormatQuantity(double quantity, string unit)
	{
		string number = Math.Abs(quantity - Math.Round(quantity)) < 0.0001
			? ((long)Math.Round(quantity)).ToString(System.Globalization.CultureInfo.InvariantCulture)
			: quantity.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
		return string.IsNullOrWhiteSpace(unit) ? number : $"{number} {unit.Trim()}";
	}
}
