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

public sealed class BreakDayVM(BreakSettings s, IConfigStore config, int day, string label) : ObservableObject
{
    public string Label { get; } = label;

    public bool IsOn
    {
        get => s.WorkDays.Contains(day);
        set
        {
            if (value == IsOn) return;
            if (value) { s.WorkDays.Add(day); s.WorkDays.Sort(); }
            else s.WorkDays.Remove(day);
            config.Touch(ConfigArea.Breaks);
            OnPropertyChanged();
        }
    }
}

/// <summary>An exercise of the library, ticked or not for one reminder.</summary>
public sealed class ExerciseChoiceVM(BreakRule rule, BreakExercise exercise, IConfigStore config) : ObservableObject
{
    public string Name => string.IsNullOrWhiteSpace(exercise.Name) ? "(unnamed)" : exercise.Name;
    public string Detail => BreakPlan.Clock(TimeSpan.FromSeconds(exercise.DurationSeconds));

    public bool IsOn
    {
        get => rule.ExerciseIds.Contains(exercise.Id);
        set
        {
            if (value == IsOn) return;
            if (value) rule.ExerciseIds.Add(exercise.Id);
            else rule.ExerciseIds.Remove(exercise.Id);
            config.Touch(ConfigArea.Breaks);
            OnPropertyChanged();
        }
    }
}

public sealed class QuietDayVM(List<int> days, IConfigStore config, int day, string label) : ObservableObject
{
    public string Label { get; } = label;

    public bool IsOn
    {
        get => days.Contains(day);
        set
        {
            if (value == IsOn) return;
            if (value) { days.Add(day); days.Sort(); }
            else days.Remove(day);
            config.Touch(ConfigArea.Breaks);
            OnPropertyChanged();
        }
    }
}

public sealed class QuietPeriodVM
{
    public required QuietPeriod Period { get; init; }
    public required IReadOnlyList<QuietDayVM> Days { get; init; }
    public required ICommand RemoveCommand { get; init; }
}

public sealed class PauseAppVM
{
    public required PauseApp App { get; init; }
    public required ICommand RemoveCommand { get; init; }
}

public sealed record AnimationChoiceVM(string Id, string Name);

public sealed class BreakRuleVM
{
    public required BreakRule Rule { get; init; }
    public required ObservableCollection<ExerciseChoiceVM> Choices { get; init; }
    public required ICommand RemoveCommand { get; init; }
    public required ICommand TakeNowCommand { get; init; }
    public required ICommand TestCommand { get; init; }
}

public sealed class BreakExerciseVM : ObservableObject
{
    public required BreakExercise Exercise { get; init; }
    public required ICommand RemoveCommand { get; init; }
    public required Action<BreakExercise> EnabledChanged { get; init; }

    /// <summary>
    /// The animation of the exercise for the picker. A picker that has no list yet reports "nothing selected" (null);
    /// that must never wipe the stored animation, so null is ignored.
    /// </summary>
    public string AnimationId
    {
        get => Exercise.Animation ?? string.Empty;
        set
        {
            if (value is null || value == Exercise.Animation) return;
            Exercise.Animation = value;
            OnPropertyChanged();
        }
    }

    public IReadOnlyList<AnimationChoiceVM> Animations => BreaksViewModel.AnimationChoices;

    /// <summary>Off = left out of every reminder; the exercise and its ticks stay.</summary>
    public bool InProgram
    {
        get => Exercise.Enabled;
        set
        {
            if (value == Exercise.Enabled) return;
            Exercise.Enabled = value;
            OnPropertyChanged();
            EnabledChanged(Exercise);
        }
    }

    public string DirectionNote => Exercise.Direction switch
    {
        BreakCatalog.DirNeutral => "Spine: neutral (no bending either way)",
        BreakCatalog.DirExtension => "Spine: backward bending (extension). Only if your physiotherapist confirmed it suits you.",
        BreakCatalog.DirFlexion => "Spine: forward bending (flexion). Only if your physiotherapist confirmed it suits you.",
        _ => string.Empty,
    };
}

