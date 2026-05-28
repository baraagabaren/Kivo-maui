using System.Globalization;

namespace Kivo;

public static class AppMoneyFormatter
{
	public const string CurrencyCodePreferenceKey = "currency_code";
	private const string DefaultCurrencyCode = "ILS";
	private static readonly IReadOnlyDictionary<string, string> CurrencyCultures = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
	{
		["ILS"] = "he-IL",
		["USD"] = "en-US",
		["EUR"] = "fr-FR",
		["GBP"] = "en-GB",
		["JOD"] = "ar-JO"
	};

	public static IReadOnlyList<CurrencyOption> Options { get; } = new List<CurrencyOption>
	{
		new("ILS", "Israeli shekel (ILS)"),
		new("USD", "US dollar (USD)"),
		new("EUR", "Euro (EUR)"),
		new("GBP", "British pound (GBP)"),
		new("JOD", "Jordanian dinar (JOD)")
	};

	public static string CurrentCurrencyCode
	{
		get => Preferences.Default.Get(CurrencyCodePreferenceKey, DefaultCurrencyCode);
		set => Preferences.Default.Set(CurrencyCodePreferenceKey, NormalizeCurrencyCode(value));
	}

	public static string Format(double amount)
	{
		string currencyCode = CurrentCurrencyCode;
		string cultureName = CurrencyCultures.TryGetValue(currencyCode, out string? mappedCulture)
			? mappedCulture
			: CultureInfo.CurrentCulture.Name;

		CultureInfo culture = CultureInfo.CreateSpecificCulture(cultureName);
		NumberFormatInfo numberFormat = (NumberFormatInfo)culture.NumberFormat.Clone();
		numberFormat.CurrencySymbol = currencyCode switch
		{
			"ILS" => "₪",
			"USD" => "$",
			"EUR" => "€",
			"GBP" => "£",
			"JOD" => "JD",
			_ => currencyCode
		};

		return amount.ToString("C", numberFormat);
	}

	private static string NormalizeCurrencyCode(string value)
	{
		string normalized = value.Trim().ToUpperInvariant();
		return CurrencyCultures.ContainsKey(normalized) ? normalized : DefaultCurrencyCode;
	}
}

public sealed record CurrencyOption(string Code, string Label);
