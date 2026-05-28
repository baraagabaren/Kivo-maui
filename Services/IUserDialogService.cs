namespace Kivo;

public interface IUserDialogService
{
	Task<bool> ConfirmAsync(string title, string message, string accept, string cancel);
	Task<string?> PromptAsync(string title, string message, string initialValue, string accept, string cancel, int maxLength = 64, Keyboard? keyboard = null);
	Task AlertAsync(string title, string message, string cancel);
}

