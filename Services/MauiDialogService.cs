namespace Kivo;

public sealed class MauiDialogService : IUserDialogService
{
	public Task AlertAsync(string title, string message, string cancel)
	{
		return GetPage().DisplayAlertAsync(title, message, cancel);
	}

	public Task<bool> ConfirmAsync(string title, string message, string accept, string cancel)
	{
		return GetPage().DisplayAlertAsync(title, message, accept, cancel);
	}

	public Task<string?> PromptAsync(string title, string message, string initialValue, string accept, string cancel, int maxLength = 64, Keyboard? keyboard = null)
	{
		return GetPage().DisplayPromptAsync(title, message, accept, cancel, initialValue, maxLength, keyboard);
	}

	private static Page GetPage()
	{
		Page? root = Application.Current?.Windows.FirstOrDefault()?.Page;
		if (root is null)
		{
			throw new InvalidOperationException("No MainPage available for dialogs.");
		}

		if (root is NavigationPage navigationPage && navigationPage.CurrentPage is not null)
		{
			return navigationPage.CurrentPage;
		}

		return root;
	}
}
