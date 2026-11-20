
using CommunityToolkit.Mvvm.ComponentModel;

namespace Pillstacular.ViewModel;

public partial class ReminderTimeItem : ObservableObject
{
    [ObservableProperty]
    private TimeSpan time = new(8, 0, 0);
}