public sealed class BreakScreenVM(ScreenInfo screen, int index, BreakSettings s, IConfigStore config) : ObservableObject
{
    public string Label { get; } = screen.Label(index);
    public string Device => screen.DeviceName.Replace(@"\\.\", string.Empty);

    public bool Cover
    {
        get => !s.ExcludedMonitors.Contains(screen.DeviceName, StringComparer.OrdinalIgnoreCase);
        set
        {
            if (value == Cover) return;
            if (value) s.ExcludedMonitors.RemoveAll(m => string.Equals(m, screen.DeviceName, StringComparison.OrdinalIgnoreCase));
            else s.ExcludedMonitors.Add(screen.DeviceName);
            config.Touch(ConfigArea.Breaks);
            OnPropertyChanged();
        }
    }
}

public sealed record BreakPresetVM(BreakPreset Preset, bool BuiltIn)
{
    public string Name => BuiltIn ? Preset.Name : Preset.Name + " (mine)";
    public string Summary => string.Join(" · ", Preset.Rules.Select(r => $"{r.Name} {r.DurationMinutes} min every {r.EveryMinutes}"));
}

/// <summary>The Breaks page: the cockpit of the ergonomic reminders.</summary>
public sealed class BreaksViewModel : ObservableObject, IPage
{
    private readonly IConfigStore _config;
    private BreakPresetVM? _selectedPreset;
    private string _newPresetName = string.Empty;

    public BreakController Controller { get; }
    public ObservableCollection<BreakDayVM> Days { get; } = [];
    public ObservableCollection<BreakRuleVM> Rules { get; } = [];
    public ObservableCollection<BreakExerciseVM> Exercises { get; } = [];

    private BreakExerciseVM? _previewExercise;
    /// <summary>The exercise shown in the animation preview box (not saved).</summary>
    public BreakExerciseVM? PreviewExercise
    {
        get => _previewExercise;
        set
        {
            _previewExercise = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(PreviewSteps));
            OnPropertyChanged(nameof(PreviewAnimation));
            OnPropertyChanged(nameof(PreviewHasNoAnimation));
            OnPropertyChanged(nameof(PreviewDiagnostics));
        }
    }
    public string PreviewDiagnostics => PreviewExercise is null ? string.Empty
        : $"Exercise id: {PreviewExercise.Exercise.Id} · animation id: '{PreviewExercise.Exercise.Animation}' · {FigureAnimations.All.Count} animations in this build · build {typeof(BreaksViewModel).Assembly.GetName().Version} · settings seed {Settings.SeedVersion}/{BreakCatalog.CurrentSeed}";
    public string PreviewAnimation => PreviewExercise?.Exercise.Animation ?? string.Empty;
    public string PreviewSteps => PreviewExercise?.Exercise.Steps ?? string.Empty;
    public bool PreviewHasNoAnimation => PreviewExercise is not null && string.IsNullOrEmpty(PreviewExercise.Exercise.Animation);
    public ObservableCollection<BreakScreenVM> Screens { get; } = [];
    public ObservableCollection<BreakPresetVM> Presets { get; } = [];
    public ObservableCollection<HistoryLineVM> History { get; } = [];
    public ObservableCollection<QuietPeriodVM> Quiet { get; } = [];
    public ObservableCollection<PauseAppVM> PauseApps { get; } = [];
    public static IReadOnlyList<AnimationChoiceVM> AnimationChoices { get; } =
        new[] { new AnimationChoiceVM(string.Empty, "(none)") }.Concat(FigureAnimations.All.Select(a => new AnimationChoiceVM(a.Id, a.Name))).ToList();
    public IReadOnlyList<AnimationChoiceVM> Animations => AnimationChoices;
    public ICommand AddQuietCommand { get; }
    public ICommand AddPauseAppCommand { get; }
    public ICommand ShiftProgramCommand { get; }
    public string CalendarStatus => Settings.Calendar.Enabled ? Controller.CalendarStatus : "Off";
    public IReadOnlyList<BreakLanguageVM> Languages { get; } = BreakText.Languages.Select(l => new BreakLanguageVM(l.Code, l.Name)).ToList();

    public IReadOnlyList<BreakKind> Kinds { get; } = Enum.GetValues<BreakKind>();
    public IReadOnlyList<NoticeCorner> Corners { get; } = Enum.GetValues<NoticeCorner>();
    public IReadOnlyList<BreakDisplay> Displays { get; } = Enum.GetValues<BreakDisplay>();
    public string Disclaimer => BreakText.Get(Settings.Language, "disclaimer");

