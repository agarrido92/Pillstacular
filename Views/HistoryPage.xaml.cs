
using Pillstacular.Services;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Pillstacular.Views;

public partial class HistoryPage : ContentPage
{
    private const uint AnimationDuration = 260;
    private const double CalendarRowHeight = 48;
    private const double CalendarRowSpacing = 3;
    private const double CalendarExtraHeight = 52;

    private readonly DatabaseService _database;
    private readonly List<HistoryEntry> _allHistory = new();
    private readonly ObservableCollection<HistoryDay> _timelineDays = new();

    private DateTime _selectedDate = DateTime.Today;
    private DateTime _displayedMonth =
        new(DateTime.Today.Year, DateTime.Today.Month, 1);

    private HistoryDay? _highlightedDay;
    private bool _isAnimating;
    private bool _timelineOpen;
    private bool _positioningTimeline;

    public HistoryPage(DatabaseService database)
    {
        InitializeComponent();

        _database = database;
        TimelineList.ItemsSource = _timelineDays;

        RenderCalendar();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadHistoryAsync();
    }

    private Color GetThemeColor(string key)
    {
        return (Color)Application.Current!.Resources[key];
    }

    private async Task LoadHistoryAsync()
    {
        try
        {
            var history = new List<HistoryEntry>();
            var medications = await _database.GetMedicationsAsync();

            foreach (var medication in medications)
            {
                var entries =
                    await _database.GetEntriesAsync(medication.Id);

                foreach (var entry in entries)
                {
                    history.Add(new HistoryEntry
                    {
                        MedicationName = medication.Name,

                        NicknameDisplay =
                            medication.Nickname ?? string.Empty,

                        QuantityDisplay =
                            $"Quantity taken: {entry.QuantityTaken:g}",

                        TakenAtDisplay =
                            entry.TakenAt.ToString("h:mm tt"),

                        TakenAt = entry.TakenAt
                    });
                }
            }

            _allHistory.Clear();
            _allHistory.AddRange(history);

            BuildTimeline();
            RenderCalendar();

            if (_timelineOpen)
                ScrollToSelectedDate();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "Unable to Load History",
                ex.Message,
                "OK");
        }
    }

    private static int GetWeekCount(DateTime month)
    {
        var firstDay =
            new DateTime(month.Year, month.Month, 1);

        int leadingDays = (int)firstDay.DayOfWeek;

        int daysInMonth = DateTime.DaysInMonth(
            month.Year, month.Month);

        return (int)Math.Ceiling(
            (leadingDays + daysInMonth) / 7.0);
    }

    private static double GetCalendarHeight(DateTime month)
    {
        int rows = GetWeekCount(month);

        return rows * CalendarRowHeight
            + (rows - 1) * CalendarRowSpacing;
    }

    private double GetPanelHeight(DateTime month)
    {
        return GetCalendarHeight(month) + CalendarExtraHeight;
    }

    private void RenderCalendar()
    {
        MonthTitle.Text =
            _displayedMonth.ToString("MMMM yyyy");

        BuildCalendar(CalendarDays, _displayedMonth);

        CalendarViewport.HeightRequest =
            GetCalendarHeight(_displayedMonth);

        if (!_timelineOpen)
        {
            CalendarPanel.HeightRequest =
                GetPanelHeight(_displayedMonth);
        }

        CalendarDays.TranslationX = 0;
        IncomingCalendarDays.TranslationX = 0;
        IncomingCalendarDays.IsVisible = false;

        MonthTitle.TranslationX = 0;
        IncomingMonthTitle.TranslationX = 0;
        IncomingMonthTitle.IsVisible = false;
    }

    private void BuildCalendar(Grid calendar, DateTime month)
    {
        calendar.Children.Clear();
        calendar.RowDefinitions.Clear();

        var firstDay =
            new DateTime(month.Year, month.Month, 1);

        int leadingDays = (int)firstDay.DayOfWeek;
        int numberOfRows = GetWeekCount(month);
        int totalCells = numberOfRows * 7;

        DateTime firstVisibleDate =
            firstDay.AddDays(-leadingDays);

        for (int row = 0; row < numberOfRows; row++)
        {
            calendar.RowDefinitions.Add(new RowDefinition
            {
                Height = new GridLength(CalendarRowHeight)
            });
        }

        var datesWithEntries = _allHistory
            .Select(item => item.TakenAt.Date)
            .ToHashSet();

        var purple = GetThemeColor("PillPurple");
        var deep = GetThemeColor("PillDeep");

        for (int position = 0; position < totalCells; position++)
        {
            DateTime date = firstVisibleDate.AddDays(position);

            int row = position / 7;
            int column = position % 7;

            bool isCurrentMonth =
                date.Year == month.Year &&
                date.Month == month.Month;

            bool isSelected = date == _selectedDate;
            bool isToday = date == DateTime.Today;
            bool hasEntries = datesWithEntries.Contains(date);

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
                    VerticalOptions = LayoutOptions.Center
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

        var purple = GetThemeColor("PillPurple");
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

    private void ScrollToSelectedDate()
    {
        int index = -1;

        for (int i = 0; i < _timelineDays.Count; i++)
        {
            if (_timelineDays[i].Date == _selectedDate)
            {
                index = i;
                break;
            }
        }

        if (index < 0)
            return;

        _positioningTimeline = true;

        TimelineList.Dispatcher.DispatchDelayed(
            TimeSpan.FromMilliseconds(120),
            () =>
            {
                TimelineList.ScrollTo(
                    index,
                    position: ScrollToPosition.Start,
                    animate: false);

                HighlightDate(_selectedDate);

                TimelineList.Dispatcher.DispatchDelayed(
                    TimeSpan.FromMilliseconds(150),
                    () => _positioningTimeline = false);
            });
    }

    private async Task SelectDateAsync(DateTime date)
    {
        if (_isAnimating)
            return;

        DateTime targetMonth =
            new DateTime(date.Year, date.Month, 1);

        if (targetMonth != _displayedMonth)
        {
            await AnimateToMonthAsync(targetMonth, date);
        }
        else
        {
            _selectedDate = date;
            RenderCalendar();
        }

        HighlightDate(date);
        ScrollToSelectedDate();

        await CollapseCalendarAsync();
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

    private async Task CollapseCalendarAsync()
    {
        if (_isAnimating || _timelineOpen)
            return;

        _isAnimating = true;

        try
        {
            double startHeight =
                GetPanelHeight(_displayedMonth);

            await AnimatePanelHeightAsync(
                startHeight,
                0);

            _timelineOpen = true;

            ExpandedHeader.IsVisible = false;
            CompactHeader.IsVisible = true;

            TimelineMonthTitle.Text =
                _selectedDate.ToString("MMMM yyyy");

            ScrollToSelectedDate();
        }
        finally
        {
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
        }
        finally
        {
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
                CalendarDays.TranslateTo(
                    -direction * calendarWidth,
                    0,
                    AnimationDuration,
                    Easing.CubicInOut),

                IncomingCalendarDays.TranslateTo(
                    0,
                    0,
                    AnimationDuration,
                    Easing.CubicInOut),

                MonthTitle.TranslateTo(
                    -direction * titleWidth,
                    0,
                    AnimationDuration,
                    Easing.CubicInOut),

                IncomingMonthTitle.TranslateTo(
                    0,
                    0,
                    AnimationDuration,
                    Easing.CubicInOut)
            );

            _displayedMonth = targetMonth;
            _selectedDate = targetDate;

            RenderCalendar();
            HighlightDate(targetDate);
            ScrollToSelectedDate();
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

        DateTime targetMonth =
            _displayedMonth.AddMonths(offset);

        DateTime targetDate = new DateTime(
            targetMonth.Year,
            targetMonth.Month,
            1);

        await AnimateToMonthAsync(targetMonth, targetDate);
    }

    public class HistoryEntry
    {
        public DateTime TakenAt { get; set; }

        public string MedicationName { get; set; } =
            string.Empty;

        public string NicknameDisplay { get; set; } =
            string.Empty;

        public bool HasNickname =>
            !string.IsNullOrWhiteSpace(NicknameDisplay);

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
