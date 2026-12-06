using Avalonia;
using Avalonia.Media;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace OOP6.Models.Shapes;

// Composite. У группы тот же базовый тип, что и у отдельной фигуры.
public class GroupShape : Shape
{
	// В списке могут быть обычные фигуры и другие группы.
	private readonly List<Shape> _children;

	public GroupShape(IEnumerable<Shape> children) : base(0, 0)
	{
		_children = [..children];
		// После группировки рамка выделения рисуется вокруг всей группы.
		foreach (var shape in _children)
			shape.IsSelected = false;
	}

	public IReadOnlyList<Shape> Children => _children;
	public override ShapeType Type => ShapeType.Group;

	// Рамка вычисляется по текущим границам детей и обновляется после их перемещения или изменения размера.
	public override Rect Bounds => GetBounds(shape => shape.Bounds);

	// При движении запас для клика по отрезку не считается частью фигуры.
	internal override Rect MovementBounds => GetBounds(shape => shape.MovementBounds);

	Rect GetBounds(Func<Shape, Rect> getBounds)
	{
		if (_children.Count == 0)
			return default;

		var bounds = getBounds(_children[0]);
		for (int i = 1; i < _children.Count; i++)
			bounds = bounds.Union(getBounds(_children[i]));

		return bounds;
	}

	public override void Draw(DrawingContext context)
	{
		foreach (var shape in _children)
			shape.Draw(context);

		DrawSelection(context);
	}

	// Щелчок внутри общей рамки, включая промежутки между фигурами, выбирает группу.
	public override bool HitTest(Point point) => Bounds.Contains(point);

	public override void Move(int dx, int dy, Size area)
	{
		// Ограничиваем каждую ось отдельно, чтобы группа могла скользить вдоль края.
		var bounds = MovementBounds;
		int x = (int)Math.Clamp(bounds.X + dx, 0, Math.Max(0, area.Width - bounds.Width));
		int y = (int)Math.Clamp(bounds.Y + dy, 0, Math.Max(0, area.Height - bounds.Height));

		Offset(x - (int)bounds.X, y - (int)bounds.Y);
	}

	public override void Offset(int dx, int dy)
	{
		// Если ребёнок тоже группа, его Offset передаст смещение ещё на уровень ниже.
		foreach (var shape in _children)
			shape.Offset(dx, dy);
	}

	public override void SetColors(IBrush fill, IBrush border)
	{
		base.SetColors(fill, border);
		// Виртуальный вызов применит цвета и к фигурам внутри подгрупп.
		foreach (var shape in _children)
			shape.SetColors(fill, border);
	}

	public override bool CanResizeBy(int widthDelta, int heightDelta, Size area) =>
		_children.All(shape => shape.CanResizeBy(widthDelta, heightDelta, area));

	public override void ResizeBy(int widthDelta, int heightDelta, Size area)
	{
		// Сначала проверяем всех детей, иначе размер мог бы измениться только у части фигур.
		if (!CanResizeBy(widthDelta, heightDelta, area))
			return;

		foreach (var shape in _children)
			shape.ResizeBy(widthDelta, heightDelta, area);
	}

	public override void Save(TextWriter writer, ref int groupNumber)
	{
		// Запоминаем свой номер, чтобы закрыть эту группу после записи всех вложенных блоков.
		string number = (++groupNumber).ToString(CultureInfo.InvariantCulture);
		writer.WriteLine($"Group {number}");

		foreach (var shape in _children)
			shape.Save(writer, ref groupNumber);

		writer.WriteLine($"end Group {number}");
	}

	public override async Task Load(string data, TextReader reader, ShapeFactory factory)
	{
		if (!int.TryParse(data, NumberStyles.None, CultureInfo.InvariantCulture, out int number) || number == 0)
			throw new FormatException();

		// Дети остаются во временном списке до закрывающей строки с номером этой группы.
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

		// Файл закончился до закрывающей строки.
		throw new FormatException();
	}
}