    public ICommand AddRuleCommand { get; }
    public ICommand AddExerciseCommand { get; }
    public ICommand ApplyPresetCommand { get; }
    public ICommand SavePresetCommand { get; }
    public ICommand DeletePresetCommand { get; }
    public ICommand TakeBreakCommand { get; }
    public ICommand PauseHourCommand { get; }
    public ICommand PauseTodayCommand { get; }
    public ICommand ResumeCommand { get; }
    public ICommand IdentifyCommand { get; }
    public ICommand RefreshScreensCommand { get; }
    public ICommand RestoreSuggestionsCommand { get; }

    public BreaksViewModel(IConfigStore config, BreakController controller)
    {
        _config = config;
        Controller = controller;
        AddRuleCommand = new RelayCommand(() =>
        {
            Settings.Rules.Add(new BreakRule { Name = "New reminder", EveryMinutes = 30, DurationMinutes = 2 });
            Touch();
            BuildRules();
        });
        AddExerciseCommand = new RelayCommand(() =>
        {
            Settings.Exercises.Add(new BreakExercise { Name = "My exercise", DurationSeconds = 60, Steps = "Step 1\nStep 2" });
            Touch();
            BuildExercises();
            BuildRules();
        });
        ApplyPresetCommand = new RelayCommand(() =>
        {
            if (SelectedPreset is null) return;
            BreakCatalog.ApplyPreset(Settings, SelectedPreset.Preset);
            BreakTranslations.Apply(Settings);
            Touch();
            BuildRules();
        }, () => SelectedPreset is not null);
        SavePresetCommand = new RelayCommand(() =>
        {
            var p = BreakCatalog.SaveAsPreset(Settings, NewPresetName);
            NewPresetName = string.Empty;
            Touch();
            BuildPresets();
            SelectedPreset = Presets.FirstOrDefault(x => x.Preset.Id == p.Id);
        });
        DeletePresetCommand = new RelayCommand(() =>
        {
            if (SelectedPreset is not { BuiltIn: false } sel) return;
            Settings.Presets.Remove(sel.Preset);
            Touch();
            BuildPresets();
        }, () => SelectedPreset is { BuiltIn: false });
        AddQuietCommand = new RelayCommand(() =>
        {
            Settings.QuietPeriods.Add(new QuietPeriod { Name = "Lunch", From = "12:30", To = "13:30", Days = [1, 2, 3, 4, 5] });
            Touch();
            BuildQuiet();
        });
        AddPauseAppCommand = new RelayCommand(() =>
        {
            Settings.PauseApps.Add(new PauseApp { ProcessName = "app", Restart = string.Empty });
            Touch();
            BuildPauseApps();
        });
        ShiftProgramCommand = new RelayCommand(Controller.ShiftProgram);
        TakeBreakCommand = new RelayCommand(() => Controller.TakeBreakNow());
        PauseHourCommand = new RelayCommand(() => Controller.PauseFor(TimeSpan.FromHours(1)));
        PauseTodayCommand = new RelayCommand(() => Controller.PauseFor(null));
        ResumeCommand = new RelayCommand(Controller.Resume);
        IdentifyCommand = new RelayCommand(Controller.IdentifyMonitors);
        RefreshScreensCommand = new RelayCommand(BuildScreens);
        RestoreSuggestionsCommand = new RelayCommand(() =>
        {
            var have = Settings.Exercises.Select(e => e.Id).ToHashSet();
            Settings.Exercises.AddRange(BreakCatalog.SuggestedExercises().Where(e => !have.Contains(e.Id)));
            Touch();
            BuildExercises();
            BuildRules();
        });
        ApplyProgramCommand = new RelayCommand(() =>
        {
            var preset = RehabSheet.RebuildPreset(Settings);
            BreakCatalog.ApplyPreset(Settings, preset);
            _config.Touch(ConfigArea.Breaks);
            ProgramStatus = Settings.Rehab.DeskPool.Count == 0
                ? "No exercises yet: press Sync now first."
                : $"Rehab reminders are on: change position every {preset.Rules[0].EveryMinutes} min, exercise break every {preset.Rules[1].EveryMinutes} min ({preset.Rules[1].ExerciseIds.Count} exercises each, rotating).";
        });
        BuildRehabExercises();
        Controller.HistoryChanged += (_, _) => BuildHistory();
        _config.Changed += (_, _) => Application.Current?.Dispatcher.BeginInvoke(BuildRehabExercises);
        _config.Changed += (_, a) => { if (a == ConfigArea.All) Application.Current.Dispatcher.BeginInvoke(OnShown); };
        OnShown();
    }

