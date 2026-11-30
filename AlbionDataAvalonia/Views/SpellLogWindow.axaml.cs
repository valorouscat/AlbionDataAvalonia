using AlbionDataAvalonia.Ui;
using AlbionDataAvalonia.Settings;
using AlbionDataAvalonia.ViewModels;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using System;
using System.ComponentModel;
using System.Linq;

namespace AlbionDataAvalonia.Views;

public partial class SpellLogWindow : Window
{
    private SpellLogViewModel? model;
    private MapOverlayPlatform? platform;
    private bool opened;
    private bool? appliedOverlay;
    private Size? widgetSize;

    public SpellLogWindow() => InitializeComponent();

    protected override void OnDataContextChanged(EventArgs e)
    {
        if (model is not null) { model.PropertyChanged -= ModelChanged; }
        base.OnDataContextChanged(e);
        model = DataContext as SpellLogViewModel;
        if (model is not null) { model.PropertyChanged += ModelChanged; }
        ApplyOverlay();
    }
    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        opened = true;
        platform ??= new(this, () => model?.ToggleVisibilityCommand.Execute(null),
            () => model?.ToggleOverlayCommand.Execute(null), 'J', 'K', "spell log");
        ApplyOverlay();
    }
    private void ModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (UiDispatch.Repost(() => ModelChanged(sender, e))) return;
        if (e.PropertyName is nameof(SpellLogViewModel.IsOverlay) or nameof(SpellLogViewModel.Pinned)
            or nameof(SpellLogViewModel.ClickThrough) or nameof(SpellLogViewModel.OverlayOpacity)
            or nameof(SpellLogViewModel.ShowSettings)) ApplyOverlay();
        if (e.PropertyName == nameof(SpellLogViewModel.ShowSettings) && model?.ShowSettings == true)
        {
            widgetSize = ClientSize;
            Width = Math.Max(Width, 460);
            Height = Math.Max(Height, 520);
        }
        else if (e.PropertyName == nameof(SpellLogViewModel.ShowSettings) && widgetSize is { } compact && model?.IsOverlay == true)
        {
            Width = Math.Max(MinWidth, compact.Width);
            Height = Math.Max(MinHeight, compact.Height);
            widgetSize = null;
        }
        if (e.PropertyName == nameof(SpellLogViewModel.IsHidden))
        {
            if (model?.IsHidden == true) Hide();
            else if (opened && !IsVisible) Show();
        }
    }
    private void ApplyOverlay()
    {
        if (model is not { } vm) return;
        var changedMode = appliedOverlay != vm.IsOverlay;
        if (changedMode && appliedOverlay is { } previous && opened) RememberPlacement(previous);
        appliedOverlay = vm.IsOverlay;
        SystemDecorations = vm.IsOverlay ? SystemDecorations.None : SystemDecorations.Full;
        ShowInTaskbar = !vm.IsOverlay;
        ShowActivated = !vm.IsOverlay;
        Topmost = vm.IsOverlay && vm.Pinned;
        MinWidth = vm.IsOverlay ? 260 : 320;
        MinHeight = vm.IsOverlay ? 160 : 200;
        if (changedMode)
        {
            if (opened) RestorePlacement(vm.Placement(vm.IsOverlay), vm.IsOverlay);
            else { Width = vm.IsOverlay ? 340 : 460; Height = vm.IsOverlay ? 250 : 520; }
        }
        if (changedMode && vm.ShowSettings)
        {
            Width = Math.Max(Width, 460);
            Height = Math.Max(Height, 520);
        }
        TransparencyLevelHint = vm.IsOverlay ? [WindowTransparencyLevel.Transparent] : [WindowTransparencyLevel.None];
        Background = vm.IsOverlay ? null : UiPalette.Brush("UiWindowBrush");
        var native = false;
        if (opened && platform is not null)
        {
            native = platform.Configure(vm.IsOverlay, vm.OverlayOpacity, vm.ClickThrough && !vm.ShowSettings, out _, out var error);
            vm.ShortcutsAvailable = platform.ShortcutsAvailable;
            vm.OverlayError = error;
        }
        SpellContents.Opacity = vm.IsOverlay && !native ? vm.OverlayOpacity / 100d : 1;

        if (changedMode && !vm.IsOverlay && opened && IsVisible) Activate();
    }

    private void RememberPlacement(bool overlay)
    {
        if (model is null) return;
        var placement = WindowState == WindowState.Normal
            ? new WindowPlacement(Position.X, Position.Y, ClientSize.Width, ClientSize.Height)
            : (model.Placement(overlay) ?? new(Position.X, Position.Y, overlay ? 340 : 460, overlay ? 250 : 520))
                with
            { Maximized = WindowState == WindowState.Maximized };
        model.RememberPlacement(overlay, placement);
    }

    private void RestorePlacement(WindowPlacement? saved, bool overlay)
    {
        WindowState = WindowState.Normal;
        saved ??= new(Position.X, Position.Y, overlay ? 340 : 460, overlay ? 250 : 520);
        var screens = Screens?.All.Select(x => new PlacementScreen(x.WorkingArea, x.Scaling, x.IsPrimary)).ToArray() ?? [];
        var plan = WindowPlacementTracker.Plan(saved, screens, new(MinWidth, MinHeight), new(Width, Height), true);
        Width = plan.Size.Width;
        Height = plan.Size.Height;
        if (plan.Position is { } position) Position = position;
        if (plan.Maximized && !overlay) WindowState = WindowState.Maximized;
    }

    private void Drag_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) BeginMoveDrag(e);
    }
    private void Resize_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) BeginResizeDrag(WindowEdge.SouthEast, e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || model is null || model.ShortcutsAvailable || e.KeyModifiers != (KeyModifiers.Control | KeyModifiers.Alt)) return;
        if (e.Key == Key.J) model.ToggleVisibilityCommand.Execute(null);
        else if (e.Key == Key.K) model.ToggleOverlayCommand.Execute(null);
        else return;
        e.Handled = true;
    }
    protected override void OnClosed(EventArgs e)
    {
        platform?.Dispose();
        if (model is not null) { model.PropertyChanged -= ModelChanged; }
        base.OnClosed(e);
    }
}
