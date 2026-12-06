using Avalonia;
using Avalonia.Media;

namespace OOP6.Models.Shapes;

public class RectangleShape(int x, int y, int width = 60, int height = 40, IBrush? fillColor = null, IBrush? borderColor = null) : Shape(x, y, width, height, fillColor, borderColor)
{
	public override ShapeType Type => ShapeType.Rectangle;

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
		throw new System.NotImplementedException();
	}

	public override string Save()
	{
		throw new System.NotImplementedException();
	}
}