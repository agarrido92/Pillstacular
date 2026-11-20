
namespace Pillstacular.ViewModel;

public class RecentIntakeItem
{
    public DateTime TakenAt { get; set; }
    public string MedicationName { get; set; } = string.Empty;
    public string QuantityDisplay { get; set; } = string.Empty;
    public string TakenAtDisplay { get; set; } = string.Empty;
    public string ElapsedTime { get; set; } = string.Empty;
}
