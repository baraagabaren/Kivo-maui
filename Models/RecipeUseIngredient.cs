namespace Kivo;

public sealed class RecipeUseIngredient
{
	public string ItemName { get; set; } = string.Empty;
	public double Amount { get; set; }
	public string Unit { get; set; } = string.Empty;
	public bool Included { get; set; } = true;
}
