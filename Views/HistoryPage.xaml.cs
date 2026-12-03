using Pillstacular.Services;
using Pillstacular.Models;
using System.Globalization;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Pillstacular.Views;

public partial class HistoryPage : ContentPage
{
    private readonly DatabaseService _database;

    private readonly ObservableCollection<HistoryDay> _timelineDays = new();
    private readonly List<HistoryEntry> _allHistory = new();
    private readonly HashSet<DateTime> _datesWithEntries = new();

    private DateTime _selectedDate = DateTime.Today;
    private DateTime _displayedMonth = new(
        DateTime.Today.Year,
        DateTime.Today.Month,
        1);

    private HistoryDay? _highlightedDay;

    private bool _timelineOpen;
    private bool _isAnimating;
    private bool _positioningTimeline;

    private int _initialPositionVersion;

    private const uint AnimationDuration = 220;
    private const double CalendarRowHeight = 37;
    private const double CalendarRowSpacing = 3;
    private const double CalendarTopHeight = 37;
    private const double CalendarBottomMargin = 12;
    private const double CalendarRowGap = 10;

    public HistoryPage(DatabaseService database)
    {
        InitializeComponent();

        _database = database;

        TimelineList.ItemsSource = _timelineDays;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await LoadHistoryAsync();
    }

    private async Task LoadHistoryAsync()
    {
        _allHistory.Clear();
        _datesWithEntries.Clear();

        var medications = await _database.GetMedicationsAsync();

        foreach (var medication in medications)
        {
            var entries = await _database.GetEntriesAsync(
                medication.Id);

            string primaryName =
                !string.IsNullOrWhiteSpace(medication.Nickname)
                    ? medication.Nickname
                    : medication.Name;

            string secondaryName =
                !string.IsNullOrWhiteSpace(medication.Nickname)
                    ? medication.Name
                    : string.Empty;

            foreach (var entry in entries)
            {
                _datesWithEntries.Add(entry.TakenAt.Date);

                _allHistory.Add(new HistoryEntry
                {
                    EntryId = entry.Id,
                    MedicationId = medication.Id,
                    QuantityTaken = entry.QuantityTaken,
                    PrimaryName = primaryName,
                    SecondaryName = secondaryName,
                    QuantityDisplay =
                        $"{entry.QuantityTaken:G} taken",
                    TakenAtDisplay =
                        entry.TakenAt.ToString("h:mm tt"),
                    TakenAt = entry.TakenAt
                });
            }
        }

        _allHistory.Sort(
            (left, right) =>
                left.TakenAt.CompareTo(right.TakenAt));

        BuildTimeline();
        RenderCalendar();

        PositionTimelineAfterLoad();
    }

    private Color GetThemeColor(string key)
    {
        if (Application.Current?.Resources.TryGetValue(
                key, out object? resource) == true &&
            resource is Color color)
        {
            return color;
        }

        return Colors.Black;
    }

    private int GetCalendarRowCount(DateTime month)
    {
        int firstDayOffset =
            (int)new DateTime(
                month.Year,
                month.Month,
                1).DayOfWeek;

        int daysInMonth =
            DateTime.DaysInMonth(month.Year, month.Month);

        return (int)Math.Ceiling(
            (firstDayOffset + daysInMonth) / 7.0);
    }

    private double GetCalendarHeight(DateTime month)
    {
        int rows = GetCalendarRowCount(month);

        return rows * CalendarRowHeight +
               (rows - 1) * CalendarRowSpacing;
    }

    private double GetPanelHeight(DateTime month)
    {
        return CalendarTopHeight +
               CalendarRowGap +
               GetCalendarHeight(month) +
               CalendarBottomMargin;
    }

    private void RenderCalendar()
    {
        MonthTitle.Text =
            _displayedMonth.ToString("MMMM yyyy");

        TimelineMonthTitle.Text =
            _selectedDate.ToString("MMMM yyyy");

        BuildCalendar(CalendarDays, _displayedMonth);

        double calendarHeight =
            GetCalendarHeight(_displayedMonth);

        CalendarViewport.HeightRequest = calendarHeight;

        CalendarPanel.HeightRequest =
            _timelineOpen
                ? 0
                : GetPanelHeight(_displayedMonth);
    }

