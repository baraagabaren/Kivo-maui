namespace Kivo;

public interface IShoppingReminderScheduler
{
	Task<ShoppingReminderScheduleResult> ScheduleWeeklyAsync(DayOfWeek dayOfWeek, TimeSpan time);
	void Cancel();
}

public sealed record ShoppingReminderScheduleResult(bool Scheduled, DateTime? NextReminder, string Message);
