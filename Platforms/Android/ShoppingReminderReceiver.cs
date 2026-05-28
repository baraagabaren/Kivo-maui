using Android.App;
using Android.Content;
using Android.OS;
using Microsoft.Maui.Storage;
using System.Globalization;
using AndroidApp = Android.App.Application;

namespace Kivo;

[BroadcastReceiver(Enabled = true, Exported = false)]
public sealed class ShoppingReminderReceiver : BroadcastReceiver
{
	private const int NotificationId = 4402;

	public override void OnReceive(Context? context, Intent? intent)
	{
		if (context is null || intent?.Action != AndroidShoppingReminderScheduler.ReminderAction)
		{
			return;
		}

		EnsureCulture();
		EnsureNotificationChannel(context);
		ShowNotification(context);
		RescheduleNextWeek(context, intent);
	}

	private static void ShowNotification(Context context)
	{
#pragma warning disable CA1416, CA1422
		Intent launchIntent = context.PackageManager?.GetLaunchIntentForPackage(context.PackageName ?? string.Empty)
			?? new Intent(context, typeof(MainActivity));
		launchIntent.SetFlags(ActivityFlags.ClearTop | ActivityFlags.SingleTop);

		PendingIntentFlags pendingFlags = PendingIntentFlags.UpdateCurrent;
		if (Build.VERSION.SdkInt >= BuildVersionCodes.M)
		{
			pendingFlags |= PendingIntentFlags.Immutable;
		}

		PendingIntent? contentIntent = PendingIntent.GetActivity(context, 0, launchIntent, pendingFlags);
		Notification.Builder builder = Build.VERSION.SdkInt >= BuildVersionCodes.O
			? new Notification.Builder(context, AndroidShoppingReminderScheduler.ReminderChannelId)
			: new Notification.Builder(context);

		Notification notification = builder
			.SetSmallIcon(Resource.Mipmap.appicon)
			.SetContentTitle(LocalizationResourceManager.Instance["Reminder_NotificationTitle"])
			.SetContentText(LocalizationResourceManager.Instance["Reminder_NotificationText"])
			.SetContentIntent(contentIntent)
			.SetAutoCancel(true)
			.Build();

		NotificationManager? notificationManager = context.GetSystemService(Context.NotificationService) as NotificationManager;
		notificationManager?.Notify(NotificationId, notification);
#pragma warning restore CA1416, CA1422
	}

	private static void RescheduleNextWeek(Context context, Intent intent)
	{
		long triggerTicks = intent.GetLongExtra(AndroidShoppingReminderScheduler.ExtraTriggerUtc, 0);
		if (triggerTicks <= 0)
		{
			return;
		}

		DateTime previousLocal = new DateTime(triggerTicks, DateTimeKind.Utc).ToLocalTime();
		AndroidShoppingReminderScheduler.Schedule(context, previousLocal.AddDays(7));
	}

	private static void EnsureNotificationChannel(Context context)
	{
#pragma warning disable CA1416
		if (Build.VERSION.SdkInt < BuildVersionCodes.O)
		{
			return;
		}

		NotificationChannel channel = new(
			AndroidShoppingReminderScheduler.ReminderChannelId,
			AndroidShoppingReminderScheduler.ReminderChannelName,
			NotificationImportance.Default)
		{
			Description = LocalizationResourceManager.Instance["Reminder_ChannelDescription"]
		};

		NotificationManager? notificationManager = AndroidApp.Context.GetSystemService(Context.NotificationService) as NotificationManager;
		notificationManager?.CreateNotificationChannel(channel);
#pragma warning restore CA1416
	}

	private static void EnsureCulture()
	{
		try
		{
			string? saved = Preferences.Default.Get("app_language_code", string.Empty);
			string code = string.IsNullOrWhiteSpace(saved) ? CultureInfo.CurrentUICulture.TwoLetterISOLanguageName : saved.Trim();
			string lang = code.Length >= 2 ? code[..2] : code;
			CultureInfo culture = CultureInfo.GetCultureInfo(lang);
			CultureInfo.DefaultThreadCurrentCulture = culture;
			CultureInfo.DefaultThreadCurrentUICulture = culture;
			CultureInfo.CurrentCulture = culture;
			CultureInfo.CurrentUICulture = culture;
			LocalizationResourceManager.Instance.CurrentCulture = culture;
		}
		catch
		{
			// Best-effort: notifications can still be shown in the device language.
		}
	}
}
