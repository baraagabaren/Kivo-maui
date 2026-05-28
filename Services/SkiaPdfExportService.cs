using System.Globalization;
using SkiaSharp;

namespace Kivo;

public sealed class SkiaPdfExportService : IPdfExportService
{
	public Task<string> ExportShoppingListAsync(IReadOnlyList<ShoppingEntry> items)
	{
		string fileName = $"kivo-shopping-{DateTime.Now:yyyyMMdd-HHmm}.pdf";
		string path = Path.Combine(FileSystem.CacheDirectory, fileName);
		WritePdf(path, "Kivo - Shopping List", BuildShoppingLines(items));
		return Task.FromResult(path);
	}

	public Task<string> ExportInventoryInStockAsync(IReadOnlyList<InventoryItem> items)
	{
		string fileName = $"kivo-inventory-{DateTime.Now:yyyyMMdd-HHmm}.pdf";
		string path = Path.Combine(FileSystem.CacheDirectory, fileName);
		IReadOnlyList<string> lines = items
			.Where(item => item.Quantity > 0)
			.OrderBy(item => item.Name)
			.Select(item => $"{item.Name} - {item.QuantityLabel}")
			.ToList();
		WritePdf(path, "Kivo - Inventory (In Stock)", lines);
		return Task.FromResult(path);
	}

	private static IReadOnlyList<string> BuildShoppingLines(IReadOnlyList<ShoppingEntry> items)
	{
		return items
			.Where(item => !item.Checked)
			.OrderBy(item => item.Name)
			.Select(item =>
			{
				string line = $"{item.Name} - {item.QuantityLabel}";
				if (item.Price > 0)
				{
					line += $" - {item.TotalPriceLabel}";
				}
				return line;
			})
			.ToList();
	}

	private static void WritePdf(string path, string title, IReadOnlyList<string> lines)
	{
		const int pageWidth = 612;   // 8.5in * 72
		const int pageHeight = 792;  // 11in * 72
		const float margin = 48f;

		using SKWStream stream = new SKFileWStream(path);
		using SKDocument document = SKDocument.CreatePdf(stream);

		SKPaint titlePaint = new()
		{
			Color = SKColors.Black,
			IsAntialias = true
		};

		SKPaint metaPaint = new()
		{
			Color = new SKColor(70, 70, 70),
			IsAntialias = true
		};

		SKPaint linePaint = new()
		{
			Color = SKColors.Black,
			IsAntialias = true
		};

		using SKFont titleFont = new() { Size = 18 };
		using SKFont metaFont = new() { Size = 11 };
		using SKFont lineFont = new() { Size = 12 };

		float lineHeight = lineFont.Size * 1.45f;
		float y = margin;

		SKCanvas canvas = document.BeginPage(pageWidth, pageHeight);
		canvas.Clear(SKColors.White);

		canvas.DrawText(title, margin, y, SKTextAlign.Left, titleFont, titlePaint);
		y += titleFont.Size * 1.8f;

		string generated = $"Generated: {DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)}";
		canvas.DrawText(generated, margin, y, SKTextAlign.Left, metaFont, metaPaint);
		y += metaFont.Size * 2.0f;

		if (lines.Count == 0)
		{
			canvas.DrawText("No items.", margin, y, SKTextAlign.Left, lineFont, linePaint);
			document.EndPage();
			document.Close();
			return;
		}

		foreach (string raw in lines)
		{
			foreach (string wrapped in WrapLine(raw, lineFont, pageWidth - (margin * 2)))
			{
				if (y + lineHeight > pageHeight - margin)
				{
					document.EndPage();
					canvas = document.BeginPage(pageWidth, pageHeight);
					canvas.Clear(SKColors.White);
					y = margin;
				}

				canvas.DrawText(wrapped, margin, y, SKTextAlign.Left, lineFont, linePaint);
				y += lineHeight;
			}
		}

		document.EndPage();
		document.Close();
	}

	private static IEnumerable<string> WrapLine(string text, SKFont font, float maxWidth)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			yield return string.Empty;
			yield break;
		}

		string[] words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
		string current = string.Empty;

		foreach (string word in words)
		{
			string candidate = current.Length == 0 ? word : $"{current} {word}";
			if (font.MeasureText(candidate) <= maxWidth)
			{
				current = candidate;
				continue;
			}

			if (current.Length > 0)
			{
				yield return current;
				current = word;
				continue;
			}

			// Single very long token; hard split.
			yield return word;
			current = string.Empty;
		}

		if (current.Length > 0)
		{
			yield return current;
		}
	}
}