    private void BuildCalendar(
        Grid calendar,
        DateTime month)
    {
        calendar.Children.Clear();
        calendar.RowDefinitions.Clear();

        int rowCount = GetCalendarRowCount(month);

        for (int row = 0; row < rowCount; row++)
        {
            calendar.RowDefinitions.Add(
                new RowDefinition
                {
                    Height = new GridLength(
                        CalendarRowHeight)
                });
        }

        DateTime firstDay = new(
            month.Year,
            month.Month,
            1);

        int firstDayOffset = (int)firstDay.DayOfWeek;

        DateTime firstVisibleDate =
            firstDay.AddDays(-firstDayOffset);

        var purple = GetThemeColor("PillPurple");
        var deep = GetThemeColor("PillDeep");

        for (int index = 0;
             index < rowCount * 7;
             index++)
        {
            DateTime date =
                firstVisibleDate.AddDays(index);

            int row = index / 7;
            int column = index % 7;

            bool isCurrentMonth =
                date.Month == month.Month &&
                date.Year == month.Year;

            bool isSelected =
                date.Date == _selectedDate.Date;

            bool isToday =
                date.Date == DateTime.Today;

            bool hasEntries =
                _datesWithEntries.Contains(date.Date);

            var dayContainer = new Grid
            {
                RowDefinitions =
                {
                    new RowDefinition
                    {
                        Height = new GridLength(29)
                    },
                    new RowDefinition
                    {
                        Height = new GridLength(8)
                    }
                },

                RowSpacing = 0,
                Padding = new Thickness(1),

                BackgroundColor = isSelected
                    ? purple
                    : Colors.Transparent
            };

            var dayLabel = new Label
            {
                Text = date.Day.ToString(),
                FontSize = 14,

                FontAttributes = isSelected || isToday
                    ? FontAttributes.Bold
                    : FontAttributes.None,

                TextColor = isSelected
                    ? Colors.White
                    : isCurrentMonth
                        ? deep
                        : deep.WithAlpha(0.35f),

                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center
            };

            dayContainer.Add(dayLabel);
            Grid.SetRow(dayLabel, 0);

            if (hasEntries)
            {
                var dot = new Border
                {
                    WidthRequest = 6,
                    HeightRequest = 6,

                    BackgroundColor = isSelected
                        ? Colors.White
                        : isCurrentMonth
                            ? purple
                            : purple.WithAlpha(0.35f),

                    StrokeThickness = 0,

                    StrokeShape =
                        new Microsoft.Maui.Controls.Shapes.RoundRectangle
                        {
                            CornerRadius = new CornerRadius(3)
                        },

                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center,
                    TranslationY = -4
                };

                dayContainer.Add(dot);
                Grid.SetRow(dot, 1);
            }

            DateTime selectedDay = date;

            var tap = new TapGestureRecognizer();

            tap.Tapped += async (sender, args) =>
            {
                await SelectDateAsync(selectedDay);
            };

            dayContainer.GestureRecognizers.Add(tap);

            var dayBorder = new Border
            {
                StrokeThickness =
                    isToday && !isSelected ? 1 : 0,

                Stroke = new SolidColorBrush(
                    isToday && !isSelected
                        ? purple
                        : Colors.Transparent),

                StrokeShape =
                    new Microsoft.Maui.Controls.Shapes.RoundRectangle
                    {
                        CornerRadius = new CornerRadius(12)
                    },

                Content = dayContainer
            };

            AutomationProperties.SetName(
                dayBorder,
                $"{date:dddd, MMMM d, yyyy}" +
                (hasEntries
                    ? ", medication intake recorded"
                    : ""));

            calendar.Add(dayBorder);
            Grid.SetRow(dayBorder, row);
            Grid.SetColumn(dayBorder, column);
        }
    }

    private void BuildTimeline()
    {
        _timelineDays.Clear();
        _highlightedDay = null;

        var entriesByDate = _allHistory
            .GroupBy(item => item.TakenAt.Date)
            .ToDictionary(
                group => group.Key,
                group => group
                    .OrderBy(item => item.TakenAt)
                    .ToList());

        DateTime firstDate = _selectedDate.AddYears(-1);
        DateTime lastDate = _selectedDate.AddYears(1);

        if (entriesByDate.Count > 0)
        {
            DateTime earliest = entriesByDate.Keys.Min();
            DateTime latest = entriesByDate.Keys.Max();

            if (earliest < firstDate)
                firstDate = earliest;

            if (latest > lastDate)
                lastDate = latest;
        }

        var deep = GetThemeColor("PillDeep");

        for (DateTime date = firstDate;
             date <= lastDate;
             date = date.AddDays(1))
        {
            entriesByDate.TryGetValue(date, out var entries);

            _timelineDays.Add(new HistoryDay
            {
                Date = date,
                DayOfWeek =
                    date.ToString("ddd").ToUpperInvariant(),
                DayNumber = date.Day.ToString(),
                FullDate = date.ToString("MMMM d, yyyy"),
                Entries = entries ?? new List<HistoryEntry>(),
                DateBackground = Colors.Transparent,
                DateTextColor = deep
            });
        }

        HighlightDate(_selectedDate);
    }

