using Avalonia;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Platform.Storage;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using OOP6.Models;
using OOP6.Models.Shapes;
using OOP6.Views;

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace OOP6.ViewModels;

public partial class MainViewModel : ViewModelBase
{
	private readonly ShapeStorage _storage = new ShapeStorage();
	private readonly ShapeFactory _shapeFactory = new CanvasShapeFactory();

	MainWindow View = default!;

	public IReadOnlyList<Shape> Items => _storage.Items;
	public IReadOnlyList<Shape> SelectedItems => _storage.SelectedItems;
	public int ItemsCount => Items.Count;
	public int SelectedItemsCount => _storage.SelectedCount;

	public string SelectedItemsText => $"{SelectedItemsCount}/{ItemsCount}";
	private Shape? SelectedItem => SelectedItemsCount == 1 ? SelectedItems[0] : null;
	// Для группы выводим координаты и размер общей рамки.
	public string SelectedItemPos => SelectedItem switch
	{
		GroupShape group => $"X: {group.Bounds.X} Y: {group.Bounds.Y}",
		Shape shape => $"X: {shape.X} Y: {shape.Y}",
		_ => ""
	};
	public string SelectedItemSize => SelectedItem switch
	{
		GroupShape group => $"Width: {group.Bounds.Width} Height: {group.Bounds.Height}",
		Shape shape => $"Width: {shape.Width} Height: {shape.Height}",
		_ => ""
	};
	

	public MainViewModel()
	{
		_storage.ListChanged += () =>
		{
			Update();
		};
	}

	public void SetView(MainWindow view) => View = view;
	
	[RelayCommand]
	void ClearCanvas()
	{
		_storage.Clear();
		Update();
	}

	[RelayCommand]
	void SelectAll()
	{
		foreach (var item in _storage.Items)
			item.IsSelected = true;
		Update();
	}

	[RelayCommand]
	void ToggleSelection(Shape shape)
	{
		shape.IsSelected = !shape.IsSelected;
		Update();
	}

	[RelayCommand]
	void GroupSelected()
	{
		var selected = SelectedItems;
		if (selected.Count < 2)
			return;

		List<Shape> shapes = [..Items];
		// Выбранные фигуры уходят с верхнего уровня и становятся детьми группы.
		shapes.RemoveAll(shape => shape.IsSelected);
		shapes.Add(new GroupShape(selected) { IsSelected = true });
		_storage.ReplaceAll(shapes);
	}

	[RelayCommand]
	void UngroupSelected()
	{
		List<Shape> shapes = [..Items];
		bool changed = false;
		// Идём с конца, чтобы раскрыть только выбранные группы исходного списка.
		for (int i = shapes.Count - 1; i >= 0; i--)
		{
			if (shapes[i] is not GroupShape { IsSelected: true } group)
				continue;

			foreach (var shape in group.Children)
				shape.IsSelected = true;

			// На место группы вставляем её непосредственных детей. Подгруппы остаются целыми.
			shapes.RemoveAt(i);
			shapes.InsertRange(i, group.Children);
			changed = true;
		}

		if (changed)
			_storage.ReplaceAll(shapes);
	}


	private static readonly FilePickerFileType OOPFileType = new("OOP") { Patterns = ["*.oop"] };

