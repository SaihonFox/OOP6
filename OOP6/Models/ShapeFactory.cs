using OOP6.Models.Shapes;

using System;

namespace OOP6.Models;

public abstract class ShapeFactory
{
	public Shape Load(string line)
	{
		var parts = line.Split('|', 2);
		if (parts.Length != 2)
			throw new FormatException("Неверная запись фигуры.");

		var shape = CreateShape(parts[0]);
		shape.Load(parts[1]);
		return shape;
	}

	protected abstract Shape CreateShape(string type);
}

public class CanvasShapeFactory : ShapeFactory
{
	protected override Shape CreateShape(string type) => type.ToLowerInvariant() switch
	{
		"circle" => new CircleShape(0, 0),
		"ellipse" => new EllipseShape(0, 0),
		"square" => new SquareShape(0, 0),
		"rectangle" => new RectangleShape(0, 0),
		"line" => new LineShape(0, 0),
		_ => throw new FormatException($"Неизвестная фигура: {type}.")
	};
}
