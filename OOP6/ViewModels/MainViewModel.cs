using Avalonia;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Platform.Storage;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Newtonsoft.Json;

using OOP6.Models;
using OOP6.Models.Shapes;
using OOP6.Views;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

namespace OOP6.ViewModels;

public partial class MainViewModel : ViewModelBase
{
	private readonly ShapeStorage _storage = new ShapeStorage();

	MainWindow View = default!;

	public IReadOnlyList<Shape> Items => _storage.Items;
	public IReadOnlyList<Shape> SelectedItems => _storage.SelectedItems;
	public int ItemsCount => Items.Count;
	public int SelectedItemsCount => _storage.SelectedCount;

	public string SelectedItemsText => $"{SelectedItemsCount}/{ItemsCount}";
	public string SelectedItemPos => SelectedItemsCount == 1 ? $"X: {SelectedItems[0].X} Y: {SelectedItems[0].Y}" : "";
	public string SelectedItemSize => SelectedItemsCount == 1 ? $"Width: {SelectedItems[0].Width} Height: {SelectedItems[0].Height}" : "";
	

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

	[ObservableProperty]
	private string commands = "";

	[RelayCommand]
	async Task Save()
	{
		var saveFile = await View.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions { DefaultExtension = "json", SuggestedFileName = "shapes.json", SuggestedFileType = FilePickerFileTypes.Json, FileTypeChoices = [FilePickerFileTypes.Json] });
		if (saveFile == null)
			return;

		using var sw = new StreamWriter(await saveFile.OpenWriteAsync());
		await sw.WriteLineAsync(JsonConvert.SerializeObject((IEnumerable<Shape>)[.._storage.Items], Formatting.Indented));
	}

	[RelayCommand]
	async Task Load()
	{
		List<Shape> shapes = [];

		var openFile = await View.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { AllowMultiple = false, SuggestedFileName = "shapes.json", SuggestedFileType = FilePickerFileTypes.Json, FileTypeFilter = [FilePickerFileTypes.Json] });
		Commands = "Open file: ";
		if (openFile.Count == 0)
			return;
		Commands += $"{openFile.Count}\n";
		try
		{
			using var sr = new StreamReader(await openFile[0].OpenReadAsync());
			string line = await sr.ReadToEndAsync();
			shapes = [..JsonConvert.DeserializeObject<IEnumerable<Shape>>(line)!.Select(s => {
				return (Shape)(s.Type switch {
					ShapeType.Circle => new CircleShape(s.X, s.Y, s.Width, s.Height, s.FillColor, s.BorderColor),
					ShapeType.Ellipse => new EllipseShape(s.X, s.Y, s.Width, s.Height, s.FillColor, s.BorderColor),
					ShapeType.Square => new SquareShape(s.X, s.Y, s.Width, s.Height, s.FillColor, s.BorderColor),
					ShapeType.Rectangle => new RectangleShape(s.X, s.Y, s.Width, s.Height, s.FillColor, s.BorderColor),
					_ => throw new NotImplementedException()
				});
			})];
		} catch(Exception e) {
			Commands += $"Error: {e.GetType().FullName} - {e}";
		}

		foreach (var shape in shapes)
			_storage.Add(shape);
		Update();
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
		foreach (var shape in _storage.SelectedItems)
		{
			var colors = color.Split(";");
			shape.FillColor = SolidColorBrush.Parse(colors[0]);
			shape.BorderColor = SolidColorBrush.Parse(colors[1]);
		}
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