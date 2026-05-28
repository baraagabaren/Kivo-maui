namespace Kivo;

public sealed class Recipe
{
	public long Id { get; set; }
	public string Name { get; set; } = string.Empty;
	public string Ingredients { get; set; } = string.Empty;
	public string Instructions { get; set; } = string.Empty;
	public string CreatedAt { get; set; } = string.Empty;
}