    private void HighlightDate(DateTime date)
    {
        var day = _timelineDays
            .FirstOrDefault(item => item.Date == date);

        if (day == null)
            return;

        if (_highlightedDay != null &&
            _highlightedDay != day)
        {
            _highlightedDay.DateBackground =
                Colors.Transparent;

            _highlightedDay.DateTextColor =
                GetThemeColor("PillDeep");
        }

        day.DateBackground = GetThemeColor("PillPurple");
        day.DateTextColor = Colors.White;

        _highlightedDay = day;
        _selectedDate = date;

        TimelineMonthTitle.Text =
            date.ToString("MMMM yyyy");
    }

    private int GetSelectedDateIndex()
    {
        for (int i = 0; i < _timelineDays.Count; i++)
        {
            if (_timelineDays[i].Date == _selectedDate)
                return i;
        }

        return -1;
    }

    private void PositionTimelineImmediately()
    {
        int index = GetSelectedDateIndex();

        if (index < 0)
            return;

        _positioningTimeline = true;

        TimelineList.ScrollTo(
            index,
            position: ScrollToPosition.Start,
            animate: false);

        HighlightDate(_timelineDays[index].Date);
    }

    private void PositionTimelineAfterLoad()
    {
        int index = GetSelectedDateIndex();

        if (index < 0)
            return;

        int version = ++_initialPositionVersion;

        _positioningTimeline = true;

        TimelineList.Dispatcher.DispatchDelayed(
            TimeSpan.FromMilliseconds(100),
            () =>
            {
                if (version != _initialPositionVersion ||
                    index >= _timelineDays.Count ||
                    _isAnimating)
                {
                    return;
                }

                TimelineList.ScrollTo(
                    index,
                    position: ScrollToPosition.Start,
                    animate: false);

                HighlightDate(_timelineDays[index].Date);
                _positioningTimeline = false;
            });
    }

    private async Task SelectDateAsync(DateTime date)
    {
        if (_isAnimating)
            return;

        // Cancel pending initial-load positioning.
        _initialPositionVersion++;

        DateTime targetMonth =
            new DateTime(date.Year, date.Month, 1);

        // The calendar's own month navigation remains animated.
        if (targetMonth != _displayedMonth)
        {
            await AnimateToMonthAsync(targetMonth, date);
        }
        else
        {
            _selectedDate = date;
            HighlightDate(date);
        }

        // Begin collapse without waiting for timeline positioning.
        await CollapseCalendarAsync(date);
    }

    private Task AnimatePanelHeightAsync(
        double from,
        double to)
    {
        var completion = new TaskCompletionSource<bool>();

        var animation = new Animation(
            value => CalendarPanel.HeightRequest = value,
            from,
            to,
            Easing.CubicInOut);

        animation.Commit(
            CalendarPanel,
            "CalendarPanelHeight",
            16,
            AnimationDuration,
            Easing.Linear,
            (value, cancelled) =>
            {
                CalendarPanel.HeightRequest = to;
                completion.TrySetResult(true);
            });

        return completion.Task;
    }

    private async Task CollapseCalendarAsync(DateTime date)
    {
        if (_isAnimating || _timelineOpen)
            return;

        _isAnimating = true;
        _positioningTimeline = true;

        try
        {
            _selectedDate = date;
            HighlightDate(date);

            double startHeight =
                GetPanelHeight(_displayedMonth);

            // Start the visual transition first.
            Task collapseAnimation =
                AnimatePanelHeightAsync(startHeight, 0);

            // Reposition the timeline while the calendar is collapsing.
            // No 200ms waits or repeated scroll calls.
            Dispatcher.Dispatch(() =>
            {
                PositionTimelineImmediately();
            });

            await collapseAnimation;

            _timelineOpen = true;

            ExpandedHeader.IsVisible = false;
            CompactHeader.IsVisible = true;

            TimelineMonthTitle.Text =
                _selectedDate.ToString("MMMM yyyy");
        }
        finally
        {
            _positioningTimeline = false;
            _isAnimating = false;
        }
    }

