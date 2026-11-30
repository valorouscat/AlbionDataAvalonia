using AlbionDataAvalonia.Activity;
using AlbionDataAvalonia.Settings;
using AlbionDataAvalonia.Ui;
using AlbionDataAvalonia.Ui.Services;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;

namespace AlbionDataAvalonia.ViewModels;

public sealed record SpellLogDisplayRow(string Text, string Detail);

public sealed partial class SpellLogViewModel : ObservableObject, IDisposable
{
    private readonly ActivityTrackerService tracker;
    private readonly UserSettings settings;
    private readonly SpellCatalog catalog;
    private readonly IClipboardService clipboard;
    private readonly DispatcherTimer timer;
    private bool loading = true, disposed;
    private long shownVersion = -1;
    [ObservableProperty] private bool showPlayer;
    [ObservableProperty] private bool showSpell;
    [ObservableProperty] private bool showTime;
    [ObservableProperty] private bool showStatus;
    [ObservableProperty] private bool includeSelf;
    [ObservableProperty] private bool useReferenceNames;
    [ObservableProperty] private int rowLimit;
    [ObservableProperty] private bool autoClear;
    [ObservableProperty] private int autoClearSeconds;
    [ObservableProperty] private bool isOverlay;
    [ObservableProperty] private bool pinned;
    [ObservableProperty] private bool clickThrough;
    [ObservableProperty] private int overlayOpacity;
    [ObservableProperty] private bool showSettings;
    [ObservableProperty] private bool isHidden;
    [ObservableProperty] private bool isPaused;
    [ObservableProperty] private bool isLive;
    [ObservableProperty] private bool shortcutsAvailable;
    [ObservableProperty] private string overlayError = "";
    [ObservableProperty] private string status = "Waiting for decoded casts";
    [ObservableProperty] private string diagnostics = "";
    [ObservableProperty] private string copyStatus = "";
    public ReplaceableCollection<SpellLogDisplayRow> Rows { get; } = new();
    public bool HasRows => Rows.Count > 0;
    public bool SupportsClickThrough => OperatingSystem.IsWindows();
    public string PauseGlyph => IsPaused ? "▶" : "Ⅱ";
    public string PauseText => IsPaused ? "Resume" : "Pause";
    public string ShortcutsHelp => "Ctrl+Alt+J: hide/show. Ctrl+Alt+K: overlay/interactive mode. Global shortcuts and click-through require Windows.";
    public string ExperimentHint => "Experimental received events only. Off-screen delivery is unverified. Unsupported batch formats are counted, not guessed. Reference names may differ after a game patch; numeric IDs remain in tooltips.";

