using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using DevPilot.Core.Breaks;
using DevPilot.Core.Interfaces;
using DevPilot.Core.Rehab;
using DevPilot.Models;
using DevPilot.UI.Breaks;
using DevPilot.UI.Mvvm;

namespace DevPilot.UI.ViewModels;

/// <summary>The Rehab page: the shared sheet, the check-ins, the back-feel note and the last days of the shared journal.</summary>
public sealed class RehabViewModel : ObservableObject
{
    private readonly IConfigStore _config;
    private string _painSaved = string.Empty;
    private string _journalStatus = string.Empty;
    private bool _loading;

    public RehabViewModel(IConfigStore config, BreakController controller)
    {
        _config = config;
        Controller = controller;
        SyncRehabCommand = new RelayCommand(() => { Controller.SyncRehab(); RefreshJournal(); });
        RefreshCommand = new RelayCommand(() => { RefreshJournal(); RefreshToday(); RefreshSummaries(); });
        OpenMorningCommand = new RelayCommand(() => CheckinStatus = Controller.OpenCheckin(false));
        OpenEveningCommand = new RelayCommand(() => CheckinStatus = Controller.OpenCheckin(true));
        SetPainCommand = new RelayCommand((object? p) =>
        {
            var score = p is int i ? i : int.TryParse(p?.ToString(), out var n) ? n : 0;
            Controller.AddPainNote(score);
            PainSaved = BreakText.Get(Settings.Language, "painSaved", score);
            BuildLocalPain();
            if (Settings.Rehab.Enabled) RefreshJournal();
        });
        Controller.HistoryChanged += (_, _) => Application.Current?.Dispatcher.BeginInvoke(BuildLocalPain);
        _config.Changed += (_, _) => Application.Current?.Dispatcher.BeginInvoke(() =>
        {
            OnPropertyChanged(nameof(PainTitle));
            OnPropertyChanged(nameof(PainHint));
            OnPropertyChanged(nameof(AlarmTitle));
            OnPropertyChanged(nameof(AlarmText));
            BuildExercises();
        });
        BuildExercises();
        BuildLocalPain();
        RefreshJournal();
        RefreshToday();
        RefreshSummaries();
    }

    public BreakController Controller { get; }
    public BreakSettings Settings => _config.Current.Breaks;

    public ICommand SyncRehabCommand { get; }
    public ICommand RefreshCommand { get; }
    public ICommand SetPainCommand { get; }
    public ICommand OpenMorningCommand { get; }
    public ICommand OpenEveningCommand { get; }
    private string _checkinStatus = string.Empty;
    public string CheckinStatus { get => _checkinStatus; private set => Set(ref _checkinStatus, value); }

    /// <summary>Called by the page with the typed secret; it is stored encrypted and never shown again.</summary>
    public void SaveRehabSecret(string secret) => Controller.SaveRehabSecret(secret);

    public IReadOnlyList<int> PainScores { get; } = Enumerable.Range(0, 11).ToList();
    public string PainSaved { get => _painSaved; private set => Set(ref _painSaved, value); }
    public string PainTitle => BreakText.Get(Settings.Language, "painTitle");
    public string PainHint => BreakText.Get(Settings.Language, "painHint");
    public string AlarmTitle => BreakText.Get(Settings.Language, "alarmTitle");
    public string AlarmText => BreakText.Get(Settings.Language, "alarmText");

    /// <summary>Pain notes kept on this computer, by day.</summary>
    public ObservableCollection<string> PainDays { get; } = [];

    /// <summary>The desk exercises of the sheet that rehab breaks rotate through; each can be switched off.</summary>
    public ObservableCollection<BreakExercise> DeskExercises { get; } = [];
    private string _duplicateText = string.Empty;
    public string DuplicateText { get => _duplicateText; private set => Set(ref _duplicateText, value); }
    public bool HasDuplicates => _duplicateText.Length > 0;
    private ICommand? _hideDuplicates;
    public ICommand HideDuplicatesCommand => _hideDuplicates ??= new RelayCommand(() =>
    {
        foreach (var d in RehabSheet.GeneralDuplicates(Settings)) d.Enabled = false;
        _config.Touch(ConfigArea.Breaks);
        BuildExercises();
    });
    private string _exerciseSummary = string.Empty;
    public string ExerciseSummary { get => _exerciseSummary; private set => Set(ref _exerciseSummary, value); }