    private async void OnExpandCalendarTapped(
        object? sender,
        TappedEventArgs e)
    {
        if (_isAnimating || !_timelineOpen)
            return;

        _isAnimating = true;
        _positioningTimeline = true;

        try
        {
            _displayedMonth = new DateTime(
                _selectedDate.Year,
                _selectedDate.Month,
                1);

            _timelineOpen = false;

            RenderCalendar();

            double expandedHeight =
                GetPanelHeight(_displayedMonth);

            CalendarPanel.HeightRequest = 0;

            CompactHeader.IsVisible = false;
            ExpandedHeader.IsVisible = true;

            await AnimatePanelHeightAsync(
                0,
                expandedHeight);

            PositionTimelineImmediately();
        }
        finally
        {
            _positioningTimeline = false;
            _isAnimating = false;
        }
    }

    private void OnTimelineScrolled(
        object? sender,
        ItemsViewScrolledEventArgs e)
    {
        if (!_timelineOpen ||
            _positioningTimeline ||
            _isAnimating)
        {
            return;
        }

        int index = e.FirstVisibleItemIndex;

        if (index < 0 || index >= _timelineDays.Count)
            return;

        DateTime visibleDate = _timelineDays[index].Date;

        if (visibleDate != _selectedDate)
            HighlightDate(visibleDate);
    }

    private async Task AnimateToMonthAsync(
        DateTime targetMonth,
        DateTime targetDate)
    {
        if (_isAnimating)
            return;

        _isAnimating = true;

        try
        {
            int direction =
                targetMonth > _displayedMonth ? 1 : -1;

            double calendarWidth = CalendarViewport.Width;

            if (calendarWidth <= 0)
                calendarWidth = 300;

            double titleWidth = MonthTitleViewport.Width;

            if (titleWidth <= 0)
                titleWidth = calendarWidth;

            DateTime oldMonth = _displayedMonth;

            BuildCalendar(IncomingCalendarDays, targetMonth);

            double oldHeight = GetCalendarHeight(oldMonth);
            double newHeight = GetCalendarHeight(targetMonth);

            CalendarViewport.HeightRequest =
                Math.Max(oldHeight, newHeight);

            CalendarPanel.HeightRequest =
                Math.Max(
                    GetPanelHeight(oldMonth),
                    GetPanelHeight(targetMonth));

            IncomingCalendarDays.IsVisible = true;
            IncomingCalendarDays.TranslationX =
                direction * calendarWidth;

            CalendarDays.TranslationX = 0;

            IncomingMonthTitle.Text =
                targetMonth.ToString("MMMM yyyy");

            IncomingMonthTitle.IsVisible = true;
            IncomingMonthTitle.TranslationX =
                direction * titleWidth;

            MonthTitle.TranslationX = 0;

            await Task.WhenAll(
                CalendarDays.TranslateToAsync(
                    -direction * calendarWidth,
                    0,
                    AnimationDuration,
                    Easing.CubicInOut),

                IncomingCalendarDays.TranslateToAsync(
                    0,
                    0,
                    AnimationDuration,
                    Easing.CubicInOut),

                MonthTitle.TranslateToAsync(
                    -direction * titleWidth,
                    0,
                    AnimationDuration,
                    Easing.CubicInOut),

                IncomingMonthTitle.TranslateToAsync(
                    0,
                    0,
                    AnimationDuration,
                    Easing.CubicInOut)
            );

            _displayedMonth = targetMonth;
            _selectedDate = targetDate;

            RenderCalendar();
            HighlightDate(targetDate);

            if (!_timelineOpen)
                PositionTimelineImmediately();
        }
        finally
        {
            CalendarDays.TranslationX = 0;
            IncomingCalendarDays.TranslationX = 0;
            IncomingCalendarDays.IsVisible = false;

            MonthTitle.TranslationX = 0;
            IncomingMonthTitle.TranslationX = 0;
            IncomingMonthTitle.IsVisible = false;

            _isAnimating = false;
        }
    }

    private async void OnPreviousMonthClicked(
        object? sender,
        EventArgs e)
    {
        await ChangeMonthAsync(-1);
    }

    private async void OnNextMonthClicked(
        object? sender,
        EventArgs e)
    {
        await ChangeMonthAsync(1);
    }

    private async Task ChangeMonthAsync(int offset)
    {
        if (_isAnimating)
            return;

        _initialPositionVersion++;

        DateTime targetMonth =
            _displayedMonth.AddMonths(offset);

        DateTime targetDate = new DateTime(
            targetMonth.Year,
            targetMonth.Month,
            1);

        await AnimateToMonthAsync(targetMonth, targetDate);
    }

