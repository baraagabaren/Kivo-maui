using System.Collections.ObjectModel;
using System.Text;
using System.Windows.Input;
using Microsoft.Maui.ApplicationModel.DataTransfer;

namespace Kivo;

public sealed class ShoppingListViewModel : BaseViewModel
{
	private readonly IKivoStore store;
	private readonly IUserDialogService dialog;
	private readonly IPdfExportService pdfExport;
	private string itemName = string.Empty;
	private string quantity = string.Empty;
	private string unit = string.Empty;
	private string price = string.Empty;
	private string openCountLabel = string.Empty;

	public ShoppingListViewModel(IKivoStore store, IUserDialogService dialog, IPdfExportService pdfExport)
	{
		this.store = store;
		this.dialog = dialog;
		this.pdfExport = pdfExport;
		AddItemCommand = new Command(AddItem);
		ToggleBoughtCommand = new Command<ShoppingEntry>(ToggleBought);
		EditQuantityCommand = new Command<ShoppingEntry>(async entry => await EditQuantityAsync(entry));
		ClearBoughtCommand = new Command(() =>
		{
			store.ClearBoughtShoppingItems();
			Refresh();
		});
		SuggestLowStockCommand = new Command(() =>
		{
			store.AddLowStockSuggestions();
			Refresh();
		});
		ShareShoppingListCommand = new Command(async () => await ShareShoppingList());
		ExportShoppingPdfCommand = new Command(async () => await ExportShoppingPdfAsync());
		Refresh();
	}

	public ObservableCollection<ShoppingEntry> Items { get; } = new();
	public ObservableCollection<InventoryItem> ExpiringSoonItems { get; } = new();

	public ICommand AddItemCommand { get; }
	public ICommand ToggleBoughtCommand { get; }
	public ICommand EditQuantityCommand { get; }
	public ICommand ClearBoughtCommand { get; }
	public ICommand SuggestLowStockCommand { get; }
	public ICommand ShareShoppingListCommand { get; }
	public ICommand ExportShoppingPdfCommand { get; }

	public string ItemName { get => itemName; set => SetProperty(ref itemName, value); }
	public string Quantity { get => quantity; set => SetProperty(ref quantity, value); }
	public string Unit { get => unit; set => SetProperty(ref unit, value); }
	public string Price { get => price; set => SetProperty(ref price, value); }

	public int OpenCount => Items.Count(item => !item.Checked);
	public string OpenCountLabel
	{
		get => openCountLabel;
		private set => SetProperty(ref openCountLabel, value);
	}
	public bool IsEmpty => Items.Count == 0;
	public bool HasExpiringSoonItems => ExpiringSoonItems.Count > 0;

	public void Refresh()
	{
		Items.Clear();
		foreach (ShoppingEntry entry in store.GetShoppingEntries())
		{
			Items.Add(entry);
		}

		ExpiringSoonItems.Clear();
		foreach (InventoryItem item in store.GetExpiringSoonItems(7))
		{
			ExpiringSoonItems.Add(item);
		}

		OpenCountLabel = string.Format(
			System.Globalization.CultureInfo.CurrentCulture,
			T("Shopping_OpenCountFormat"),
			OpenCount);

		OnPropertyChanged(nameof(OpenCount));
		OnPropertyChanged(nameof(IsEmpty));
		OnPropertyChanged(nameof(HasExpiringSoonItems));
	}

	private void AddItem()
	{
		if (string.IsNullOrWhiteSpace(ItemName))
		{
			return;
		}

		store.AddShoppingEntry(ItemName, ReadDouble(Quantity, 1), Unit, ReadDouble(Price, 0));
		ItemName = string.Empty;
		Quantity = string.Empty;
		Unit = string.Empty;
		Price = string.Empty;
		Refresh();
	}

	private void ToggleBought(ShoppingEntry? entry)
	{
		if (entry is null)
		{
			return;
		}

		store.SetShoppingEntryChecked(entry.Id, !entry.Checked);
		Refresh();
	}

	private async Task EditQuantityAsync(ShoppingEntry? entry)
	{
		if (entry is null)
		{
			return;
		}

		string initial = entry.Quantity.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
		string? value = await dialog.PromptAsync(
			T("Common_Quantity"),
			string.Format(System.Globalization.CultureInfo.CurrentCulture, T("Shopping_SetQuantityFormat"), entry.Name),
			initial,
			T("Common_Save"),
			T("Common_Cancel"),
			12,
			Keyboard.Numeric);
		if (string.IsNullOrWhiteSpace(value))
		{
			return;
		}

		if (!double.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double parsed))
		{
			await dialog.AlertAsync(T("Common_Quantity"), T("Common_EnterValidNumber"), T("Common_OK"));
			return;
		}

		store.UpdateShoppingEntryQuantity(entry.Id, parsed);
		Refresh();
	}

	private async Task ShareShoppingList()
	{
		await Share.RequestAsync(new ShareTextRequest
		{
			Title = T("Shopping_ShareTitle"),
			Text = BuildShareText()
		});
	}

	private async Task ExportShoppingPdfAsync()
	{
		try
		{
			string path = await pdfExport.ExportShoppingListAsync(Items.ToList());
			await Share.RequestAsync(new ShareFileRequest
			{
				Title = T("Shopping_PdfTitle"),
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

	private string BuildShareText()
	{
		StringBuilder text = new();
		text.AppendLine(T("Shopping_ShareTitle"));
		text.AppendLine();

		ShoppingEntry[] toBuy = Items.Where(item => !item.Checked).ToArray();
		ShoppingEntry[] bought = Items.Where(item => item.Checked).ToArray();

		if (toBuy.Length == 0 && bought.Length == 0 && ExpiringSoonItems.Count == 0)
		{
			text.AppendLine(T("Shopping_Empty"));
			return text.ToString().TrimEnd();
		}

		if (toBuy.Length > 0)
		{
			text.AppendLine(T("Shopping_Share_ToBuy"));
			foreach (ShoppingEntry item in toBuy)
			{
				text.Append("- ");
				text.Append(item.Name);
				text.Append(" - ");
				text.Append(item.QuantityLabel);
				if (item.Price > 0)
				{
					text.Append(" - ");
					text.Append(item.TotalPriceLabel);
				}
				text.AppendLine();
			}
			text.AppendLine();
		}

		if (ExpiringSoonItems.Count > 0)
		{
			text.AppendLine(T("Shopping_ExpiringSoonTitle"));
			foreach (InventoryItem item in ExpiringSoonItems)
			{
				text.Append("- ");
				text.Append(item.Name);
				text.Append(" - ");
				text.Append(item.QuantityLabel);
				text.Append(" - ");
				text.Append(item.ExpirationLabel);
				text.AppendLine();
			}
			text.AppendLine();
		}

		if (bought.Length > 0)
		{
			text.AppendLine(T("Shopping_Share_AlreadyBought"));
			foreach (ShoppingEntry item in bought)
			{
				text.Append("- ");
				text.Append(item.Name);
				text.Append(" - ");
				text.Append(item.QuantityLabel);
				text.AppendLine();
			}
		}

		return text.ToString().TrimEnd();
	}

	private static double ReadDouble(string value, double fallback)
	{
		return double.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double result)
			? result
			: fallback;
	}

	private static string T(string key) => LocalizationResourceManager.Instance[key];
}