    private void BuildExercises()
    {
        var wanted = Settings.Rehab.DeskPool.Select(id => Settings.Exercises.FirstOrDefault(e => e.Id == id)).OfType<BreakExercise>().ToList();
        if (!wanted.SequenceEqual(DeskExercises))
        {
            DeskExercises.Clear();
            foreach (var e in wanted) DeskExercises.Add(e);
        }
        int others = Settings.Exercises.Count(e => e.Id.StartsWith(RehabSheet.IdPrefix, StringComparison.Ordinal)) - wanted.Count;
        var dupes = RehabSheet.GeneralDuplicates(Settings);
        DuplicateText = dupes.Count == 0 ? string.Empty
            : $"{dupes.Count} general exercise(s) show the same animation as one from the sheet: {string.Join(", ", dupes.Select(d => d.Name))}.";
        OnPropertyChanged(nameof(HasDuplicates));
        ExerciseSummary = wanted.Count == 0
            ? "No exercises yet: switch on the sheet above and press Sync now."
            : $"{wanted.Count} exercises rotate through the breaks" + (others > 0 ? $" · {others} more from the sheet are not used (switch on \u201cInclude bed and standing exercises\u201d and sync)" : string.Empty);
    }

    /// <summary>Today's medicine doses and physio package, each tickable; read from the journal so phone ticks show here.</summary>
    public ObservableCollection<TodayItemVM> TodayItems { get; } = [];
    private string _todayStatus = string.Empty;
    public string TodayStatus { get => _todayStatus; private set => Set(ref _todayStatus, value); }
    private bool _todayLoading;

    public void RefreshToday()
    {
        if (_todayLoading) return;
        if (!Settings.Rehab.Enabled) { TodayItems.Clear(); TodayStatus = "Switch on the shared rehab sheet above to see today's list."; return; }
        _todayLoading = true;
        TodayStatus = "Reading today…";
        Task.Run(() =>
        {
            var items = Controller.FetchRehabToday();
            Application.Current?.Dispatcher.BeginInvoke(() =>
            {
                _todayLoading = false;
                if (items is null) { TodayStatus = "Today's list could not be read (offline, or the address and secret are not set)."; return; }
                TodayItems.Clear();
                foreach (var i in items) TodayItems.Add(new TodayItemVM(i, Controller));
                int open = items.Count(i => i.State == TodayState.Open);
                TodayStatus = items.Count == 0 ? "Nothing planned in the sheet for today." : $"{items.Count - open} of {items.Count} done · read {DateTime.Now:HH:mm}";
            });
        });
    }

    // ── Summaries written by the sheet's assistant ───────────────────────
    public ObservableCollection<RehabSummary> Summaries { get; } = [];
    private string _summaryStatus = string.Empty;
    public string SummaryStatus { get => _summaryStatus; private set => Set(ref _summaryStatus, value); }
    private bool _summaryLoading;
    private ICommand? _askDaily, _askWeekly;
    public ICommand AskDailySummaryCommand => _askDaily ??= new RelayCommand(() => AskSummary(false));
    public ICommand AskWeeklySummaryCommand => _askWeekly ??= new RelayCommand(() => AskSummary(true));

    private void AskSummary(bool weekly)
    {
        if (!Settings.Rehab.Enabled) { SummaryStatus = "Switch on the shared rehab sheet above first."; return; }
        SummaryStatus = "Asking…";
        Task.Run(() =>
        {
            var r = Controller.RequestRehabSummary(weekly);
            Application.Current?.Dispatcher.BeginInvoke(() => SummaryStatus = r == "ok"
                ? "Asked. The summary appears here after the sheet has written it; press Refresh in a few minutes."
                : r == "offline" ? "No connection: ask again when you are online." : r);
        });
    }

    public void RefreshSummaries()
    {
        if (_summaryLoading) return;
        if (!Settings.Rehab.Enabled) { Summaries.Clear(); return; }
        _summaryLoading = true;
        Task.Run(() =>
        {
            var items = Controller.FetchRehabSummaries();
            Application.Current?.Dispatcher.BeginInvoke(() =>
            {
                _summaryLoading = false;
                if (items is null) { SummaryStatus = "Summaries could not be read (offline, or the address and secret are not set)."; return; }
                Summaries.Clear();
                foreach (var s in items.Take(8)) Summaries.Add(s);
                if (SummaryStatus.StartsWith("Summaries could not")) SummaryStatus = string.Empty;
                if (items.Count == 0) SummaryStatus = "No summaries yet.";
            });
        });
    }