    public SpellLogViewModel(ActivityTrackerService tracker, UserSettings settings, SpellCatalog catalog, IClipboardService clipboard)
    {
        this.tracker = tracker; this.settings = settings; this.catalog = catalog; this.clipboard = clipboard;
        var p = settings.SpellLogOptions;
        ShowPlayer = p.ShowPlayer; ShowSpell = p.ShowSpell; ShowTime = p.ShowTime; ShowStatus = p.ShowStatus;
        IncludeSelf = p.IncludeSelf; UseReferenceNames = p.UseReferenceNames; RowLimit = Math.Clamp(p.RowLimit, 1, 100);
        AutoClear = p.AutoClear; AutoClearSeconds = Math.Clamp(p.AutoClearSeconds, 1, 900);
        IsOverlay = p.Overlay; Pinned = p.Pinned; ClickThrough = p.ClickThrough; OverlayOpacity = Math.Clamp(p.Opacity, 20, 100);
        if (!ShowPlayer && !ShowSpell && !ShowTime && !ShowStatus) ShowSpell = true;
        timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        timer.Tick += Tick;
        PropertyChanged += Changed;
        loading = false;
    }
    public void Start() { tracker.SpellLog.SetPaused(false); tracker.SpellLog.SetEnabled(true); Refresh(); timer.Start(); }
    private void Tick(object? sender, EventArgs e) => Refresh();
    private static readonly string[] Saved = [nameof(ShowPlayer), nameof(ShowSpell), nameof(ShowTime), nameof(ShowStatus),
        nameof(IncludeSelf), nameof(UseReferenceNames), nameof(RowLimit), nameof(AutoClear), nameof(AutoClearSeconds), nameof(IsOverlay), nameof(Pinned), nameof(ClickThrough), nameof(OverlayOpacity)];
    private void Changed(object? sender, PropertyChangedEventArgs e)
    {
        if (loading || disposed || !Saved.Contains(e.PropertyName ?? "")) return;
        if (!ShowPlayer && !ShowSpell && !ShowTime && !ShowStatus) ShowSpell = true;
        if (RowLimit != Math.Clamp(RowLimit, 1, 100)) { RowLimit = Math.Clamp(RowLimit, 1, 100); return; }
        if (AutoClearSeconds != Math.Clamp(AutoClearSeconds, 1, 900)) { AutoClearSeconds = Math.Clamp(AutoClearSeconds, 1, 900); return; }
        if (OverlayOpacity != Math.Clamp(OverlayOpacity, 20, 100)) { OverlayOpacity = Math.Clamp(OverlayOpacity, 20, 100); return; }
        settings.SpellLogOptions = new()
        {
            ShowPlayer = ShowPlayer,
            ShowSpell = ShowSpell,
            ShowTime = ShowTime,
            ShowStatus = ShowStatus,
            IncludeSelf = IncludeSelf,
            UseReferenceNames = UseReferenceNames,
            RowLimit = RowLimit,
            AutoClear = AutoClear,
            AutoClearSeconds = AutoClearSeconds,
            Overlay = IsOverlay,
            Pinned = Pinned,
            ClickThrough = ClickThrough,
            Opacity = OverlayOpacity
        };
        shownVersion = -1; Refresh();
    }
    public void Refresh()
    {
        if (disposed) return;
        var snapshot = tracker.SpellLog.Snapshot(DateTime.UtcNow, AutoClear ? TimeSpan.FromSeconds(AutoClearSeconds) : null);
        IsLive = !IsPaused && tracker.SpellCaptureReady;
        Status = IsPaused ? "Paused" : tracker.SpellCaptureReady ? "Listening for casts" : "Waiting for game context";
        Diagnostics = $"Received {UiFormat.Whole(snapshot.Received)} · unsupported {UiFormat.Whole(snapshot.Unsupported)} · unbound/non-player {UiFormat.Whole(snapshot.Unbound)}";
        if (shownVersion == snapshot.Version) return;
        shownVersion = snapshot.Version;
        Rows.ReplaceAll(snapshot.Entries.Where(x => IncludeSelf || !x.IsSelf).Take(RowLimit).Select(Display));
        OnPropertyChanged(nameof(HasRows));
    }
    private SpellLogDisplayRow Display(SpellLogEntry entry)
    {
        var parts = new List<string>();
        if (ShowTime) parts.Add(UiFormat.LocalTime(entry.CapturedAtUtc));
        if (ShowPlayer) parts.Add(entry.Player);
        if (ShowSpell) parts.Add(catalog.Name(entry.SpellId, UseReferenceNames));
        if (ShowStatus) parts.Add(StateText(entry.State));
        return new(string.Join(" · ", parts), $"{UiFormat.LocalTimestamp(entry.CapturedAtUtc)} · {entry.Player}\n{catalog.Detail(entry.SpellId)} · {StateText(entry.State)}\nObject {entry.ActorObjectId} · sequence {entry.Sequence?.ToString() ?? UiText.Unknown}");
    }
    private static string StateText(SpellLogState state) => state switch
    { SpellLogState.Started => "Started", SpellLogState.Finished => "Finished", SpellLogState.Applied => "Spell event", _ => "Cancelled" };
    [RelayCommand] private void TogglePause() { IsPaused = !IsPaused; tracker.SpellLog.SetPaused(IsPaused); OnPropertyChanged(nameof(PauseText)); OnPropertyChanged(nameof(PauseGlyph)); Refresh(); }
    [RelayCommand] private void Reset() { tracker.SpellLog.Clear(); Refresh(); }
    [RelayCommand] private void ToggleOverlay() { IsOverlay = !IsOverlay; IsHidden = false; }
    [RelayCommand] private void ToggleVisibility() => IsHidden = !IsHidden;
    [RelayCommand] private void Reveal() => IsHidden = false;
    [RelayCommand] private async Task CopyAsync() { var copied = await clipboard.SetTextAsync(string.Join(Environment.NewLine, Rows.Select(x => x.Text))); CopyStatus = copied ? "Copied displayed fields" : "Clipboard unavailable"; }
    internal WindowPlacement? Placement(bool overlay) => overlay ? settings.SpellLogOverlayWindowPlacement : settings.SpellLogWindowPlacement;
    internal void RememberPlacement(bool overlay, WindowPlacement value)
    { if (overlay) settings.SpellLogOverlayWindowPlacement = value; else settings.SpellLogWindowPlacement = value; }
    public void Dispose() { disposed = true; timer.Stop(); timer.Tick -= Tick; PropertyChanged -= Changed; tracker.SpellLog.SetEnabled(false); }
}
