using Avalonia;
using Avalonia.Media;

using System;

namespace OOP6.Models.Shapes;

public class LineShape(int x, int y, int width = 60, IBrush? borderColor = null) : Shape(x, y, width, 1, borderColor: borderColor)
{
	public override ShapeType Type => ShapeType.Line;

	public override Rect Bounds => new Rect(X - 5, Y - 5, Math.Clamp(Width + 10, MinWidth, MaxWidth), Math.Clamp(Height + 10, 1, MaxHeight));

	public override void Draw(DrawingContext context)
	{
		context.DrawLine(new Pen(BorderColor), new Point(X, Y), new Point(X + Width, Y));
		DrawSelection(context);
	}

	public override bool HitTestBounds(Point point)
	{
		return Bounds.Contains(point);
	}

	public override void ResizeBy(int widthDelta, int heightDelta, Size area)
	{
		int delta = widthDelta == 0 ? heightDelta : widthDelta;
		int size = (int)Math.Clamp(Width + delta, MinWidth, Math.Max(20, area.Width - X));
		Width = Math.Clamp(size, MinWidth, MaxWidth);
	}

	public override void Load()
	{
		throw new NotImplementedException();
	}

	public override string Save()
	{
		throw new NotImplementedException();
	}
}