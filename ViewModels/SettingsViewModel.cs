using System.Collections.ObjectModel;
using Microsoft.Maui.ApplicationModel;

namespace Kivo;

public sealed class SettingsViewModel : BaseViewModel
{
	private const string ThemeIndexKey = "app_theme_index";
	private const string ReminderEnabledKey = "shopping_reminder_enabled";
	private const string ReminderDayIndexKey = "shopping_reminder_day_index";
	private const string ReminderTimeTicksKey = "shopping_reminder_time_ticks";
	private readonly IShoppingReminderScheduler reminderScheduler;
	private readonly IAppLanguageService languageService;
	private CancellationTokenSource? autoSaveCts;
	private bool isRefreshing;
	private string currentThemeLabel = "System";
	private string themeDescription = string.Empty;
	private int selectedThemeIndex;
	private string currencyStatus = string.Empty;
	private string shoppingReminderStatus = string.Empty;
	private string reminderSelectionLabel = string.Empty;
	private string languageStatus = string.Empty;
	private bool isReminderEnabled;
	private int selectedCurrencyIndex;
	private int selectedReminderDayIndex;
	private TimeSpan reminderTime = new(9, 0, 0);
	private string reminderTimeText = "09:00";
	private int selectedLanguageIndex;

	public SettingsViewModel(IShoppingReminderScheduler reminderScheduler, IAppLanguageService languageService)
	{
		this.reminderScheduler = reminderScheduler;
		this.languageService = languageService;
		ThemeOptions = new();
		ReminderDays = new();
		CurrencyOptions = AppMoneyFormatter.Options.Select(option => option.Label).ToList();
		LanguageOptions = languageService.Options.Select(option => option.DisplayName).ToList();
		SaveCurrencyCommand = new Command(SaveCurrency);
		ApplyLanguageCommand = new Command(ApplyLanguage);
		SaveShoppingReminderCommand = new Command(async () => await SaveShoppingReminderAsync());
		TurnOffShoppingReminderCommand = new Command(TurnOffShoppingReminder);
	}

	public ObservableCollection<string> ThemeOptions { get; }

	public ObservableCollection<string> ReminderDays { get; }

	public IReadOnlyList<string> CurrencyOptions { get; }

	public IReadOnlyList<string> LanguageOptions { get; }

	public Command SaveCurrencyCommand { get; }

	public Command ApplyLanguageCommand { get; }

	public Command SaveShoppingReminderCommand { get; }

	public Command TurnOffShoppingReminderCommand { get; }

	public string CurrentThemeLabel
	{
		get => currentThemeLabel;
		private set => SetProperty(ref currentThemeLabel, value);
	}

	public string ThemeDescription
	{
		get => themeDescription;
		private set => SetProperty(ref themeDescription, value);
	}

	public int SelectedThemeIndex
	{
		get => selectedThemeIndex;
		set
		{
			if (SetProperty(ref selectedThemeIndex, value) && !isRefreshing)
			{
				ApplyThemeSelection();
				UpdateThemeLabels();
			}
		}
	}

	public int SelectedLanguageIndex
	{
		get => selectedLanguageIndex;
		set => SetProperty(ref selectedLanguageIndex, value);
	}

	public string LanguageStatus
	{
		get => languageStatus;
		private set => SetProperty(ref languageStatus, value);
	}

	public int SelectedCurrencyIndex
	{
		get => selectedCurrencyIndex;
		set => SetProperty(ref selectedCurrencyIndex, value);
	}

	public string CurrencyStatus
	{
		get => currencyStatus;
		private set => SetProperty(ref currencyStatus, value);
	}

	public bool IsReminderEnabled
	{
		get => isReminderEnabled;
		set
		{
			if (SetProperty(ref isReminderEnabled, value))
			{
				UpdateReminderStatus();
				UpdateReminderSelectionLabel();
				if (!isRefreshing)
				{
					if (!isReminderEnabled)
					{
						reminderScheduler.Cancel();
						Preferences.Default.Set(ReminderEnabledKey, false);
						UpdateReminderStatus();
					}
					else
					{
						RequestAutoSave();
					}
				}
			}
		}
	}

	public int SelectedReminderDayIndex
	{
		get => selectedReminderDayIndex;
		set
		{
			if (SetProperty(ref selectedReminderDayIndex, value))
			{
				UpdateReminderStatus();
				UpdateReminderSelectionLabel();
				if (!isRefreshing)
				{
					RequestAutoSave();
				}
			}
		}
	}

	public TimeSpan ReminderTime
	{
		get => reminderTime;
		set
		{
			if (SetProperty(ref reminderTime, value))
			{
				UpdateReminderStatus();
				UpdateReminderSelectionLabel();
				UpdateReminderTimeTextFromValue();
			}
		}
	}

