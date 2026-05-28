using Android.App;
using Android.Content.PM;
using Android.Content.Res;
using Android.OS;
using Android.Views;
using AColor = Android.Graphics.Color;

namespace Kivo;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
	protected override void OnCreate(Bundle? savedInstanceState)
	{
		// Workaround for an intermittent Android Fragment restore crash seen in some MAUI apps:
		// "No view found for id ... (com.<app>:id/labeled) for fragment NavigationRootManager_ElementBasedFragment..."
		// Clearing the bundle avoids restoring stale fragment containers across debug sessions / hot reload.
		savedInstanceState?.Clear();

		base.OnCreate(savedInstanceState);
		ApplySystemBars();
	}

	protected override void OnResume()
	{
		base.OnResume();
		ApplySystemBars();
	}

	public override void OnConfigurationChanged(Configuration newConfig)
	{
		base.OnConfigurationChanged(newConfig);
		ApplySystemBars();
	}

	private void ApplySystemBars()
	{
		if (Window is null || Resources?.Configuration is null)
		{
			return;
		}

#pragma warning disable CA1416, CA1422
		bool isDarkTheme = (Resources.Configuration.UiMode & UiMode.NightMask) == UiMode.NightYes;
		Window.SetStatusBarColor(isDarkTheme ? AColor.Rgb(15, 17, 21) : AColor.Rgb(243, 247, 245));
		Window.SetNavigationBarColor(isDarkTheme ? AColor.Rgb(26, 29, 36) : AColor.White);

		SystemUiFlags iconFlags = 0;
		if (!isDarkTheme && Build.VERSION.SdkInt >= BuildVersionCodes.M)
		{
			iconFlags |= SystemUiFlags.LightStatusBar;
		}

		if (!isDarkTheme && Build.VERSION.SdkInt >= BuildVersionCodes.O)
		{
			iconFlags |= SystemUiFlags.LightNavigationBar;
		}

		Window.DecorView.SystemUiFlags = iconFlags;
#pragma warning restore CA1416, CA1422

		// Ensure tab icons keep their original colors (no tint), even if MAUI re-applies tint.
		try
		{
			AndroidTabIconTintFix.Apply(Window.DecorView);
		}
		catch
		{
		}
	}
}
