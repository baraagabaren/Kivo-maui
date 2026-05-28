using Android.Util;
using Google.Android.Material.BottomNavigation;

namespace Kivo;

internal static class AndroidTabIconTintFix
{
	private const string LogTag = "KivoTabs";

	public static void Apply(Android.Views.View platformView)
	{
		// TabbedPage builds its native hierarchy lazily; try now and also on the next UI loop.
		TryApply(platformView);
		platformView.Post(() =>
		{
			try
			{
				TryApply(platformView);
			}
			catch
			{
			}
		});
	}

	private static void TryApply(Android.Views.View platformView)
	{
#if DEBUG
		Log.Debug(LogTag, $"Tabbed platform view: {platformView.GetType().FullName}");
#endif

		Android.Views.View root = platformView.RootView ?? platformView;
		BottomNavigationView? bottomNav = FindBottomNav(root);
		if (bottomNav is null)
		{
#if DEBUG
			Log.Debug(LogTag, "Bottom nav not found (yet).");
#endif
			return;
		}

		// Disable icon tint so full-color PNGs keep their colors.
		bottomNav.ItemIconTintList = null;
#if DEBUG
		Log.Debug(LogTag, $"Bottom nav state: itemIconTintList null? {bottomNav.ItemIconTintList is null}");
#endif

#if DEBUG
		Log.Debug(LogTag, "Bottom nav found; disabled icon tint.");
#endif
	}

	private static BottomNavigationView? FindBottomNav(Android.Views.View view)
	{
		if (view is BottomNavigationView bottom)
		{
			return bottom;
		}

		if (view is Android.Views.ViewGroup group)
		{
			for (int i = 0; i < group.ChildCount; i++)
			{
				Android.Views.View? child = group.GetChildAt(i);
				if (child is null)
				{
					continue;
				}

				BottomNavigationView? found = FindBottomNav(child);
				if (found is not null)
				{
					return found;
				}
			}
		}

		return null;
	}
}