	public string ReminderTimeText
	{
		get => reminderTimeText;
		set
		{
			bool isTypingForward = value.Length > reminderTimeText.Length;
			string formatted = FormatTimeInput(value, isTypingForward, out TimeSpan? parsed, out bool isComplete);

			if (!SetProperty(ref reminderTimeText, formatted))
			{
				return;
			}

			if (parsed is not null && parsed.Value != reminderTime)
			{
				// Keep the underlying TimeSpan in sync for scheduling and status text.
				reminderTime = parsed.Value;
				OnPropertyChanged(nameof(ReminderTime));
			}

			UpdateReminderStatus();
			UpdateReminderSelectionLabel();

			if (!isRefreshing && isComplete)
			{
				RequestAutoSave();
			}
		}
	}

	public string ShoppingReminderStatus
	{
		get => shoppingReminderStatus;
		private set => SetProperty(ref shoppingReminderStatus, value);
	}

	public string ReminderSelectionLabel
	{
		get => reminderSelectionLabel;
		private set => SetProperty(ref reminderSelectionLabel, value);
	}
    public void Refresh()
	{
		isRefreshing = true;

		ThemeOptions.Clear();
		ThemeOptions.Add(T("Theme_System"));
		ThemeOptions.Add(T("Theme_Light"));
		ThemeOptions.Add(T("Theme_Dark"));

		// Day names should reflect the current culture.
		ReminderDays.Clear();
		foreach (string day in System.Globalization.CultureInfo.CurrentCulture.DateTimeFormat.DayNames)
		{
			ReminderDays.Add(day);
		}

		SelectedThemeIndex = Math.Clamp(Preferences.Default.Get(ThemeIndexKey, 0), 0, ThemeOptions.Count - 1);
		ApplyThemeSelection();
		UpdateThemeLabels();

		SelectedLanguageIndex = Math.Max(0, languageService.Options
			.Select((option, index) => new { option.Code, index })
			.FirstOrDefault(option => option.Code == languageService.Current.Code)?.index ?? 0);
		UpdateLanguageStatus();

		SelectedCurrencyIndex = Math.Max(0, AppMoneyFormatter.Options
			.Select((option, index) => new { option.Code, index })
			.FirstOrDefault(option => option.Code == AppMoneyFormatter.CurrentCurrencyCode)?.index ?? 0);
		UpdateCurrencyStatus();
		IsReminderEnabled = Preferences.Default.Get(ReminderEnabledKey, false);
		SelectedReminderDayIndex = Math.Clamp(Preferences.Default.Get(ReminderDayIndexKey, (int)DateTime.Now.DayOfWeek), 0, ReminderDays.Count - 1);
		ReminderTime = new TimeSpan(Preferences.Default.Get(ReminderTimeTicksKey, new TimeSpan(9, 0, 0).Ticks));
		UpdateReminderStatus();
		UpdateReminderSelectionLabel();
		UpdateReminderTimeTextFromValue();
		isRefreshing = false;
	}

	private void ApplyThemeSelection()
	{
		int index = Math.Clamp(SelectedThemeIndex, 0, 2);
		AppTheme theme = index switch
		{
			1 => AppTheme.Light,
			2 => AppTheme.Dark,
			_ => AppTheme.Unspecified
		};

		if (Application.Current is not null)
		{
			Application.Current.UserAppTheme = theme;
		}

		Preferences.Default.Set(ThemeIndexKey, index);
	}

	private void UpdateThemeLabels()
	{
		AppTheme userTheme = Application.Current?.UserAppTheme ?? AppTheme.Unspecified;
		CurrentThemeLabel = userTheme switch
		{
			AppTheme.Dark => T("Theme_Dark"),
			AppTheme.Light => T("Theme_Light"),
			_ => T("Theme_System")
		};

		ThemeDescription = T("Settings_ThemeDesc");
	}

	private void SaveCurrency()
	{
		int index = Math.Clamp(SelectedCurrencyIndex, 0, AppMoneyFormatter.Options.Count - 1);
		AppMoneyFormatter.CurrentCurrencyCode = AppMoneyFormatter.Options[index].Code;
		UpdateCurrencyStatus();
	}

	public event EventHandler? LanguageApplied;

	private void ApplyLanguage()
	{
		int index = Math.Clamp(SelectedLanguageIndex, 0, languageService.Options.Count - 1);
		string code = languageService.Options[index].Code;
		languageService.SetLanguage(code);
		Refresh();
		LanguageApplied?.Invoke(this, EventArgs.Empty);
	}

	private async Task SaveShoppingReminderAsync()
	{
		if (!IsReminderEnabled)
		{
			TurnOffShoppingReminder();
			return;
		}

		DayOfWeek dayOfWeek = (DayOfWeek)SelectedReminderDayIndex;
		ShoppingReminderScheduleResult result = await reminderScheduler.ScheduleWeeklyAsync(dayOfWeek, ReminderTime);
		if (!result.Scheduled)
		{
			IsReminderEnabled = false;
			Preferences.Default.Set(ReminderEnabledKey, false);
			ShoppingReminderStatus = result.Message;
			return;
		}

		Preferences.Default.Set(ReminderEnabledKey, true);
		Preferences.Default.Set(ReminderDayIndexKey, SelectedReminderDayIndex);
		Preferences.Default.Set(ReminderTimeTicksKey, ReminderTime.Ticks);
		ShoppingReminderStatus = result.Message;
	}

