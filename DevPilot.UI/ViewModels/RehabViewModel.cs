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
        RefreshCommand = new RelayCommand(RefreshJournal);
        ApplyProgramCommand = new RelayCommand(() =>
        {
            var preset = RehabSheet.RebuildPreset(Settings);
            BreakCatalog.ApplyPreset(Settings, preset);
            _config.Touch(ConfigArea.Breaks);
            ProgramStatus = Settings.Rehab.DeskPool.Count == 0
                ? "No exercises yet: press Sync now first."
                : $"Rehab reminders are on: change position every {preset.Rules[0].EveryMinutes} min, exercise break every {preset.Rules[1].EveryMinutes} min ({preset.Rules[1].ExerciseIds.Count} exercises each, rotating).";
        });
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

    public ICommand ApplyProgramCommand { get; }
    private string _programStatus = string.Empty;
    public string ProgramStatus { get => _programStatus; private set => Set(ref _programStatus, value); }

    /// <summary>The desk exercises of the sheet that rehab breaks rotate through; each can be switched off.</summary>
    public ObservableCollection<BreakExercise> DeskExercises { get; } = [];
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
        ExerciseSummary = wanted.Count == 0
            ? "No exercises yet: switch on the sheet above and press Sync now."
            : $"{wanted.Count} for the desk or chair" + (others > 0 ? $" · {others} more from the sheet are for home (not used in breaks)" : string.Empty);
    }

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
