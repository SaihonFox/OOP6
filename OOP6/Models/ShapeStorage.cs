using Avalonia;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace OOP6.Models;

public class ShapeStorage
{
	private readonly List<Shape> _items = [];
	public IReadOnlyList<Shape> Items => _items;

	public int Count => _items.Count;

	public IReadOnlyList<Shape> SelectedItems => [.._items.Where(s => s.IsSelected)];
	public int SelectedCount => _items.Count(s => s.IsSelected);

	public void Add(Shape shape)
	{
		_items.Add(shape);
		ListChanged?.Invoke();
	}

	public void Remove(Shape shape)
	{
		_items.Remove(shape);
		ListChanged?.Invoke();
	}

	public void Clear()
	{
		_items.Clear();
		ListChanged?.Invoke();
	}
	public void UnselectAll() => _items.ForEach(s => s.IsSelected = false);
	public void RemoveSelected()
	{
		_items.RemoveAll(s => s.IsSelected);
		ListChanged?.Invoke();
	}

	public void MoveSelected(int dx, int dy, Size area)
	{
		foreach (var shape in SelectedItems)
			shape.Move(dx, dy, area	);
	}
	public void ResizeSelected(int dWidth, int dHeight, Size area)
	{
		foreach (var shape in SelectedItems)
			shape.ResizeBy(dWidth, dHeight, area);
	}

	public async Task Save(TextWriter writer)
	{
		var lines = _items.Select(shape => shape.Save()).ToArray();
		await writer.WriteLineAsync(lines.Length.ToString(CultureInfo.InvariantCulture));

		foreach (var line in lines)
			await writer.WriteLineAsync(line);
	}

	public async Task Load(TextReader reader, ShapeFactory factory)
	{
		List<Shape> shapes = [];
		var line = await reader.ReadLineAsync();
		int? count = null;
		if (int.TryParse(line, NumberStyles.None, CultureInfo.InvariantCulture, out int savedCount))
		{
			count = savedCount;
			line = await reader.ReadLineAsync();
		}

		while (line != null)
		{
			if (!string.IsNullOrWhiteSpace(line))
			{
				if (shapes.Count == count)
					throw new FormatException("В файле больше фигур, чем указано в первой строке.");

				shapes.Add(factory.Load(line));
			}

			line = await reader.ReadLineAsync();
		}

		if (count.HasValue && shapes.Count != count.Value)
			throw new FormatException("В файле меньше фигур, чем указано в первой строке.");

		_items.Clear();
		_items.AddRange(shapes);
		ListChanged?.Invoke();
	}

	public event Action? ListChanged;

	public Shape? HitTest(Point point) => _items.AsEnumerable().Reverse().FirstOrDefault(x => x.HitTest(point));
}
