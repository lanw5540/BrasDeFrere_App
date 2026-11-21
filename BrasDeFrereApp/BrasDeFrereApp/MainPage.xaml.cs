using System.Globalization;
using BrasDeFrereApp.Models;
using BrasDeFrereApp.Pages;
using BrasDeFrereApp.Services;
using Microsoft.Maui.Controls.Shapes;

namespace BrasDeFrereApp;

public partial class MainPage : ContentPage
{
    private static readonly CultureInfo FrenchCulture = new("fr-CA");

    private readonly JobStorageService _storageService;
    private List<MovingJob> _allJobs = new();
    private DateTime _displayedMonth = new(DateTime.Today.Year, DateTime.Today.Month, 1);
    private DateTime _selectedDate = DateTime.Today;

    public MainPage(JobStorageService storageService)
    {
        InitializeComponent();
        _storageService = storageService;
        _storageService.DataChanged += OnStorageDataChanged;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadDataAndRefreshAsync();
    }

    private void OnStorageDataChanged(object? sender, EventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(async () => await LoadDataAndRefreshAsync());
    }

    private async Task LoadDataAndRefreshAsync()
    {
        _allJobs = await _storageService.GetJobsAsync();
        RenderCalendar();
        RenderSelectedDayJobs();
    }

    private void RenderCalendar()
    {
        var monthTitle = _displayedMonth.ToString("MMMM yyyy", FrenchCulture);
        MonthYearLabel.Text = char.ToUpper(monthTitle[0], FrenchCulture) + monthTitle[1..];

        CalendarGrid.Children.Clear();

        var firstOfMonth = new DateTime(_displayedMonth.Year, _displayedMonth.Month, 1);
        // Lundi = 0 ... Dimanche = 6
        int offset = ((int)firstOfMonth.DayOfWeek + 6) % 7;
        var gridStart = firstOfMonth.AddDays(-offset);

        var jobCountByDate = _allJobs
            .GroupBy(j => j.Date.Date)
            .ToDictionary(g => g.Key, g => g.Count());

        var isDark = Application.Current?.RequestedTheme == AppTheme.Dark;
        var primaryColor = GetColor("Primary", Colors.DarkBlue);
        var accentColor = GetColor("Accent", Colors.OrangeRed);
        var mutedText = GetColor(isDark ? "MutedTextDark" : "MutedTextLight", Colors.Gray);
        var normalText = isDark ? Colors.White : GetColor("Gray900", Colors.Black);

        for (int index = 0; index < 42; index++)
        {
            var cellDate = gridStart.AddDays(index);
            int row = index / 7;
            int col = index % 7;

            bool isCurrentMonth = cellDate.Month == _displayedMonth.Month && cellDate.Year == _displayedMonth.Year;
            bool isSelected = cellDate.Date == _selectedDate.Date;
            bool isToday = cellDate.Date == DateTime.Today;
            jobCountByDate.TryGetValue(cellDate.Date, out int jobCount);

            Color bgColor = Colors.Transparent;
            Color strokeColor = Colors.Transparent;
            double strokeThickness = 0;

            if (isSelected)
            {
                bgColor = primaryColor;
            }
            else if (isToday)
            {
                strokeColor = accentColor;
                strokeThickness = 1.5;
            }

            var dayLabel = new Label
            {
                Text = cellDate.Day.ToString(),
                FontSize = 14,
                FontAttributes = (isSelected || isToday) ? FontAttributes.Bold : FontAttributes.None,
                HorizontalOptions = LayoutOptions.Fill,
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center,
                LineBreakMode = LineBreakMode.NoWrap,
                TextColor = isSelected
                    ? Colors.White
                    : (isCurrentMonth ? normalText : mutedText.WithAlpha(0.45f))
            };

            var cellContent = new Grid
            {
                RowDefinitions = new RowDefinitionCollection
                {
                    new RowDefinition(GridLength.Star),
                    new RowDefinition(new GridLength(16))
                },
                HorizontalOptions = LayoutOptions.Fill,
                VerticalOptions = LayoutOptions.Fill
            };
            cellContent.Add(dayLabel, 0, 0);

            if (jobCount > 0)
            {
                var badge = new Border
                {
                    BackgroundColor = accentColor,
                    StrokeThickness = 0,
                    StrokeShape = new RoundRectangle { CornerRadius = 6 },
                    Padding = new Thickness(5, 0),
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center,
                    Content = new Label
                    {
                        Text = jobCount > 9 ? "9+" : jobCount.ToString(),
                        FontSize = 10,
                        FontAttributes = FontAttributes.Bold,
                        TextColor = Colors.White,
                        LineBreakMode = LineBreakMode.NoWrap,
                        HorizontalTextAlignment = TextAlignment.Center,
                        VerticalTextAlignment = TextAlignment.Center
                    }
                };
                cellContent.Add(badge, 0, 1);
            }

            var cellBorder = new Border
            {
                HeightRequest = 48,
                BackgroundColor = bgColor,
                Stroke = strokeColor,
                StrokeThickness = strokeThickness,
                StrokeShape = new RoundRectangle { CornerRadius = 10 },
                Padding = new Thickness(0, 4, 0, 3),
                Content = cellContent
            };

            var tapDate = cellDate.Date;
            var tapGesture = new TapGestureRecognizer();
            tapGesture.Tapped += (_, _) => OnCalendarDayTapped(tapDate);
            cellBorder.GestureRecognizers.Add(tapGesture);

            CalendarGrid.Add(cellBorder, col, row);
        }
    }