    // ── A new exercise of your own, added to the sheet ───────────────────
    public string NewName { get => _newName; set => Set(ref _newName, value); }
    public string NewHow { get => _newHow; set => Set(ref _newHow, value); }
    public bool NewBed { get => _newBed; set => Set(ref _newBed, value); }
    public bool NewStanding { get => _newStanding; set => Set(ref _newStanding, value); }
    public bool NewDesk { get => _newDesk; set => Set(ref _newDesk, value); }
    public string NewStatus { get => _newStatus; private set => Set(ref _newStatus, value); }
    private string _newName = string.Empty, _newHow = string.Empty, _newStatus = string.Empty;
    private bool _newBed, _newStanding, _newDesk = true;
    private ICommand? _addExercise;
    public ICommand AddExerciseCommand => _addExercise ??= new RelayCommand(() =>
    {
        if (!Settings.Rehab.Enabled) { NewStatus = "Switch on the shared rehab sheet above first."; return; }
        if (string.IsNullOrWhiteSpace(NewName)) { NewStatus = "Write a name."; return; }
        var ctx = new List<string>();
        if (NewBed) ctx.Add("pat");
        if (NewStanding) ctx.Add("picioare");
        if (NewDesk) ctx.Add("birou");
        var name = NewName; var how = NewHow;
        NewStatus = "Saving…";
        Task.Run(() =>
        {
            var r = Controller.AddRehabExercise(name, how, ctx);
            Application.Current?.Dispatcher.BeginInvoke(() =>
            {
                NewStatus = r == "ok" ? "Added to the sheet. Press Sync now to bring it into the library (it shows as extra, not validated by the physio)."
                    : r == "offline" ? "No connection: add it again when you are online." : r;
                if (r == "ok") { NewName = string.Empty; NewHow = string.Empty; }
            });
        });
    });

    /// <summary>The last days of the shared journal (phone and laptops together).</summary>
    public ObservableCollection<string> JournalDays { get; } = [];
    public string JournalStatus { get => _journalStatus; private set => Set(ref _journalStatus, value); }

    public void BuildLocalPain()
    {
        PainDays.Clear();
        foreach (var d in Controller.Pain.Recent(DateTime.Now, 7)) PainDays.Add(PainLog.Describe(d, Settings.Language));
    }

    /// <summary>Reads the shared journal in the background and fills <see cref="JournalDays"/> on the UI thread.</summary>
    public void RefreshJournal()
    {
        if (_loading) return;
        if (!Settings.Rehab.Enabled) { JournalDays.Clear(); JournalStatus = "Switch on the shared rehab sheet above to see the journal here."; return; }
        _loading = true;
        JournalStatus = "Reading the journal…";
        Task.Run(() =>
        {
            var days = Controller.FetchRehabDays();
            Application.Current?.Dispatcher.BeginInvoke(() =>
            {
                _loading = false;
                if (days is null) { JournalStatus = "The journal could not be read (offline, or the address and secret are not set)."; return; }
                JournalDays.Clear();
                foreach (var d in days) JournalDays.Add(RehabJournal.Describe(d));
                JournalStatus = days.Count == 0 ? "No entries in the last 7 days." : $"Last 7 days · read {DateTime.Now:HH:mm}";
            });
        });
    }
}

/// <summary>One line of today's list. Pressing a button writes to the journal at once and shows the new state.</summary>
public sealed class TodayItemVM : ObservableObject
{
    private readonly BreakController _controller;
    private TodayState _state;

    public TodayItemVM(TodayItem item, BreakController controller)
    {
        Item = item;
        _controller = controller;
        _state = item.State;
        DoneCommand = new RelayCommand(() => Set(TodayState.Done));
        PartialCommand = new RelayCommand(() => Set(TodayState.Partial));
        SkipCommand = new RelayCommand(() => Set(TodayState.Skipped));
    }

    public TodayItem Item { get; }
    public string Title => Item.Title;
    public bool IsMedicine => Item.IsMedicine;
    public bool IsExercise => !Item.IsMedicine;
    public bool IsOpen => _state == TodayState.Open;
    public string StateText => _state switch { TodayState.Done => Item.IsMedicine ? "taken" : "done", TodayState.Partial => "partly", TodayState.Skipped => "skipped", _ => string.Empty };
    public ICommand DoneCommand { get; }
    public ICommand PartialCommand { get; }
    public ICommand SkipCommand { get; }

    private void Set(TodayState state)
    {
        if (_state != TodayState.Open) return;
        _controller.RecordToday(Item, state);
        _state = state;
        OnPropertyChanged(nameof(IsOpen));
        OnPropertyChanged(nameof(StateText));
    }
}
