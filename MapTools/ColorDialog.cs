using System;
using System.Collections.Generic;
using System.Linq;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;

namespace TrksEssentials.MapTools;

/// <summary>Window to mix a colour with three sliders or to type its code. Own colours can be used again and removed.</summary>
public class ColorDialog : FrontDialog
{
    private const double Width = 300;

    private readonly IReadOnlyList<string> own;
    private readonly Action<string> use, remove;

    // The exact colour, such as "#FF9D1C", and where the sliders are for it. They only know whole steps, so the code is what counts.
    private string code = "";
    private HsvColor color;

    // Changing a slider writes the code and the other way round. This keeps them from answering each other without end.
    private bool isUpdating;

    /// <param name="own">The saved colours. The window shows them again after a change.</param>
    /// <param name="use">Runs with the chosen colour, then the window closes.</param>
    public ColorDialog(ICoreClientAPI capi, IReadOnlyList<string> own, string start, Action<string> use, Action<string> remove) : base(capi)
    {
        this.own = own;
        this.use = use;
        this.remove = remove;
        if (!TakeCode(start)) TakeCode("#FF9D1C");
        Compose();
    }

    public override bool UnregisterOnClose => true;

    protected override bool IsInFront => true;

    private static string Text(string key) => Lang.Get($"{TrksEssentialsModSystem.LangDomain}:{key}");

    private void Compose()
    {
        double y = GuiStyle.TitleBarHeight + 8;
        ElementBounds Row(double x, double width, double height) => ElementBounds.Fixed(x, y, width, height);

        var background = ElementBounds.Fill.WithFixedPadding(GuiStyle.ElementToDialogPadding);
        background.BothSizing = ElementSizing.FitToChildren;
        var normal = CairoFont.WhiteSmallText();

        SingleComposer?.Dispose();
        var composer = capi.Gui.CreateCompo("trksessentials-color", ElementStdBounds.AutosizedMainDialog.WithAlignment(EnumDialogArea.CenterMiddle))
            .AddShadedDialogBG(background)
            .AddDialogTitleBar(Text("color-title"), () => TryClose())
            .BeginChildElements(background);

        composer
            .AddDynamicCustomDraw(Row(0, 60, 56), DrawPreview, "preview")
            .AddStaticText(Text("color-code"), normal, Row(75, Width - 75, 22));
        y += 24;
        composer.AddTextInput(Row(75, 130, 30), OnCode, CairoFont.WhiteSmallishText(), "code");
        y += 44;

        composer.AddStaticText(Text("color-hue"), normal, Row(0, Width, 20));
        y += 22;
        composer.AddStaticCustomDraw(Row(0, Width, 8), DrawRainbow);
        y += 11;
        composer.AddSlider(value => OnSlider(color with { Hue = value }), Row(0, Width, 20), "hue");
        y += 30;
        composer.AddStaticText(Text("color-saturation"), normal, Row(0, Width, 20));
        y += 22;
        composer.AddSlider(value => OnSlider(color with { Saturation = value }), Row(0, Width, 20), "saturation");
        y += 30;
        composer.AddStaticText(Text("color-brightness"), normal, Row(0, Width, 20));
        y += 22;
        composer.AddSlider(value => OnSlider(color with { Brightness = value }), Row(0, Width, 20), "brightness");
        y += 36;

        if (own.Count > 0)
        {
            composer.AddStaticText(Text("color-own"), normal, Row(0, Width, 20));
            y += 24;
            // The game puts 11 of them into a line of this width.
            composer.AddColorListPicker(own.Select(ColorUtil.Hex2Int).ToArray(), OnOwn, Row(0, 22, 22), 270, "own");
            y += Math.Ceiling(own.Count / 10.0) * 27 + 10;
        }

        composer
            .AddSmallButton(Text("color-cancel"), TryClose, Row(0, 90, 30))
            .AddSmallButton(Text("color-remove"), OnRemove, Row(98, 100, 30), key: "remove")
            .AddSmallButton(Text("color-use"), OnUse, Row(Width - 94, 94, 30), key: "use");

        SingleComposer = composer.EndChildElements().Compose(focusFirstElement: false);
        SingleComposer.GetTextInput("code").SetMaxLength(7);
        ShowColor(writeCode: true);
    }

    /// <summary>Brings every part of the window in line with the colour.</summary>
    private void ShowColor(bool writeCode)
    {
        isUpdating = true;
        SingleComposer.GetSlider("hue").SetValues(color.Hue, 0, 360, 1, "°");
        SingleComposer.GetSlider("saturation").SetValues(color.Saturation, 0, 100, 1, "%");
        SingleComposer.GetSlider("brightness").SetValues(color.Brightness, 0, 100, 1, "%");
        if (writeCode) SingleComposer.GetTextInput("code").SetValue(code);
        isUpdating = false;

        SingleComposer.GetCustomDraw("preview").Redraw();
        SingleComposer.GetButton("use").Enabled = true;
        SingleComposer.GetButton("remove").Enabled = own.Contains(code);
    }

    /// <summary>False if this is not a colour.</summary>
    private bool TakeCode(string text)
    {
        if (!HsvColor.TryParse(text, out var read)) return false;
        code = "#" + text.Trim().TrimStart('#').ToUpperInvariant();
        color = read;
        return true;
    }

    private bool OnSlider(HsvColor changed)
    {
        if (isUpdating) return true;
        color = changed;
        code = color.ToHex();
        ShowColor(writeCode: true);
        return true;
    }

    private void OnCode(string text)
    {
        if (isUpdating) return;
        if (TakeCode(text)) ShowColor(writeCode: false);
        else SingleComposer.GetButton("use").Enabled = false;
    }

    private void OnOwn(int index)
    {
        if (index >= 0 && index < own.Count && TakeCode(own[index])) ShowColor(writeCode: true);
    }

    private bool OnRemove()
    {
        remove(code);
        Compose();
        return true;
    }

    private bool OnUse()
    {
        TryClose();
        use(code);
        return true;
    }

    private void DrawPreview(Context context, ImageSurface surface, ElementBounds bounds)
    {
        int rgb = ColorUtil.Hex2Int(code);
        GuiElement.RoundRectangle(context, 0, 0, bounds.InnerWidth, bounds.InnerHeight, 3);
        context.SetSourceRGB((rgb >> 16 & 255) / 255.0, (rgb >> 8 & 255) / 255.0, (rgb & 255) / 255.0);
        context.Fill();
    }

    private static void DrawRainbow(Context context, ImageSurface surface, ElementBounds bounds)
    {
        using var rainbow = new LinearGradient(bounds.drawX, 0, bounds.drawX + bounds.InnerWidth, 0);
        for (int hue = 0; hue <= 360; hue += 60)
        {
            var (red, green, blue) = new HsvColor(hue, 100, 100).ToRgb();
            rainbow.AddColorStop(hue / 360.0, new Color(red, green, blue));
        }
        context.SetSource(rainbow);
        context.Rectangle(bounds.drawX, bounds.drawY, bounds.InnerWidth, bounds.InnerHeight);
        context.Fill();
    }
}