	private void RequestAutoSave()
	{
		if (!IsReminderEnabled)
		{
			return;
		}

		autoSaveCts?.Cancel();
		CancellationTokenSource cts = new();
		autoSaveCts = cts;

		_ = Task.Run(async () =>
		{
			try
			{
				await Task.Delay(450, cts.Token);
				if (cts.IsCancellationRequested)
				{
					return;
				}

				await MainThread.InvokeOnMainThreadAsync(async () =>
				{
					try
					{
						await SaveShoppingReminderAsync();
					}
					catch
					{
					}
				});
			}
			catch
			{
			}
		});
	}

	private void TurnOffShoppingReminder()
	{
		reminderScheduler.Cancel();
		IsReminderEnabled = false;
		Preferences.Default.Set(ReminderEnabledKey, false);
		UpdateReminderStatus();
	}

	private void UpdateReminderStatus()
	{
		if (ReminderDays.Count == 0)
		{
			ShoppingReminderStatus = string.Empty;
			return;
		}

		if (!IsReminderEnabled)
		{
			ShoppingReminderStatus = T("Settings_ReminderStatusNone");
			return;
		}

		string day = ReminderDays[SelectedReminderDayIndex];
		string timeText = DateTime.Today.Add(ReminderTime).ToString("t", System.Globalization.CultureInfo.CurrentCulture);
		ShoppingReminderStatus = string.Format(System.Globalization.CultureInfo.CurrentCulture, T("Settings_ReminderStatusFormat"), day, timeText);
	}

	private void UpdateReminderSelectionLabel()
	{
		if (ReminderDays.Count == 0)
		{
			ReminderSelectionLabel = string.Empty;
			return;
		}

		int index = Math.Clamp(SelectedReminderDayIndex, 0, ReminderDays.Count - 1);
		string day = ReminderDays[index];
		string timeText = DateTime.Today.Add(ReminderTime).ToString("t", System.Globalization.CultureInfo.CurrentCulture);
		ReminderSelectionLabel = string.Format(System.Globalization.CultureInfo.CurrentCulture, T("Settings_ReminderSelectionFormat"), day, timeText);
	}

	private void UpdateReminderTimeTextFromValue()
	{
		reminderTimeText = FormatTimeValue(reminderTime);
		OnPropertyChanged(nameof(ReminderTimeText));
	}

	private static string FormatTimeValue(TimeSpan value)
	{
		int hours = Math.Clamp(value.Hours, 0, 23);
		int minutes = Math.Clamp(value.Minutes, 0, 59);
		return $"{hours:00}:{minutes:00}";
	}

	private static string FormatTimeInput(string value, bool isTypingForward, out TimeSpan? parsed, out bool isComplete)
	{
		parsed = null;
		isComplete = false;

		string digits = new(value.Where(char.IsDigit).Take(4).ToArray());
		if (digits.Length == 0)
		{
			return string.Empty;
		}

		if (digits.Length <= 2)
		{
			// Auto-insert ":" once the user finishes the hour.
			return isTypingForward && digits.Length == 2 ? $"{digits}:" : digits;
		}

		string formatted = $"{digits[..2]}:{digits[2..]}";
		if (digits.Length < 4)
		{
			return formatted;
		}

		// Complete HHMM -> parse to TimeSpan.
		if (int.TryParse(digits[..2], out int hours) && int.TryParse(digits[2..], out int minutes))
		{
			hours = Math.Clamp(hours, 0, 23);
			minutes = Math.Clamp(minutes, 0, 59);
			parsed = new TimeSpan(hours, minutes, 0);
			isComplete = true;
			return $"{hours:00}:{minutes:00}";
		}

		return formatted;
	}

	private void UpdateCurrencyStatus()
	{
		CurrencyOption option = AppMoneyFormatter.Options.First(option => option.Code == AppMoneyFormatter.CurrentCurrencyCode);
		CurrencyStatus = string.Format(System.Globalization.CultureInfo.CurrentCulture, T("Settings_CurrencyStatusFormat"), option.Label);
	}

	private void UpdateLanguageStatus()
	{
		string label = languageService.Options[Math.Clamp(SelectedLanguageIndex, 0, languageService.Options.Count - 1)].DisplayName;
		LanguageStatus = string.Format(System.Globalization.CultureInfo.CurrentCulture, T("Settings_LanguageStatusFormat"), label);
	}

	private static string T(string key) => LocalizationResourceManager.Instance[key];
}
