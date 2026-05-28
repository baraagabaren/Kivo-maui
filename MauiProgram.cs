using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Kivo;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

#if DEBUG
		builder.Logging.AddDebug();
#endif

#if ANDROID
		// Preserve multi-color tab icons by disabling the BottomNavigationView icon tint.
		// (Otherwise Android tints the entire 1024x1024 PNG and it looks like a solid square.)
		Microsoft.Maui.Handlers.TabbedViewHandler.Mapper.AppendToMapping("KivoTabIconTint", (handler, view) =>
		{
			try
			{
				if (handler.PlatformView is Android.Views.View platformView)
				{
					AndroidTabIconTintFix.Apply(platformView);
				}
			}
			catch
			{
				// Best-effort: never break navigation UI.
			}
		});

		builder.Services.AddSingleton<IKivoStore, AndroidKivoStore>();
		builder.Services.AddSingleton<IShoppingReminderScheduler, AndroidShoppingReminderScheduler>();
#endif
		builder.Services.AddSingleton<IAppLanguageService, AppLanguageService>();
		builder.Services.AddSingleton<IUserDialogService, MauiDialogService>();
		builder.Services.AddSingleton<IPdfExportService, SkiaPdfExportService>();
		builder.Services.AddTransient<InventoryViewModel>();
		builder.Services.AddTransient<UsageLogViewModel>();
		builder.Services.AddTransient<RecipesViewModel>();
		builder.Services.AddTransient<ShoppingListViewModel>();
		builder.Services.AddTransient<StatisticsViewModel>();
		builder.Services.AddTransient<SettingsViewModel>();

		MauiApp app = builder.Build();
		app.Services.GetRequiredService<IAppLanguageService>().Initialize();
		return app;
	}
}
