using System.ComponentModel;
using System.Globalization;
using System.Resources;

namespace Kivo;

public sealed class LocalizationResourceManager : INotifyPropertyChanged
{
	private static readonly ResourceManager ResourceManager =
		new("Kivo.Resources.Strings.AppResources", typeof(LocalizationResourceManager).Assembly);

	public static LocalizationResourceManager Instance { get; } = new();

	private CultureInfo currentCulture = CultureInfo.CurrentUICulture;

	public event PropertyChangedEventHandler? PropertyChanged;

	public CultureInfo CurrentCulture
	{
		get => currentCulture;
		set
		{
			if (string.Equals(currentCulture.Name, value.Name, StringComparison.OrdinalIgnoreCase))
			{
				return;
			}

			currentCulture = value;
			// Null means "everything changed" so all bindings update.
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));
		}
	}

	public string this[string key]
	{
		get
		{
			if (string.IsNullOrWhiteSpace(key))
			{
				return string.Empty;
			}

			try
			{
				string? value = ResourceManager.GetString(key, CurrentCulture);
				return string.IsNullOrWhiteSpace(value) ? key : value;
			}
			catch
			{
				return key;
			}
		}
	}
}

