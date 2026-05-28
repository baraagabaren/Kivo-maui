using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Kivo;

public sealed class InventoryViewModel : BaseViewModel
{
	private readonly IKivoStore store;
	private readonly IUserDialogService dialog;
	private readonly IPdfExportService pdfExport;
	private string itemName = string.Empty;
	private string category = string.Empty;
	private string unit = string.Empty;
	private string quantity = string.Empty;
	private string lowStockThreshold = string.Empty;
	private string price = string.Empty;
	private string expirationDate = string.Empty;
	private string notes = string.Empty;
	private string trackedCountLabel = string.Empty;

	public InventoryViewModel(IKivoStore store, IUserDialogService dialog, IPdfExportService pdfExport)
	{
		this.store = store;
		this.dialog = dialog;
		this.pdfExport = pdfExport;
		AddItemCommand = new Command(AddItem);
		DeleteItemCommand = new Command<InventoryItem>(async item => await DeleteItemAsync(item));
		ExportInventoryPdfCommand = new Command(async () => await ExportInventoryPdfAsync());
		Refresh();
	}

	public ObservableCollection<InventoryItem> Items { get; } = new();

	public ICommand AddItemCommand { get; }
	public ICommand DeleteItemCommand { get; }
	public ICommand ExportInventoryPdfCommand { get; }
	public bool HasItems => Items.Count > 0;
	public bool IsItemsEmpty => !HasItems;
	public string TrackedCountLabel
	{
		get => trackedCountLabel;
		private set => SetProperty(ref trackedCountLabel, value);
	}

	public string ItemName { get => itemName; set => SetProperty(ref itemName, value); }
	public string Category { get => category; set => SetProperty(ref category, value); }
	public string Unit { get => unit; set => SetProperty(ref unit, value); }
	public string Quantity { get => quantity; set => SetProperty(ref quantity, value); }
	public string LowStockThreshold { get => lowStockThreshold; set => SetProperty(ref lowStockThreshold, value); }
	public string Price { get => price; set => SetProperty(ref price, value); }
	public string ExpirationDate
	{
		get => expirationDate;
		set
		{
			bool isTypingForward = value.Length > expirationDate.Length;
			SetProperty(ref expirationDate, FormatDateInput(value, isTypingForward));
		}
	}
	public string Notes { get => notes; set => SetProperty(ref notes, value); }

	public void Refresh()
	{
		Items.Clear();
		foreach (InventoryItem item in store.GetInventoryItems())
		{
			Items.Add(item);
		}
		TrackedCountLabel = string.Format(
			System.Globalization.CultureInfo.CurrentCulture,
			T("Inventory_TrackedCountFormat"),
			Items.Count);
		OnPropertyChanged(nameof(HasItems));
		OnPropertyChanged(nameof(IsItemsEmpty));
	}

	private void AddItem()
	{
		if (string.IsNullOrWhiteSpace(ItemName))
		{
			return;
		}

		store.AddInventoryItem(
			ItemName,
			Category,
			Unit,
			ReadDouble(Quantity),
			ReadDouble(LowStockThreshold),
			ReadDouble(Price),
			ExpirationDate,
			Notes);

		ItemName = string.Empty;
		Category = string.Empty;
		Unit = string.Empty;
		Quantity = string.Empty;
		LowStockThreshold = string.Empty;
		Price = string.Empty;
		ExpirationDate = string.Empty;
		Notes = string.Empty;
		Refresh();
	}

	private async Task DeleteItemAsync(InventoryItem? item)
	{
		if (item is null)
		{
			return;
		}

		bool confirm = await dialog.ConfirmAsync(
			T("Common_DeleteItemTitle"),
			string.Format(System.Globalization.CultureInfo.CurrentCulture, T("Inventory_DeleteItemConfirmFormat"), item.Name),
			T("Common_Delete"),
			T("Common_Cancel"));
		if (!confirm)
		{
			return;
		}

		store.DeleteInventoryItem(item.Id);
		Refresh();
	}

	private async Task ExportInventoryPdfAsync()
	{
		try
		{
			string path = await pdfExport.ExportInventoryInStockAsync(Items.ToList());
			await Share.RequestAsync(new ShareFileRequest
			{
				Title = T("Inventory_PdfTitle"),
				File = new ShareFile(path)
			});
		}
		catch (Exception ex)
		{
			await dialog.AlertAsync(
				T("Common_PdfExportTitle"),
				string.Format(System.Globalization.CultureInfo.CurrentCulture, T("Common_PdfExportFailedFormat"), ex.Message),
				T("Common_OK"));
		}
	}

	private static double ReadDouble(string value)
	{
		return double.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double result)
			? result
			: 0;
	}

	private static string FormatDateInput(string value, bool isTypingForward)
	{
		string digits = new(value.Where(char.IsDigit).Take(8).ToArray());
		if (digits.Length <= 4)
		{
			return isTypingForward && digits.Length == 4 ? $"{digits}-" : digits;
		}

		if (digits.Length <= 6)
		{
			string formatted = $"{digits[..4]}-{digits[4..]}";
			return isTypingForward && digits.Length == 6 ? $"{formatted}-" : formatted;
		}

		return $"{digits[..4]}-{digits[4..6]}-{digits[6..]}";
	}

	private static string T(string key) => LocalizationResourceManager.Instance[key];
}
