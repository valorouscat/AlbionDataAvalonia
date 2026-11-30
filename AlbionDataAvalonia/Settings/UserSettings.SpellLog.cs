namespace AlbionDataAvalonia.Settings;

public sealed record SpellLogPreferences
{
    public bool ShowPlayer { get; init; } = true;
    public bool ShowSpell { get; init; } = true;
    public bool ShowTime { get; init; }
    public bool ShowStatus { get; init; }
    public bool IncludeSelf { get; init; }
    public bool UseReferenceNames { get; init; } = true;
    public bool AutoClear { get; init; } = true;
    public int AutoClearSeconds { get; init; } = 30;
    public int RowLimit { get; init; } = 20;
    public bool Overlay { get; init; } = true;
    public bool Pinned { get; init; } = true;
    public bool ClickThrough { get; init; }
    public int Opacity { get; init; } = 85;
}

public partial class UserSettings
{
    private SpellLogPreferences spellLogOptions = new();
    public SpellLogPreferences SpellLogOptions
    {
        get => spellLogOptions;
        set { var next = value ?? new(); if (spellLogOptions == next) return; spellLogOptions = next; OnPropertyChanged(nameof(SpellLogOptions)); }
    }
    private bool spellLogWindowOpen;
    public bool SpellLogWindowOpen
    {
        get => spellLogWindowOpen;
        set { if (spellLogWindowOpen == value) return; spellLogWindowOpen = value; OnPropertyChanged(nameof(SpellLogWindowOpen)); }
    }
    private WindowPlacement? spellLogWindowPlacement;
    public WindowPlacement? SpellLogWindowPlacement
    {
        get => spellLogWindowPlacement;
        set { if (spellLogWindowPlacement == value) return; spellLogWindowPlacement = value; OnPropertyChanged(nameof(SpellLogWindowPlacement)); }
    }
    private WindowPlacement? spellLogOverlayWindowPlacement;
    public WindowPlacement? SpellLogOverlayWindowPlacement
    {
        get => spellLogOverlayWindowPlacement;
        set { if (spellLogOverlayWindowPlacement == value) return; spellLogOverlayWindowPlacement = value; OnPropertyChanged(nameof(SpellLogOverlayWindowPlacement)); }
    }
}