    private async void OnEditEntryClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: HistoryEntry item })
            return;

        try
        {
            string? quantityText = await DisplayPromptAsync(
                "Edit intake", "Quantity taken:",
                "Next", "Cancel", keyboard: Keyboard.Numeric,
                initialValue: item.QuantityTaken.ToString("G", CultureInfo.CurrentCulture));

            if (quantityText == null)
                return;

            if (!double.TryParse(quantityText, NumberStyles.Float,
                    CultureInfo.CurrentCulture, out double quantity) ||
                !double.IsFinite(quantity) || quantity <= 0)
            {
                await DisplayAlertAsync("Invalid quantity",
                    "Enter a positive number.", "OK");
                return;
            }

            string? dateText = await DisplayPromptAsync(
                "Edit intake", "Date (YYYY-MM-DD):",
                "Next", "Cancel", initialValue: item.TakenAt.ToString("yyyy-MM-dd"));

            if (dateText == null)
                return;

            if (!DateTime.TryParseExact(dateText, "yyyy-MM-dd",
                    CultureInfo.InvariantCulture, DateTimeStyles.None,
                    out DateTime date))
            {
                await DisplayAlertAsync("Invalid date",
                    "Use YYYY-MM-DD.", "OK");
                return;
            }

            string? timeText = await DisplayPromptAsync(
                "Edit intake", "Time (HH:mm, 24-hour):",
                "Save", "Cancel", initialValue: item.TakenAt.ToString("HH:mm"));

            if (timeText == null)
                return;

            if (!TimeSpan.TryParseExact(timeText, @"hh\:mm",
                    CultureInfo.InvariantCulture, out TimeSpan time) ||
                time >= TimeSpan.FromDays(1))
            {
                await DisplayAlertAsync("Invalid time",
                    "Use HH:mm (00:00–23:59).", "OK");
                return;
            }

            await _database.SaveEntryAsync(new MedicationEntry
            {
                Id = item.EntryId,
                MedicationId = item.MedicationId,
                QuantityTaken = quantity,
                TakenAt = date.Add(time)
            });

            _selectedDate = date;
            _displayedMonth = new DateTime(date.Year, date.Month, 1);
            await LoadHistoryAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Unable to edit intake", ex.Message, "OK");
        }
    }

    private async void OnDeleteEntryClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: HistoryEntry item })
            return;

        bool confirmed = await DisplayAlertAsync(
            "Delete intake", "Delete this recorded intake?",
            "Delete", "Cancel");

        if (!confirmed)
            return;

        try
        {
            await _database.DeleteEntryAsync(item.EntryId);
            await LoadHistoryAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Unable to delete intake", ex.Message, "OK");
        }
    }

    public class HistoryEntry
    {
        public int EntryId { get; set; }
        public int MedicationId { get; set; }
        public double QuantityTaken { get; set; }
        public DateTime TakenAt { get; set; }

        public string PrimaryName { get; set; } =
            string.Empty;

        public string SecondaryName { get; set; } =
            string.Empty;

        public bool HasSecondaryName =>
            !string.IsNullOrWhiteSpace(SecondaryName);

        public string QuantityDisplay { get; set; } =
            string.Empty;

        public string TakenAtDisplay { get; set; } =
            string.Empty;
    }

    public class HistoryDay : INotifyPropertyChanged
    {
        private Color _dateBackground = Colors.Transparent;
        private Color _dateTextColor = Colors.Black;

        public DateTime Date { get; set; }

        public string DayOfWeek { get; set; } =
            string.Empty;

        public string DayNumber { get; set; } =
            string.Empty;

        public string FullDate { get; set; } =
            string.Empty;

        public List<HistoryEntry> Entries { get; set; } =
            new();

        public bool IsEmpty => Entries.Count == 0;

        public bool HasEntries => Entries.Count > 0;

        public Color DateBackground
        {
            get => _dateBackground;
            set
            {
                if (_dateBackground == value)
                    return;

                _dateBackground = value;
                OnPropertyChanged();
            }
        }

        public Color DateTextColor
        {
            get => _dateTextColor;
            set
            {
                if (_dateTextColor == value)
                    return;

                _dateTextColor = value;
                OnPropertyChanged();
            }
        }

        public event PropertyChangedEventHandler?
            PropertyChanged;

        protected void OnPropertyChanged(
            [CallerMemberName] string? name = null)
        {
            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(name));
        }
    }
}
