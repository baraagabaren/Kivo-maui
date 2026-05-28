using Android.App;
using Android.Content;
using Android.OS;
using Microsoft.Maui.ApplicationModel;
using AndroidApp = Android.App.Application;

namespace Kivo;

public sealed class AndroidShoppingReminderScheduler : IShoppingReminderScheduler
{
	internal const string ReminderAction = "com.kivo.prototype.SHOPPING_REMINDER";
	internal const string ReminderChannelId = "shopping_reminders";
	internal static string ReminderChannelName => LocalizationResourceManager.Instance["Reminder_ChannelName"];
	internal const string ExtraTriggerUtc = "trigger_utc";
	private const int ReminderRequestCode = 4401;

	public async Task<ShoppingReminderScheduleResult> ScheduleWeeklyAsync(DayOfWeek dayOfWeek, TimeSpan time)
	{
		PermissionStatus permissionStatus = await Permissions.RequestAsync<Permissions.PostNotifications>();
		if (permissionStatus != PermissionStatus.Granted)
		{
			return new ShoppingReminderScheduleResult(false, null, LocalizationResourceManager.Instance["Reminder_NotificationsNotAllowed"]);
		}

		DateTime nextReminder = GetNextReminder(dayOfWeek, time);
		Schedule(AndroidApp.Context, nextReminder);
		string when = nextReminder.ToString("dddd h:mm tt", System.Globalization.CultureInfo.CurrentCulture);
		string message = string.Format(
			System.Globalization.CultureInfo.CurrentCulture,
			LocalizationResourceManager.Instance["Reminder_SetForFormat"],
			when);
		return new ShoppingReminderScheduleResult(true, nextReminder, message);
	}

	public void Cancel()
	{
		AlarmManager? alarmManager = AndroidApp.Context.GetSystemService(Context.AlarmService) as AlarmManager;
		alarmManager?.Cancel(CreatePendingIntent(AndroidApp.Context, DateTime.MinValue, PendingIntentFlags.CancelCurrent));
	}

	internal static void Schedule(Context context, DateTime triggerAt)
	{
#pragma warning disable CA1416
		AlarmManager? alarmManager = context.GetSystemService(Context.AlarmService) as AlarmManager;
		if (alarmManager is null)
		{
			return;
		}

		long triggerMillis = new DateTimeOffset(triggerAt).ToUnixTimeMilliseconds();
		PendingIntent pendingIntent = CreatePendingIntent(context, triggerAt, PendingIntentFlags.UpdateCurrent);

		if (Build.VERSION.SdkInt >= BuildVersionCodes.M)
		{
			alarmManager.SetAndAllowWhileIdle(AlarmType.RtcWakeup, triggerMillis, pendingIntent);
			return;
		}

		alarmManager.Set(AlarmType.RtcWakeup, triggerMillis, pendingIntent);
#pragma warning restore CA1416
	}

	internal static DateTime GetNextReminder(DayOfWeek dayOfWeek, TimeSpan time)
	{
		DateTime now = DateTime.Now;
		DateTime candidate = now.Date.Add(time);
		int daysToAdd = ((int)dayOfWeek - (int)now.DayOfWeek + 7) % 7;
		candidate = candidate.AddDays(daysToAdd);

		if (candidate <= now)
		{
			candidate = candidate.AddDays(7);
		}

		return candidate;
	}

	private static PendingIntent CreatePendingIntent(Context context, DateTime triggerAt, PendingIntentFlags flags)
	{
#pragma warning disable CA1416
		Intent intent = new(context, typeof(ShoppingReminderReceiver));
		intent.SetAction(ReminderAction);
		intent.PutExtra(ExtraTriggerUtc, triggerAt.ToUniversalTime().Ticks);

		PendingIntentFlags immutableFlags = flags;
		if (Build.VERSION.SdkInt >= BuildVersionCodes.M)
		{
			immutableFlags |= PendingIntentFlags.Immutable;
		}

		return PendingIntent.GetBroadcast(context, ReminderRequestCode, intent, immutableFlags)
			?? throw new InvalidOperationException("Could not create shopping reminder intent.");
#pragma warning restore CA1416
	}
}
