using Avalonia;
using Avalonia.Media;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace OOP6.Models.Shapes;

public class GroupShape : Shape
{
	private readonly List<Shape> _children;

	public GroupShape(IEnumerable<Shape> children) : base(0, 0)
	{
		_children = [..children];
		foreach (var shape in _children)
			shape.IsSelected = false;
	}

	public IReadOnlyList<Shape> Children => _children;
	public override ShapeType Type => ShapeType.Group;

	public override Rect Bounds
	{
		get
		{
			if (_children.Count == 0)
				return default;

			var bounds = _children[0].Bounds;
			for (int i = 1; i < _children.Count; i++)
				bounds = bounds.Union(_children[i].Bounds);

			return bounds;
		}
	}

	public override void Draw(DrawingContext context)
	{
		foreach (var shape in _children)
			shape.Draw(context);

		DrawSelection(context);
	}

	public override void Move(int dx, int dy, Size area)
	{
		var bounds = Bounds;
		int x = (int)Math.Clamp(bounds.X + dx, 0, Math.Max(0, area.Width - bounds.Width));
		int y = (int)Math.Clamp(bounds.Y + dy, 0, Math.Max(0, area.Height - bounds.Height));

		Offset(x - (int)bounds.X, y - (int)bounds.Y);
	}

	public override void Offset(int dx, int dy)
	{
		foreach (var shape in _children)
			shape.Offset(dx, dy);
	}

	public override void SetColors(IBrush fill, IBrush border)
	{
		base.SetColors(fill, border);
		foreach (var shape in _children)
			shape.SetColors(fill, border);
	}

	public override bool CanResizeBy(int widthDelta, int heightDelta, Size area) =>
		_children.All(shape => shape.CanResizeBy(widthDelta, heightDelta, area));

	public override void ResizeBy(int widthDelta, int heightDelta, Size area)
	{
		if (CanResizeBy(widthDelta, heightDelta, area))
			foreach (var shape in _children)
				shape.ResizeBy(widthDelta, heightDelta, area);
	}

	public override void Save(TextWriter writer, ref int groupNumber)
	{
		string number = (++groupNumber).ToString();
		writer.WriteLine($"Group {number}");

		foreach (var shape in _children)
			shape.Save(writer, ref groupNumber);

		writer.WriteLine($"end Group {number}");
	}

	public override async Task Load(string data, TextReader reader, ShapeFactory factory)
	{
		if (!int.TryParse(data, out int number) || number == 0)
			throw new FormatException();

		var end = $"end Group {data}";
		List<Shape> children = [];
		while (await reader.ReadLineAsync() is { } line)
		{
			if (line.Equals(end, StringComparison.OrdinalIgnoreCase))
			{
				_children.Clear();
				_children.AddRange(children);
				return;
			}

			// Закрывающая строка с другим номером означает, что вложенность в файле нарушена.
			if (line.StartsWith("end Group ", StringComparison.OrdinalIgnoreCase))
				throw new FormatException();

			// Если это подгруппа, фабрика прочитает её до собственной закрывающей строки.
			if (!string.IsNullOrWhiteSpace(line))
				children.Add(await factory.Load(line, reader));
		}

		throw new FormatException();
	}
}
