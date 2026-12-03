using Pillstacular.Views;

namespace Pillstacular.Services;

public sealed class ScheduledIntakeNavigationService
{
    private readonly ScheduledDoseService _scheduledDoses;
    private readonly SemaphoreSlim _navigationLock = new(1, 1);

    public ScheduledIntakeNavigationService(
        ScheduledDoseService scheduledDoses)
    {
        _scheduledDoses = scheduledDoses;
    }

    public async Task<bool> OpenAsync(PendingScheduledDose dose)
    {
        if (!await _navigationLock.WaitAsync(0))
            return false;

        try
        {
            if (!_scheduledDoses.CanOpenScheduledIntake(dose))
                return false;

            var window = Application.Current?.Windows.FirstOrDefault();

            if (window?.Page is null)
                return false;

            var navigation = window.Page.Navigation;

            if (navigation.ModalStack.Any(page =>
                page is ScheduledIntakePage ||
                page is NavigationPage navPage &&
                navPage.CurrentPage is ScheduledIntakePage))
            {
                return false;
            }

            var intakePage = new ScheduledIntakePage(
                dose,
                _scheduledDoses);

            await navigation.PushModalAsync(intakePage, false);

            _scheduledDoses.MarkPromptShown(dose);

            return true;
        }
        finally
        {
            _navigationLock.Release();
        }
    }
}