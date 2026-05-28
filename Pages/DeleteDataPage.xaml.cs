using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Storage;

namespace Kivo.Pages;

public partial class DeleteDataPage : ContentPage
{
    private readonly IKivoStore store;
    private readonly IShoppingReminderScheduler reminderScheduler;

    public DeleteDataPage()
    {
        InitializeComponent();
        store = IPlatformApplication.Current!.Services.GetRequiredService<IKivoStore>();
        reminderScheduler = IPlatformApplication.Current!.Services.GetRequiredService<IShoppingReminderScheduler>();
    }

    private async void OnDeleteClicked(object? sender, EventArgs e)
    {
        bool confirm = await DisplayAlertAsync(
            T("DeleteData_ConfirmTitle"),
            T("DeleteData_ConfirmMessage"),
            T("Common_Delete"),
            T("Common_Cancel"));
        if (!confirm)
        {
            return;
        }

        reminderScheduler.Cancel();
        store.ClearAllData();
        Preferences.Clear();

        await DisplayAlertAsync(T("DeleteData_DeletedTitle"), T("DeleteData_DeletedMessage"), T("Common_OK"));
        if (Navigation.ModalStack.Count > 0)
        {
            await Navigation.PopModalAsync();
            return;
        }

        await Navigation.PopAsync();
    }

    private static string T(string key) => LocalizationResourceManager.Instance[key];
}
