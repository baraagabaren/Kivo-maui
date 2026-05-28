namespace Kivo;

public sealed class RecipeUsageResult
{
	public int LoggedCount { get; set; }
	public List<string> MissingItems { get; } = new();
	public List<string> AddedToShopping { get; } = new();
}
