namespace Kivo;

public sealed class RecipeUseIngredientDraft : BaseViewModel
{
	private bool included = true;
	private string itemName = string.Empty;
	private string amountText = string.Empty;
	private string unit = string.Empty;

	public bool Included
	{
		get => included;
		set => SetProperty(ref included, value);
	}

	public string ItemName
	{
		get => itemName;
		set => SetProperty(ref itemName, value);
	}

	public string AmountText
	{
		get => amountText;
		set => SetProperty(ref amountText, value);
	}

	public string Unit
	{
		get => unit;
		set => SetProperty(ref unit, value);
	}

	public RecipeUseIngredient ToIngredient()
	{
		double.TryParse(AmountText, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double amount);
		return new RecipeUseIngredient
		{
			Included = Included,
			ItemName = ItemName,
			Amount = amount,
			Unit = Unit
		};
	}
}
