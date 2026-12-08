using DotAndGame.Shared;
using Microsoft.Maui.Graphics;

namespace DotAndGame.Graphics;

/// <summary>
/// Рисует игровое поле и точки игроков.
/// Координаты точек относительные (0..1) и пересчитываются в пиксели
/// по текущим размерам поля.
/// </summary>
public class GameFieldDrawable : IDrawable
{
    private const float PointRadius = 6;

    public List<GamePoint> Points { get; } = new();

    public void Draw(
        ICanvas canvas,
        RectF dirtyRect)
    {
        canvas.FillColor = Colors.White;
        canvas.FillRectangle(dirtyRect);

        canvas.StrokeColor = Colors.LightGray;
        canvas.StrokeSize = 1;
        canvas.DrawRectangle(dirtyRect);

        foreach (GamePoint point in Points)
        {
            float x = point.X * dirtyRect.Width;
            float y = point.Y * dirtyRect.Height;

            canvas.FillColor = ParseColor(point.Color);
            canvas.FillCircle(x, y, PointRadius);
        }
    }

    private static Color ParseColor(string hex)
    {
        return Color.TryParse(hex, out Color? color) && color is not null
            ? color
            : Colors.Black;
    }
}