	[RelayCommand]
	async Task Save()
	{
		try
		{
			var saveFile = await View.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
			{
				DefaultExtension = "oop",
				SuggestedFileName = "shapes.oop",
				SuggestedFileType = OOPFileType,
				FileTypeChoices = [OOPFileType]
			});
			if (saveFile == null)
				return;

			await using var sw = new StreamWriter(await saveFile.OpenWriteAsync());
			// При записи поверх старого файла убираем его остаток, если новый рисунок короче.
			if (sw.BaseStream.CanSeek)
				sw.BaseStream.SetLength(0);

			await _storage.Save(sw);
		}
		catch {}
	}

	[RelayCommand]
	async Task Load()
	{
		try
		{
			var openFile = await View.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
			{
				AllowMultiple = false,
				FileTypeFilter = [OOPFileType]
			});
			if (openFile.Count == 0)
				return;

			using var sr = new StreamReader(await openFile[0].OpenReadAsync());
			// Хранилище заменит текущий рисунок после успешного чтения файла.
			await _storage.Load(sr, _shapeFactory);
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException or OverflowException) {}
	}

	void Update()
	{
		OnPropertyChanged(nameof(Items));
		OnPropertyChanged(nameof(SelectedItems));
		OnPropertyChanged(nameof(ItemsCount));
		OnPropertyChanged(nameof(SelectedItemsCount));
		
		OnPropertyChanged(nameof(SelectedItemsText));
		OnPropertyChanged(nameof(SelectedItemPos));
		OnPropertyChanged(nameof(SelectedItemSize));

		CanvasUpdate?.Invoke(this, EventArgs.Empty);
	}

	Size _canvasSize;
	public void SetCanvasSize(Size size)
	{
		_canvasSize = size;

		foreach (var shape in _storage.Items)
			shape.Move(0, 0, _canvasSize);
	}

	void MoveSelected(int dx, int dy)
	{
		_storage.MoveSelected(dx, dy, _canvasSize);
		Update();
	}

	void ResizeSelected(int dWidth, int dHeight)
	{
		_storage.ResizeSelected(dWidth, dHeight, _canvasSize);
		Update();
	}

	[ObservableProperty]
	private Color _defaultColorFill = Colors.Yellow;
	[ObservableProperty]
	private Color _defaultColorBorder = Colors.LimeGreen;

	[RelayCommand]
	void ChangeColorSelected(string color)
	{
		var colors = color.Split(";");
		var fill = SolidColorBrush.Parse(colors[0]);
		var border = SolidColorBrush.Parse(colors[1]);
		// Для выбранной группы SetColors передаст обе кисти всем её детям.
		foreach (var shape in _storage.SelectedItems)
			shape.SetColors(fill, border);
		Update();
	}

	Point? _pointer;
	public void PointerPress(Point point, bool ctrlPress = false)
	{
		_pointer = point;
		if(ActiveChoose != EChoose.Choose)
		{
			_storage.UnselectAll();
			AddShape(point);
			Update();
			return;
		}

		Shape? shapeHit = _storage.HitTest(point);
		if (!ctrlPress)
			_storage.UnselectAll();

		shapeHit?.IsSelected = ctrlPress ? !shapeHit.IsSelected : true;
		Update();
	}

	public void PointerMove(Point point)
	{
		if (_pointer == null)
			return;

		int dx = (int)(point.X - _pointer.Value.X);
		int dy = (int)(point.Y - _pointer.Value.Y);
		_storage.MoveSelected(dx, dy, _canvasSize);
		_pointer = point;
		Update();
	}

	public void PointerRelease()
	{
		_pointer = null;
	}

	void AddShape(Point point)
	{
		int width = 40, height = 40;
		int x = (int)Math.Clamp(point.X - 40 / 2, 0, Math.Max(0, _canvasSize.Width - width));
		int y = (int)Math.Clamp(point.Y - height / 2, 0, Math.Max(0, _canvasSize.Height - height));
		Shape shape = ActiveChoose switch
		{
			EChoose.Circle => new CircleShape(x, y, width, height, new SolidColorBrush(DefaultColorFill), new SolidColorBrush(DefaultColorBorder)),
			EChoose.Ellipse => new EllipseShape(x, y, 60, height, new SolidColorBrush(DefaultColorFill), new SolidColorBrush(DefaultColorBorder)),
			EChoose.Square => new SquareShape(x, y, width, height, new SolidColorBrush(DefaultColorFill), new SolidColorBrush(DefaultColorBorder)),
			EChoose.Rectangle => new RectangleShape(x, y, 60, height, new SolidColorBrush(DefaultColorFill), new SolidColorBrush(DefaultColorBorder)),
			EChoose.Line => new LineShape((int)Math.Clamp(point.X - 60 / 2, 0, Math.Max(0, _canvasSize.Width - 60)), (int)Math.Clamp(point.Y - 1 / 2, 0, Math.Max(0, _canvasSize.Height - height)), 60, new SolidColorBrush(DefaultColorBorder)),
			_ => throw new NotImplementedException(),
		};
		_storage.Add(shape);
		Update();
	}

	public void HandleKey(Key key, bool shift)
	{

		if(shift)
		{
			switch(key)
			{
				case Key.Right:
					ResizeSelected(5, 0);
					return;
				case Key.Left:
					ResizeSelected(-5, 0);
					return;
				case Key.Down:
					ResizeSelected(0, 5);
					return;
				case Key.Up:
					ResizeSelected(0, -5);
					return;
			}
		}

		int dx = 0, dy = 0;
		switch(key)
		{
			case Key.Right:
				dx = 5;
				break;
			case Key.Left:
				dx = -5;
				break;
			case Key.Up:
				dy = -5;
				break;
			case Key.Down:
				dy = 5;
				break;
			case Key.Delete:
				_storage.RemoveSelected();
				break;
		}
		MoveSelected(dx, dy);
		Update();
	}



	public event EventHandler? CanvasUpdate;



	[ObservableProperty]
	EChoose _activeChoose = EChoose.Choose;
	public enum EChoose
	{
		Choose,
		Circle, Ellipse,
		Square, Rectangle,
		Line
	}

	public bool IsChoose => ActiveChoose == EChoose.Choose;
	public bool IsCircle => ActiveChoose == EChoose.Circle;
	public bool IsEllipse => ActiveChoose == EChoose.Ellipse;
	public bool IsSquare => ActiveChoose == EChoose.Square;
	public bool IsRectangle => ActiveChoose == EChoose.Rectangle;
	public bool IsLine => ActiveChoose == EChoose.Line;

	[RelayCommand]
	private void ChooseTool(string toolName)
	{
		if (Enum.TryParse<EChoose>(toolName, true, out var tool))
			ActiveChoose = tool;
	}
}