    public BreakSettings Settings => _config.Current.Breaks;

    public ICommand ApplyProgramCommand { get; }
    private string _programStatus = string.Empty;
    public string ProgramStatus { get => _programStatus; private set => Set(ref _programStatus, value); }

    /// <summary>The desk exercises of the sheet that rehab breaks rotate through; each can be switched off.</summary>
    public ObservableCollection<BreakExercise> DeskExercises { get; } = [];
    private string _exerciseSummary = string.Empty;
    public string ExerciseSummary { get => _exerciseSummary; private set => Set(ref _exerciseSummary, value); }

    private void BuildRehabExercises()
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


    public BreakPresetVM? SelectedPreset
    {
        get => _selectedPreset;
        set { if (Set(ref _selectedPreset, value)) CommandManager.InvalidateRequerySuggested(); }
    }

    /// <summary>Language of the break screens; changing it also switches the built-in exercise, rule and preset texts.</summary>
    public string LanguageCode
    {
        get => BreakText.Normalize(Settings.Language);
        set
        {
            var code = BreakText.Normalize(value);
            if (code == Settings.Language) return;
            Settings.Language = code;
            BreakTranslations.Apply(Settings);
            Touch();
            BuildRules();
            BuildExercises();
            BuildPresets();
            BuildHistory();
            OnPropertyChanged();
            OnPropertyChanged(nameof(Disclaimer));
        }
    }

    public void BuildHistory()
    {
        History.Clear();
        var now = DateTime.Now;
        var lang = Settings.Language;
        foreach (var day in Controller.Log.Recent(now, 7).GroupBy(e => DateOnly.FromDateTime(e.At)).OrderByDescending(g => g.Key))
        {
            var sum = BreakLog.Summarize(day);
            History.Add(new HistoryLineVM($"{day.Key.ToString("ddd d MMM", lang == BreakText.Romanian ? new System.Globalization.CultureInfo("ro-RO") : System.Globalization.CultureInfo.InvariantCulture)}  ·  "
                + $"{sum.Completed} ✓  {sum.Interrupted} ⏹  {sum.Skipped} ⤼  {sum.Postponed} ⏱ ({sum.PostponedMinutes} min)  ·  {sum.BreakMinutes} min", true));
            foreach (var e in day.OrderByDescending(x => x.At))
                History.Add(new HistoryLineVM(BreakLog.Describe(e, lang), false));
        }
    }

    public string NewPresetName { get => _newPresetName; set => Set(ref _newPresetName, value ?? string.Empty); }

    public string PostponeText
    {
        get => string.Join(", ", Settings.PostponeOptions);
        set
        {
            var list = (value ?? string.Empty).Split([',', ' ', ';'], StringSplitOptions.RemoveEmptyEntries)
                .Select(p => int.TryParse(p, out var n) ? n : 0).Where(n => n is >= 1 and <= 120).Distinct().Order().Take(4).ToList();
            if (list.Count > 0) Settings.PostponeOptions = list;
        }
    }

    public string CallAppsText
    {
        get => string.Join(", ", Settings.CallApps);
        set => Settings.CallApps = BreakCatalog.CleanNames((value ?? string.Empty).Split([',', ';'], StringSplitOptions.RemoveEmptyEntries));
    }

    public string IgnoredMicText
    {
        get => string.Join(", ", Settings.IgnoredMicApps);
        set => Settings.IgnoredMicApps = BreakCatalog.CleanNames((value ?? string.Empty).Split([',', ';'], StringSplitOptions.RemoveEmptyEntries));
    }

