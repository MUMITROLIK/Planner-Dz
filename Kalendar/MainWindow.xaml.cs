using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Kalendar;

public partial class MainWindow : Window
{
    private const int MinYear = 1970;
    private const int MaxYear = 2170;

    private static readonly CultureInfo UkrainianCulture = new("uk-UA");
    private static readonly string NotesFilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Kalendar",
        "notes.json");

    private readonly Dictionary<string, string> _notes = LoadNotes();

    private DateTime _shownMonth;
    private DateTime? _selectedDate;
    private bool _isUpdatingControls;

    public MainWindow()
    {
        InitializeComponent();
        FillMonthAndYearLists();

        var today = DateTime.Today;
        var startYear = Math.Clamp(today.Year, MinYear, MaxYear);
        _shownMonth = new DateTime(startYear, today.Month, 1);
        _selectedDate = new DateTime(startYear, today.Month, today.Day);

        ShowCalendar();
        ShowSelectedDateNote();
    }

    private void PreviousButton_Click(object sender, RoutedEventArgs e)
    {
        if (_shownMonth.Year == MinYear && _shownMonth.Month == 1)
        {
            return;
        }

        _shownMonth = _shownMonth.AddMonths(-1);
        ShowCalendar();
    }

    private void NextButton_Click(object sender, RoutedEventArgs e)
    {
        if (_shownMonth.Year == MaxYear && _shownMonth.Month == 12)
        {
            return;
        }

        _shownMonth = _shownMonth.AddMonths(1);
        ShowCalendar();
    }

    private void MonthComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        ChangeMonthFromSelection();
    }

    private void YearComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        ChangeMonthFromSelection();
    }

    private void SaveNoteButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedDate is not DateTime selectedDate)
        {
            return;
        }

        var key = GetDateKey(selectedDate);
        var note = NoteTextBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(note))
        {
            _notes.Remove(key);
        }
        else
        {
            _notes[key] = note;
        }

        SaveNotes();
        ShowCalendar();
        NoteStatusText.Text = "Готово ✓";
    }

    private void DeleteNoteButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedDate is not DateTime selectedDate)
        {
            return;
        }

        _notes.Remove(GetDateKey(selectedDate));
        NoteTextBox.Clear();
        SaveNotes();
        ShowCalendar();
        NoteStatusText.Text = "Видалено";
    }

    private void FillMonthAndYearLists()
    {
        for (var month = 1; month <= 12; month++)
        {
            MonthComboBox.Items.Add(UkrainianCulture.TextInfo.ToTitleCase(
                UkrainianCulture.DateTimeFormat.MonthNames[month - 1]));
        }

        for (var year = MinYear; year <= MaxYear; year++)
        {
            YearComboBox.Items.Add(year);
        }
    }

    private void ChangeMonthFromSelection()
    {
        if (_isUpdatingControls
            || MonthComboBox.SelectedIndex < 0
            || YearComboBox.SelectedItem is not int selectedYear)
        {
            return;
        }

        _shownMonth = new DateTime(selectedYear, MonthComboBox.SelectedIndex + 1, 1);
        ShowCalendar();
    }

    private void ShowCalendar()
    {
        CalendarGrid.Children.Clear();

        MonthTitle.Text = UkrainianCulture.TextInfo.ToTitleCase(
            _shownMonth.ToString("MMMM yyyy", UkrainianCulture));
        UpdateSelectedMonthAndYear();

        var daysInMonth = DateTime.DaysInMonth(_shownMonth.Year, _shownMonth.Month);
        var firstDayOffset = GetMondayBasedOffset(_shownMonth.DayOfWeek);

        for (var i = 0; i < firstDayOffset; i++)
        {
            CalendarGrid.Children.Add(CreateEmptyCell());
        }

        for (var day = 1; day <= daysInMonth; day++)
        {
            CalendarGrid.Children.Add(CreateDayCell(day));
        }

        while (CalendarGrid.Children.Count < 42)
        {
            CalendarGrid.Children.Add(CreateEmptyCell());
        }

        PreviousButton.IsEnabled = !(_shownMonth.Year == MinYear && _shownMonth.Month == 1);
        NextButton.IsEnabled = !(_shownMonth.Year == MaxYear && _shownMonth.Month == 12);
    }

    private void UpdateSelectedMonthAndYear()
    {
        _isUpdatingControls = true;
        MonthComboBox.SelectedIndex = _shownMonth.Month - 1;
        YearComboBox.SelectedItem = _shownMonth.Year;
        _isUpdatingControls = false;
    }

    private void SelectDate(DateTime date)
    {
        _selectedDate = date;
        ShowSelectedDateNote();
        ShowCalendar();
    }

    private void ShowSelectedDateNote()
    {
        if (_selectedDate is not DateTime selectedDate)
        {
            SelectedDateTitle.Text = "Оберіть день";
            NoteTextBox.Clear();
            NoteTextBox.IsEnabled = false;
            SaveNoteButton.IsEnabled = false;
            DeleteNoteButton.IsEnabled = false;
            return;
        }

        SelectedDateTitle.Text = selectedDate.ToString("d MMMM yyyy", UkrainianCulture);
        NoteTextBox.Text = _notes.GetValueOrDefault(GetDateKey(selectedDate), string.Empty);
        NoteTextBox.IsEnabled = true;
        SaveNoteButton.IsEnabled = true;
        DeleteNoteButton.IsEnabled = true;
        NoteStatusText.Text = string.Empty;
    }

    private static int GetMondayBasedOffset(DayOfWeek dayOfWeek)
    {
        return dayOfWeek == DayOfWeek.Sunday ? 6 : (int)dayOfWeek - 1;
    }

    private static string GetDateKey(DateTime date)
    {
        return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    private static Dictionary<string, string> LoadNotes()
    {
        try
        {
            if (!File.Exists(NotesFilePath))
            {
                return [];
            }

            var json = File.ReadAllText(NotesFilePath);
            return JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? [];
        }
        catch
        {
            return [];
        }
    }

    private void SaveNotes()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(NotesFilePath)!);

        var json = JsonSerializer.Serialize(_notes, new JsonSerializerOptions
        {
            WriteIndented = true
        });

        File.WriteAllText(NotesFilePath, json);
    }

    private Border CreateEmptyCell()
    {
        return new Border
        {
            Margin = new Thickness(4),
            Background = Brushes.Transparent
        };
    }

    private Border CreateDayCell(int day)
    {
        var cellDate = new DateTime(_shownMonth.Year, _shownMonth.Month, day);
        var isToday = cellDate == DateTime.Today;
        var isSelected = _selectedDate == cellDate;
        var hasNote = _notes.ContainsKey(GetDateKey(cellDate));

        var dayText = new TextBlock
        {
            Text = day.ToString(UkrainianCulture),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            FontSize = 18,
            FontWeight = isToday || isSelected ? FontWeights.Bold : FontWeights.Normal,
            Foreground = isSelected || isToday
                ? Brushes.White
                : new SolidColorBrush(Color.FromRgb(31, 41, 55))
        };

        var noteMarker = new TextBlock
        {
            Text = hasNote ? "●" : string.Empty,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, 4, 8, 0),
            FontSize = 11,
            Foreground = isSelected || isToday
                ? Brushes.White
                : new SolidColorBrush(Color.FromRgb(29, 78, 216))
        };

        var content = new Grid();
        content.Children.Add(dayText);
        content.Children.Add(noteMarker);

        var cell = new Border
        {
            Margin = new Thickness(4),
            CornerRadius = new CornerRadius(6),
            Background = GetCellBackground(isToday, isSelected),
            BorderBrush = isSelected
                ? new SolidColorBrush(Color.FromRgb(17, 24, 39))
                : new SolidColorBrush(Color.FromRgb(229, 231, 235)),
            BorderThickness = isSelected ? new Thickness(2) : new Thickness(1),
            Child = content,
            Cursor = Cursors.Hand,
            ToolTip = hasNote ? "є запис" : "немає записів"
        };

        cell.MouseLeftButtonDown += (_, _) => SelectDate(cellDate);

        return cell;
    }

    private static Brush GetCellBackground(bool isToday, bool isSelected)
    {
        if (isSelected)
        {
            return new SolidColorBrush(Color.FromRgb(31, 41, 55));
        }

        if (isToday)
        {
            return new SolidColorBrush(Color.FromRgb(29, 78, 216));
        }

        return Brushes.White;
    }
}
