using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Xaml;

namespace Kivo;

[ContentProperty(nameof(Key))]
public sealed class TranslateExtension : IMarkupExtension<BindingBase>
{
	public string Key { get; set; } = string.Empty;

	public BindingBase ProvideValue(IServiceProvider serviceProvider)
	{
		return new Binding
		{
			Path = $"[{Key}]",
			Mode = BindingMode.OneWay,
			Source = LocalizationResourceManager.Instance
		};
	}

	object IMarkupExtension.ProvideValue(IServiceProvider serviceProvider) => ProvideValue(serviceProvider);
}

