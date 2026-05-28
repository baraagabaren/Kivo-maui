namespace Kivo;

public interface IAppLanguageService
{
	IReadOnlyList<AppLanguageOption> Options { get; }
	AppLanguageOption Current { get; }

	/// <summary>
	/// Applies either the user's saved language (if any) or a supported device language.
	/// </summary>
	void Initialize();

	/// <summary>
	/// Sets and persists the app language by code (en, ar, he, ru).
	/// </summary>
	void SetLanguage(string code);

	/// <summary>
	/// Apply RTL/LTR direction to the current window(s).
	/// </summary>
	void ApplyFlowDirection();
}

public sealed record AppLanguageOption(string Code, string DisplayName);

