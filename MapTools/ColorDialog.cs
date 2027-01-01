using System;
using System.Collections.Generic;
using System.Linq;
using Cairo;
using TrksCore.Internal.Ui;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;

namespace TrksEssentials.MapTools;

/// <summary>Window to mix a colour with three sliders or to type its code. Own colours can be used again and removed.</summary>
public class ColorDialog : FrontDialog
{
    private const double Width = 340, Swatch = 24, SwatchSpace = 30;
    private const int SwatchesPerLine = 11;

    private readonly IReadOnlyList<string> own;
    private readonly Action<string> use, remove;

    // The exact colour, such as "#FF9D1C", and where the sliders are for it. They only know whole steps, so the code is what counts.
    private string code = "";
    private HsvColor color;

    // Writing the code into the field is not typing.
    private bool isUpdating;

    /// <param name="own">The saved colours. The window shows them again after a change.</param>
    /// <param name="use">Runs with the chosen colour, then the window closes.</param>
    public ColorDialog(ICoreClientAPI capi, IReadOnlyList<string> own, string start, Action<string> use, Action<string> remove) : base(capi)
    {
        this.own = own;
        this.use = use;
        this.remove = remove;
        if (!TakeCode(start)) TakeCode("#FF9D1C");
    }

    public override bool UnregisterOnClose => true;

    protected override string WindowId => "trksessentials-color";

    protected override string Title => Text("color-title");

    protected override (double Width, double Height) ContentSize => (Width, 254 + OwnHeight);

    protected override bool IsInFront => true;

    private double OwnHeight => own.Count == 0 ? 0 : 30 + Math.Ceiling(own.Count / (double)SwatchesPerLine) * SwatchSpace;

    private static string Text(string key) => Lang.Get($"{TrksEssentialsModSystem.LangDomain}:{key}");

    protected override void Build(UiPage page)
    {
        page.Add(new ColorSwatch(capi, page.At(0, 0, 60, 52), code, null), "preview", isInteractive: true);
        page.Text(76, 0, Width - 76, Text("color-code"));
        page.Input(76, 22, 130, code, onTyped: OnCode, key: "code").SetMaxLength(7);

        double y = 66;
        page.Text(0, y, Width, Text("color-hue"));
        page.Add(new UiDrawing(capi, page.At(0, y + 21, Width - 52, 5), DrawRainbow));
        page.Slider(0, y + 27, Width, color.Hue, 0, 360, "°", value => OnSlider(color with { Hue = value }), "hue");
        y += 54;
        page.Text(0, y, Width, Text("color-saturation"));
        page.Slider(0, y + 21, Width, color.Saturation, 0, 100, " %", value => OnSlider(color with { Saturation = value }), "saturation");
        y += 48;
        page.Text(0, y, Width, Text("color-brightness"));
        page.Slider(0, y + 21, Width, color.Brightness, 0, 100, " %", value => OnSlider(color with { Brightness = value }), "brightness");
        y += 54;

        if (own.Count > 0)
        {
            page.Text(0, y, Width, Text("color-own"));
            for (int i = 0; i < own.Count; i++)
            {
                string saved = own[i];
                page.Add(new ColorSwatch(capi, page.At(i % SwatchesPerLine * SwatchSpace, y + 24 + i / SwatchesPerLine * SwatchSpace, Swatch, Swatch), saved, () => OnOwn(saved)), isInteractive: true);
            }
            y += OwnHeight;
        }

        page.Button(0, y, 105, Text("color-cancel"), () => TryClose());
        page.Button(115, y, 105, Text("color-remove"), OnRemove, key: "remove");
        page.Button(Width - 110, y, 110, Text("color-use"), OnUse, UiButtonKind.Primary, "use");
    }

    protected override void OnBuilt(UiPage page) => ShowColor(writeCode: false);

    /// <summary>Brings every part of the window in line with the colour.</summary>
    private void ShowColor(bool writeCode)
    {
        Page!.Get<UiSlider>("hue")!.Value = color.Hue;
        Page.Get<UiSlider>("saturation")!.Value = color.Saturation;
        Page.Get<UiSlider>("brightness")!.Value = color.Brightness;
        Page.Get<ColorSwatch>("preview")!.Code = code;
        Page.Get<UiButton>("use")!.Enabled = true;
        Page.Get<UiButton>("remove")!.Enabled = own.Contains(code);
        if (!writeCode) return;

        isUpdating = true;
        Page.Get<UiTextInput>("code")!.SetValue(code);
        isUpdating = false;
    }

    /// <summary>False if this is not a colour.</summary>
    private bool TakeCode(string text)
    {
        if (!HsvColor.TryParse(text, out var read)) return false;
        code = "#" + text.Trim().TrimStart('#').ToUpperInvariant();
        color = read;
        return true;
    }

    private void OnSlider(HsvColor changed)
    {
        color = changed;
        code = color.ToHex();
        ShowColor(writeCode: true);
    }

    private void OnCode(string text)
    {
        if (isUpdating) return;
        if (TakeCode(text)) ShowColor(writeCode: false);
        else Page!.Get<UiButton>("use")!.Enabled = false;
    }

    private void OnOwn(string saved)
    {
        if (TakeCode(saved)) ShowColor(writeCode: true);
    }

    private void OnRemove()
    {
        remove(code);
        Rebuild();
    }

    private void OnUse()
    {
        TryClose();
        use(code);
    }

    private static void DrawRainbow(Context context, double x, double y, double width, double height)
    {
        using var rainbow = new LinearGradient(x, 0, x + width, 0);
        for (int hue = 0; hue <= 360; hue += 60)
        {
            var (red, green, blue) = new HsvColor(hue, 100, 100).ToRgb();
            rainbow.AddColorStop(hue / 360.0, new Color(red, green, blue));
        }
        context.SetSource(rainbow);
        context.Rectangle(x, y, width, height);
        context.Fill();
    }

    /// <summary>A field in one colour.</summary>
    private sealed class ColorSwatch(ICoreClientAPI capi, ElementBounds bounds, string code, Action? onChosen) : UiControl(capi, bounds)
    {
        public string Code { get; set; } = code;

        public override bool Focusable => onChosen != null;

        protected override object State => (Code, IsHovered && onChosen != null);

        protected override void Draw(Context context, double width, double height)
        {
            UiLook.Current.DrawInset(context, 0, 0, width, height);
            int rgb = ColorUtil.Hex2Int(Code);
            double border = scaled(IsHovered && onChosen != null ? 1 : 2);
            RoundRectangle(context, border, border, width - 2 * border, height - 2 * border, scaled(2));
            context.SetSourceRGB((rgb >> 16 & 255) / 255.0, (rgb >> 8 & 255) / 255.0, (rgb & 255) / 255.0);
            context.Fill();
        }

        protected override void OnClick(int x) => onChosen?.Invoke();
    }
}
