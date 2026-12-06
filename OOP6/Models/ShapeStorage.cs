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

	public void ReplaceAll(IReadOnlyList<Shape> shapes)
	{
		// Снимаем копию до Clear, потому что переданный список может ссылаться на Items.
		var items = shapes.ToArray();
		_items.Clear();
		_items.AddRange(items);
		ListChanged?.Invoke();
	}

	public async Task Save(TextWriter writer)
	{
		// Собираем весь рисунок до записи в поток, чтобы во время await его не изменил интерфейс.
		using var content = new StringWriter(CultureInfo.InvariantCulture) { NewLine = writer.NewLine };
		// В заголовке считаются только объекты верхнего уровня.
		content.WriteLine(Count);

		// Номера начинаются заново в каждом файле и идут в порядке записи групп.
		int groupNumber = 0;
		foreach (var shape in _items)
			shape.Save(content, ref groupNumber);

		await writer.WriteAsync(content.ToString());
	}

	public async Task Load(TextReader reader, ShapeFactory factory)
	{
		List<Shape> shapes = [];
		var line = await reader.ReadLineAsync();
		// В старых файлах первой строкой могла быть сразу запись фигуры.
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
					throw new FormatException();

				// Для группы фабрика дочитает весь блок, поэтому здесь она считается одним объектом.
				shapes.Add(await factory.Load(line, reader));
			}

			line = await reader.ReadLineAsync();
		}

		// Проверка в конце ловит случай, когда файл закончился раньше указанного количества объектов.
		if (count.HasValue && shapes.Count != count.Value)
			throw new FormatException();

		// Заменяем рисунок только после чтения всего файла.
		ReplaceAll(shapes);
	}

	public event Action? ListChanged;

	public Shape? HitTest(Point point) => _items.AsEnumerable().Reverse().FirstOrDefault(x => x.HitTest(point));
}
