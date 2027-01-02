using System;
using Cairo;

namespace TrksEssentials.InventoryBar;

public enum BarIcon
{
    Sort,
    TakeAll,
    StoreAll,
    Trash,
    AutofillOn,
    AutofillOff,
    Notes
}

/// <summary>The pictures on the buttons, drawn on a grid of 24 x 24.</summary>
public static class BarIcons
{
    /// <param name="size">Width and height of the button in pixels.</param>
    public static void Draw(Context context, BarIcon icon, double size)
    {
        context.Save();
        context.Scale(size / 24, size / 24);
        context.LineWidth = 1.8;
        context.LineCap = LineCap.Round;
        context.LineJoin = LineJoin.Round;
        switch (icon)
        {
            case BarIcon.Sort:
                Line(context, (5, 7), (19, 7));
                Line(context, (5, 12), (15, 12));
                Line(context, (5, 17), (11, 17));
                break;
            case BarIcon.TakeAll:
                Box(context);
                Arrow(context, from: 15, to: 4.5);
                break;
            case BarIcon.StoreAll:
                Box(context);
                Arrow(context, from: 4.5, to: 15);
                break;
            case BarIcon.Trash:
                Line(context, (5, 7), (19, 7));
                Line(context, (10, 7), (10, 4.5), (14, 4.5), (14, 7));
                Line(context, (6.5, 7), (7.5, 19.5), (16.5, 19.5), (17.5, 7));
                Line(context, (10.2, 10.5), (10.5, 16));
                Line(context, (13.8, 10.5), (13.5, 16));
                break;
            case BarIcon.AutofillOn:
                Refill(context);
                break;
            case BarIcon.AutofillOff:
                Refill(context);
                Line(context, (5, 19), (19, 5));
                break;
            case BarIcon.Notes:
                Line(context, (6, 4.5), (18, 4.5), (18, 19.5), (6, 19.5), (6, 4.5));
                Line(context, (9, 9), (15, 9));
                Line(context, (9, 12.5), (15, 12.5));
                Line(context, (9, 16), (12.5, 16));
                break;
        }
        context.Restore();
    }

    private static void Box(Context context) => Line(context, (4.5, 12), (4.5, 19.5), (19.5, 19.5), (19.5, 12));

    private static void Arrow(Context context, double from, double to)
    {
        double head = to > from ? to - 4 : to + 4;
        Line(context, (12, from), (12, to));
        Line(context, (8, head), (12, to), (16, head));
    }

    // Three quarters of a circle that end in an arrow.
    private static void Refill(Context context)
    {
        context.NewPath();
        context.Arc(12, 12, 6.5, 0, 1.5 * Math.PI);
        context.Stroke();
        Line(context, (10, 2.5), (13, 5.5), (10, 8.5));
    }

    private static void Line(Context context, params (double X, double Y)[] points)
    {
        context.MoveTo(points[0].X, points[0].Y);
        foreach (var (x, y) in points[1..]) context.LineTo(x, y);
        context.Stroke();
    }
}
