using System;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace TrksEssentials.InventoryBar;

/// <summary>What a button in the bar shows and does.</summary>
public record BarAction(BarIcon Icon, string TextKey, Action Run);

/// <summary>A small button with a picture. It never takes the keyboard, so Enter cannot press it again later.</summary>
public class BarButton : GuiElementControl
{
    private readonly BarAction action;
    private LoadedTexture normal, hovered;
    private bool isPressed;

    public BarButton(ICoreClientAPI capi, ElementBounds bounds, BarAction action) : base(capi, bounds)
    {
        this.action = action;
        normal = new LoadedTexture(capi);
        hovered = new LoadedTexture(capi);
    }

    public override bool Focusable => false;

    public override void ComposeElements(Context context, ImageSurface surface)
    {
        Bounds.CalcWorldBounds();
        Draw(isHovered: false, ref normal);
        Draw(isHovered: true, ref hovered);
    }

    public override void RenderInteractiveElements(float deltaTime)
    {
        var texture = IsPositionInside(api.Input.MouseX, api.Input.MouseY) ? hovered : normal;
        api.Render.Render2DTexturePremultipliedAlpha(texture.TextureId, Bounds.renderX, Bounds.renderY, Bounds.OuterWidth, Bounds.OuterHeight);
    }

    public override void OnMouseDownOnElement(ICoreClientAPI api, MouseEvent args)
    {
        base.OnMouseDownOnElement(api, args);
        isPressed = args.Button == EnumMouseButton.Left;
    }

    public override void OnMouseUp(ICoreClientAPI api, MouseEvent args)
    {
        bool isClick = isPressed && IsPositionInside(args.X, args.Y);
        isPressed = false;
        if (!isClick) return;
        args.Handled = true;
        api.Gui.PlaySound("menubutton_press");
        action.Run();
    }

    public override void Dispose()
    {
        base.Dispose();
        normal.Dispose();
        hovered.Dispose();
    }

    private void Draw(bool isHovered, ref LoadedTexture texture)
    {
        using var surface = new ImageSurface(Format.Argb32, (int)Bounds.OuterWidth, (int)Bounds.OuterHeight);
        using var context = genContext(surface);
        RoundRectangle(context, 0, 0, Bounds.OuterWidth, Bounds.OuterHeight, GuiStyle.ElementBGRadius);
        context.SetSourceRGBA(1, 1, 1, isHovered ? 0.22 : 0.08);
        context.Fill();
        EmbossRoundRectangleElement(context, 0, 0, Bounds.OuterWidth, Bounds.OuterHeight, inverse: false, 1);

        double[] color = isHovered ? GuiStyle.ActiveButtonTextColor : GuiStyle.DialogDefaultTextColor;
        context.SetSourceRGBA(color[0], color[1], color[2], 1);
        BarIcons.Draw(context, action.Icon, Bounds.OuterWidth);
        generateTexture(surface, ref texture);
    }
}
