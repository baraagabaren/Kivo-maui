namespace Kivo;

public sealed class ShoppingStatistics
{
	public double ThisMonthTotal { get; set; }
	public double LastMonthTotal { get; set; }
	public double MonthDifference => ThisMonthTotal - LastMonthTotal;
	public string MonthComparisonLabel
	{
		get
		{
			if (Math.Abs(MonthDifference) < 0.01)
			{
				return LocalizationResourceManager.Instance["Stats_SameSpending"];
			}

			double absolute = Math.Abs(MonthDifference);
			string amount = AppMoneyFormatter.Format(absolute);
			return MonthDifference < 0
				? string.Format(System.Globalization.CultureInfo.CurrentCulture, LocalizationResourceManager.Instance["Stats_SavedVsLastMonthFormat"], amount)
				: string.Format(System.Globalization.CultureInfo.CurrentCulture, LocalizationResourceManager.Instance["Stats_SpentMoreFormat"], amount);
		}
	}

	public IReadOnlyList<TopBoughtItem> TopBoughtItems { get; set; } = Array.Empty<TopBoughtItem>();
}
