using Avalonia;
using Avalonia.Media;

using System;

namespace OOP6.Models.Shapes;

public class SquareShape(int x, int y, int width = 40, int height = 40, IBrush? fillColor = null, IBrush? borderColor = null) : Shape(x, y, width, height, fillColor, borderColor)
{
	public override ShapeType Type => ShapeType.Square;

	public override void Draw(DrawingContext context)
	{
		context.DrawRectangle(FillColor, new Pen(BorderColor), Bounds);
		DrawSelection(context);
	}

	public override bool HitTestBounds(Point point)
	{
		return Bounds.Contains(point);
	}

	public override void Load()
	{
		throw new NotImplementedException();
	}

	public override void ResizeBy(int widthDelta, int heightDelta, Size area)
	{
		int delta = widthDelta == 0 ? heightDelta : widthDelta;
		int size = (int)Math.Clamp(Width + delta, MinWidth, Math.Max(MinWidth, Math.Min(area.Width - X, area.Height - Y)));
		Width = Height = Math.Clamp(size, MinWidth, MaxWidth);
	}

	public override string Save()
	{
		throw new NotImplementedException();
	}
}