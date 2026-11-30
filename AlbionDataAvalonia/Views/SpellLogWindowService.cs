using AlbionDataAvalonia.Activity;
using AlbionDataAvalonia.Settings;
using AlbionDataAvalonia.Ui.Services;
using AlbionDataAvalonia.ViewModels;

namespace AlbionDataAvalonia.Views;

public sealed class SpellLogWindowService
{
    private readonly SingleWindowHost<SpellLogWindow, SpellLogViewModel> host;
    public SpellLogWindowService(ActivityTrackerService tracker, SettingsManager settings, SpellCatalog catalog, IClipboardService clipboard)
    {
        var user = settings.UserSettings;
        host = new(() => new SpellLogViewModel(tracker, user, catalog, clipboard), model => model.Start(),
            new WindowMemory(() => user.SpellLogWindowOpen, open => user.SpellLogWindowOpen = open,
                () => user.SpellLogOptions.Overlay ? user.SpellLogOverlayWindowPlacement : user.SpellLogWindowPlacement,
                placement => { if (user.SpellLogOptions.Overlay) user.SpellLogOverlayWindowPlacement = placement; else user.SpellLogWindowPlacement = placement; }), true);
    }
    public void RestoreIfOpen() => host.RestoreIfOpen();
    public void Show() { host.ViewModel?.RevealCommand.Execute(null); host.Show(); }
}
