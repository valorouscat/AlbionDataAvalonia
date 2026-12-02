using Avalonia;
using Avalonia.Media;
using System.Globalization;

namespace AlbionDataAvalonia.Ui;

/// <summary>A square resource plate: silhouette above separate tier and enchantment badges.</summary>
internal static class ResourceMapGlyph
{
    public const double Width = 34;
    public const double Height = 34;
    public const double HalfWidth = Width / 2;
    public const double HalfHeight = Height / 2;
    public const double OuterHalfSize = HalfWidth + 2;

    private static readonly Geometry MobSkull = Geometry.Parse(
        "M4,1 C1.5,1 0,2.7 0,5 L0,6.5 L2,7.5 L2,10 L6,10 L6,7.5 L8,6.5 L8,5 C8,2.7 6.5,1 4,1 Z");

    public static void Draw(DrawingContext context, Point at, string family, int tier, int? enchantment,
        bool mob, bool possible, bool aspect = false)
    {
        var box = new Rect(at.X - HalfWidth, at.Y - HalfHeight, Width, Height);
        var digit = UiPalette.Color("UiMapResourceEdgeColor");
        var muted = UiPalette.Color("UiMapResourceMutedColor");
        var plate = UiPalette.Color("UiMapResourcePlateColor");
        var neutral = UiPalette.Blend(plate, muted, 0.22);
        context.DrawRectangle(UiPalette.Brush(plate), UiPalette.Pen(digit, 2), box, 4, 4);
        ResourceMapSymbol.Draw(context, new Rect(at.X - 8, box.Y + 2, 16, 16), family);

        var tierBox = new Rect(at.X - 12, box.Y + 20, 10, 12);
        var enchantBox = new Rect(at.X - 1, box.Y + 20, 13, 12);
        var level = enchantment.GetValueOrDefault();
        var knownEnchantment = !possible && enchantment is >= 0 and <= 4;
        context.DrawRectangle(UiPalette.Brush(tier > 0 ? ActivityPalette.ResourceTier(tier) : neutral), null, tierBox, 2, 2);
        context.DrawRectangle(UiPalette.Brush(knownEnchantment && level > 0
            ? ActivityPalette.Enchantment(level) : neutral), null, enchantBox, 2, 2);

        var tierText = ChartDrawing.Text(tier > 0 ? tier.ToString(CultureInfo.InvariantCulture) : "?", 11,
            tier > 0 ? digit : muted, FontWeight.SemiBold);
        tierText.Draw(context, new Point(tierBox.Center.X - tierText.Width / 2, tierBox.Center.Y - tierText.Height / 2));
        // Static candidates never claim a current enchantment, even when their possible tier is known.
        var enchantText = ChartDrawing.Text(knownEnchantment ? $".{level}" : ".?", 11,
            knownEnchantment && level > 0 ? digit : muted, FontWeight.SemiBold);
        enchantText.Draw(context, new Point(enchantBox.Center.X - enchantText.Width / 2, enchantBox.Center.Y - enchantText.Height / 2));

        if (!mob) return;
        // Both mob kinds use a high-contrast badge beside the silhouette, clear of the numeric badges.
        var badge = new Rect(box.Left + 1, box.Top + 1, 10, 12);
        var ink = UiPalette.Brush(UiPalette.Color("UiMapResourceInkColor"));
        context.DrawRectangle(ink, UiPalette.Pen(plate, 1), badge, 2, 2);
        if (aspect)
        {
            var label = ChartDrawing.Text("A", 10, plate, FontWeight.SemiBold);
            label.Draw(context, new Point(badge.Center.X - label.Width / 2, badge.Center.Y - label.Height / 2));
            return;
        }
        using var skull = context.PushTransform(Matrix.CreateTranslation(badge.X + 1, badge.Y + 1));
        context.DrawGeometry(UiPalette.Brush(plate), null, MobSkull);
        context.DrawEllipse(ink, null, new Point(2, 5), 1.1, 1.2);
        context.DrawEllipse(ink, null, new Point(6, 5), 1.1, 1.2);
    }
}