    public string TodayText
    {
        get
        {
            var t = Controller.Today;
            return $"Today: {t.Completed} break(s) taken, {t.BreakMinutes} min away from the screen, "
                 + $"{t.Postponed} postponed ({t.PostponedMinutes} min), {t.Skipped} skipped.";
        }
    }

    public void OnShown()
    {
        Days.Clear();
        string[] names = ["Mo", "Tu", "We", "Th", "Fr", "Sa", "Su"];
        for (int i = 0; i < 7; i++) Days.Add(new BreakDayVM(Settings, _config, i + 1, names[i]));
        BuildExercises();
        BuildRules();
        BuildScreens();
        BuildPresets();
        BuildQuiet();
        BuildPauseApps();
        BuildHistory();
        RefreshAll();
    }

    private void Touch() => _config.Touch(ConfigArea.Breaks);

    private void BuildQuiet()
    {
        Quiet.Clear();
        string[] names = ["Mo", "Tu", "We", "Th", "Fr", "Sa", "Su"];
        foreach (var q in Settings.QuietPeriods)
        {
            var quiet = q;
            Quiet.Add(new QuietPeriodVM
            {
                Period = quiet,
                Days = Enumerable.Range(1, 7).Select(d => new QuietDayVM(quiet.Days, _config, d, names[d - 1])).ToList(),
                RemoveCommand = new RelayCommand(() => { Settings.QuietPeriods.Remove(quiet); Touch(); BuildQuiet(); }),
            });
        }
    }

    private void BuildPauseApps()
    {
        PauseApps.Clear();
        foreach (var a in Settings.PauseApps)
        {
            var app = a;
            PauseApps.Add(new PauseAppVM { App = app, RemoveCommand = new RelayCommand(() => { Settings.PauseApps.Remove(app); Touch(); BuildPauseApps(); }) });
        }
    }

    private void BuildRules()
    {
        Rules.Clear();
        foreach (var r in Settings.Rules)
        {
            var rule = r;
            Rules.Add(new BreakRuleVM
            {
                Rule = rule,
                Choices = new(Settings.Exercises.Where(e => e.Enabled).Select(e => new ExerciseChoiceVM(rule, e, _config))),
                RemoveCommand = new RelayCommand(() =>
                {
                    Settings.Rules.Remove(rule);
                    Touch();
                    BuildRules();
                }),
                TakeNowCommand = new RelayCommand(() => Controller.TakeBreakNow(rule)),
                TestCommand = new RelayCommand(() => Controller.TestReminder(rule)),
            });
        }
    }

    private void BuildExercises()
    {
        Exercises.Clear();
        foreach (var e in Settings.Exercises)
        {
            var ex = e;
            Exercises.Add(new BreakExerciseVM
            {
                Exercise = ex,
                EnabledChanged = _ => { Touch(); Application.Current.Dispatcher.BeginInvoke(BuildRules); },
                RemoveCommand = new RelayCommand(() =>
                {
                    Settings.Exercises.Remove(ex);
                    foreach (var r in Settings.Rules) r.ExerciseIds.Remove(ex.Id);
                    Touch();
                    BuildExercises();
                    BuildRules();
                }),
            });
        }
        PreviewExercise = Exercises.FirstOrDefault(v => v.Exercise.Id == _previewExercise?.Exercise.Id) ?? Exercises.FirstOrDefault();
    }

    private void BuildScreens()
    {
        Screens.Clear();
        var list = Controller.Screens();
        for (int i = 0; i < list.Count; i++) Screens.Add(new BreakScreenVM(list[i], i, Settings, _config));
    }

    private void BuildPresets()
    {
        var keep = SelectedPreset?.Preset.Id;
        Presets.Clear();
        foreach (var p in BreakCatalog.BuiltInPresets()) Presets.Add(new BreakPresetVM(p, true));
        foreach (var p in Settings.Presets) Presets.Add(new BreakPresetVM(p, false));
        SelectedPreset = Presets.FirstOrDefault(p => p.Preset.Id == keep) ?? Presets.FirstOrDefault();
    }
}

/// <summary>One line of the history list: a day header or an entry.</summary>
public sealed record HistoryLineVM(string Text, bool IsHeader);
public sealed record BreakLanguageVM(string Code, string Name);
