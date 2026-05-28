using System.Collections.ObjectModel;

namespace Kivo;

public sealed class StatisticsViewModel : BaseViewModel
{
	private readonly IKivoStore store;
	private string thisMonthTotalLabel = "₪0.00";
	private string lastMonthTotalLabel = "₪0.00";
	private string monthComparisonLabel = LocalizationResourceManager.Instance["Stats_NoHistory"];

	public StatisticsViewModel(IKivoStore store)
	{
		this.store = store;
		Refresh();
	}

	public ObservableCollection<TopBoughtItem> TopBoughtItems { get; } = new();
	public ObservableCollection<InventoryItem> ExpiringSoonItems { get; } = new();

	public string ThisMonthTotalLabel
	{
		get => thisMonthTotalLabel;
		private set => SetProperty(ref thisMonthTotalLabel, value);
	}

	public string LastMonthTotalLabel
	{
		get => lastMonthTotalLabel;
		private set => SetProperty(ref lastMonthTotalLabel, value);
	}

	public string MonthComparisonLabel
	{
		get => monthComparisonLabel;
		private set => SetProperty(ref monthComparisonLabel, value);
	}

	public bool HasTopBoughtItems => TopBoughtItems.Count > 0;
	public bool HasExpiringSoonItems => ExpiringSoonItems.Count > 0;
	public bool IsTopBoughtItemsEmpty => !HasTopBoughtItems;
	public bool IsExpiringSoonItemsEmpty => !HasExpiringSoonItems;

	public void Refresh()
	{
		ShoppingStatistics statistics = store.GetShoppingStatistics();
		ThisMonthTotalLabel = AppMoneyFormatter.Format(statistics.ThisMonthTotal);
		LastMonthTotalLabel = AppMoneyFormatter.Format(statistics.LastMonthTotal);
		MonthComparisonLabel = statistics.MonthComparisonLabel;

		TopBoughtItems.Clear();
		foreach (TopBoughtItem item in statistics.TopBoughtItems)
		{
			TopBoughtItems.Add(item);
		}

		ExpiringSoonItems.Clear();
		foreach (InventoryItem item in store.GetExpiringSoonItems(7))
		{
			ExpiringSoonItems.Add(item);
		}

		OnPropertyChanged(nameof(HasTopBoughtItems));
		OnPropertyChanged(nameof(HasExpiringSoonItems));
		OnPropertyChanged(nameof(IsTopBoughtItemsEmpty));
		OnPropertyChanged(nameof(IsExpiringSoonItemsEmpty));
	}
}
