
using Pillstacular.Services;

namespace Pillstacular.Views;

public partial class SettingsPage : ContentPage
{
    private readonly CsvBackupService _backupService;
    private bool _busy;

    public SettingsPage(CsvBackupService backupService)
    {
        InitializeComponent();
        _backupService = backupService;
    }

    private async void OnBackClicked(
        object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }

    private async void OnExportTapped(
        object? sender, TappedEventArgs e)
    {
        if (_busy)
            return;

        _busy = true;

        try
        {
            string temporaryPath =
                await _backupService.ExportAsync();

            if (DeviceInfo.Platform == DevicePlatform.WinUI)
            {
                string downloads = Path.Combine(
                    Environment.GetFolderPath(
                        Environment.SpecialFolder.UserProfile),
                    "Downloads");

                Directory.CreateDirectory(downloads);

                string destination = Path.Combine(
                    downloads,
                    Path.GetFileName(temporaryPath));

                File.Move(temporaryPath, destination);

                await DisplayAlertAsync(
                    "Export Complete",
                    $"Your ZIP backup was saved to:\n{destination}\n\n" +
                    "It contains Medications.csv, IntakeHistory.csv, " +
                    "and Schedules.csv.\n\n" +
                    "Keep the ZIP private because it contains " +
                    "medication information.",
                    "OK");
            }
            else
            {
                // Android: let the user choose where to save/share.
                await Share.Default.RequestAsync(
                    new ShareFileRequest
                    {
                        Title = "Save Pillstacular Backup",
                        File = new ShareFile(
                            temporaryPath, "application/zip")
                    });
            }
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "Export Failed",
                ex.Message,
                "OK");
        }
        finally
        {
            _busy = false;
        }
    }

    private async void OnImportTapped(
        object? sender, TappedEventArgs e)
    {
        if (_busy)
            return;

        _busy = true;

        try
        {
            var file = await FilePicker.Default.PickAsync(
                new PickOptions
                {
                    PickerTitle =
                        "Choose a Pillstacular ZIP backup",

                    FileTypes = new FilePickerFileType(
                        new Dictionary<
                            DevicePlatform,
                            IEnumerable<string>>
                        {
                            {
                                DevicePlatform.WinUI,
                                new[] { ".zip" }
                            },
                            {
                                DevicePlatform.Android,
                                new[] { "application/zip" }
                            }
                        })
                });

            if (file == null)
                return;

            bool confirmed = await DisplayAlertAsync(
                "Replace All Data?",
                "Importing this ZIP will replace all current " +
                "medications, schedules, and intake history.\n\n" +
                "Export your current data first if you want " +
                "to keep it.\n\n" +
                "Do you want to continue?",
                "Replace Data",
                "Cancel");

            if (!confirmed)
                return;

            await using var stream =
                await file.OpenReadAsync();

            var result =
                await _backupService.ImportAsync(stream);

            await DisplayAlertAsync(
                "Import Complete",
                $"Successfully restored:\n\n" +
                $"Medications: {result.medications}\n" +
                $"Schedules: {result.schedules}\n" +
                $"Intake entries: {result.entries}\n\n" +
                "Reopen the other pages to see the restored data.",
                "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "Import Failed",
                ex.Message,
                "OK");
        }
        finally
        {
            _busy = false;
        }
    }
}
