using System.Globalization;

namespace Kivo;

public sealed class AppLanguageService : IAppLanguageService
{
	private const string LanguageCodeKey = "app_language_code";

	private static readonly AppLanguageOption[] Supported =
	[
		new("en", "English"),
		new("ar", "العربية"),
		new("he", "עברית"),
		new("ru", "Русский")
	];

	public IReadOnlyList<AppLanguageOption> Options => Supported;

	public AppLanguageOption Current { get; private set; } = Supported[0];

	public void Initialize()
	{
		string? saved = Preferences.Default.Get(LanguageCodeKey, string.Empty);
		string device = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;

		string code =
			FindSupported(saved)?.Code ??
			FindSupported(device)?.Code ??
			"en";

		SetLanguageInternal(code, persist: false);
	}

	public void SetLanguage(string code)
	{
		SetLanguageInternal(code, persist: true);
	}

	private void SetLanguageInternal(string code, bool persist)
	{
		AppLanguageOption option = FindSupported(code) ?? Supported[0];
		Current = option;

		CultureInfo culture = CultureInfo.GetCultureInfo(option.Code);
		CultureInfo.DefaultThreadCurrentCulture = culture;
		CultureInfo.DefaultThreadCurrentUICulture = culture;
		CultureInfo.CurrentCulture = culture;
		CultureInfo.CurrentUICulture = culture;

		LocalizationResourceManager.Instance.CurrentCulture = culture;

		if (persist)
		{
			Preferences.Default.Set(LanguageCodeKey, option.Code);
		}

		ApplyFlowDirection();
	}

	public void ApplyFlowDirection()
	{
		bool isRtl = LocalizationResourceManager.Instance.CurrentCulture.TextInfo.IsRightToLeft;
		FlowDirection direction = isRtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

		if (Application.Current is null)
		{
			return;
		}

		foreach (Window window in Application.Current.Windows)
		{
			window.FlowDirection = direction;
			if (window.Page is not null)
			{
				window.Page.FlowDirection = direction;
			}
		}
	}

	private static AppLanguageOption? FindSupported(string? code)
	{
		if (string.IsNullOrWhiteSpace(code))
		{
			return null;
		}

		string normalized = code.Trim();
		foreach (AppLanguageOption option in Supported)
		{
			if (string.Equals(option.Code, normalized, StringComparison.OrdinalIgnoreCase))
			{
				return option;
			}
		}

		// Accept "en-US" etc.
		string lang = normalized.Length >= 2 ? normalized[..2] : normalized;
		foreach (AppLanguageOption option in Supported)
		{
			if (string.Equals(option.Code, lang, StringComparison.OrdinalIgnoreCase))
			{
				return option;
			}
		}

		return null;
	}
}