    private void OnCalendarDayTapped(DateTime tappedDate)
    {
        _selectedDate = tappedDate.Date;

        if (_selectedDate.Month != _displayedMonth.Month || _selectedDate.Year != _displayedMonth.Year)
        {
            _displayedMonth = new DateTime(_selectedDate.Year, _selectedDate.Month, 1);
        }

        RenderCalendar();
        RenderSelectedDayJobs();
    }

    private void RenderSelectedDayJobs()
    {
        var dateText = _selectedDate.ToString("dddd d MMMM yyyy", FrenchCulture);
        SelectedDateLabel.Text = char.ToUpper(dateText[0], FrenchCulture) + dateText[1..];

        var dayJobs = _allJobs
            .Where(j => j.Date.Date == _selectedDate.Date)
            .OrderBy(j => j.StartTime)
            .ToList();

        BindableLayout.SetItemsSource(JobsListLayout, dayJobs);

        bool hasJobs = dayJobs.Count > 0;
        JobsListLayout.IsVisible = hasJobs;
        EmptyStateCard.IsVisible = !hasJobs;

        if (hasJobs)
        {
            double totalWeight = dayJobs.Sum(j => j.TotalWeightKg);
            double totalVolume = dayJobs.Sum(j => j.TotalVolumeM3);
            decimal totalPrice = dayJobs.Sum(j => j.DisplayedAmount);
            DayStatsLabel.Text = totalVolume > 0
                ? $"{dayJobs.Count} job{(dayJobs.Count > 1 ? "s" : "")} • {totalWeight:0.#} kg • {totalVolume:0.##} m³ • {totalPrice:0.00} $"
                : $"{dayJobs.Count} job{(dayJobs.Count > 1 ? "s" : "")} • {totalWeight:0.#} kg • {totalPrice:0.00} $";
        }
        else
        {
            DayStatsLabel.Text = "0 job planifiée";
        }
    }

    private void OnPreviousMonthClicked(object? sender, EventArgs e)
    {
        _displayedMonth = _displayedMonth.AddMonths(-1);
        RenderCalendar();
    }

    private void OnNextMonthClicked(object? sender, EventArgs e)
    {
        _displayedMonth = _displayedMonth.AddMonths(1);
        RenderCalendar();
    }

    private void OnTodayClicked(object? sender, EventArgs e)
    {
        _selectedDate = DateTime.Today;
        _displayedMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        RenderCalendar();
        RenderSelectedDayJobs();
    }

    private async void OnAddJobClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(JobDetailPage), new Dictionary<string, object>
        {
            ["SelectedDate"] = _selectedDate
        });
    }

    private async void OnJobTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is MovingJob job)
        {
            await Shell.Current.GoToAsync(nameof(JobDetailPage), new Dictionary<string, object>
            {
                ["JobId"] = job.Id.ToString()
            });
        }
    }

    private static Color GetColor(string key, Color fallback)
    {
        if (Application.Current?.Resources.TryGetValue(key, out var value) == true && value is Color color)
            return color;

        return fallback;
    }
}
