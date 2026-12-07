using Avalonia;
using Avalonia.Media;

using System;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;

namespace OOP6.Models;

public abstract class Shape(int x, int y, int width = 40, int height = 40, IBrush? fillColor = null, IBrush? borderColor = null) : ISaveLoad
{
	public const int MinWidth = 20;
	public const int MaxWidth = 2000;
	public const int MinHeight = 20;
	public const int MaxHeight = 2000;

	public abstract ShapeType Type { get; }

	public int X { get; set; } = x;
	public int Y { get; set; } = y;

	public int Height { get; set; } = height;
	public int Width { get; set; } = width;

	public bool IsSelected { get; set; }

	public IBrush FillColor { get; set; } = fillColor ?? Brushes.MediumAquamarine;
	public IBrush BorderColor { get; set; } = borderColor ?? Brushes.Blue;

	public virtual Rect Bounds => new Rect(X, Y, Math.Clamp(Width, MinWidth, MaxWidth), Math.Clamp(Height, MinHeight, MaxHeight));

	internal virtual Rect MovementBounds => new Rect(X, Y, Width, Height);

	public abstract void Draw(DrawingContext context);

	protected void DrawSelection(DrawingContext context)
	{
		if (!IsSelected)
			return;
		
		var pen = new Pen(Brushes.Black, 1.5, DashStyle.Dash);
		context.DrawRectangle(null, pen, Bounds.Inflate(3));
	}

	public abstract bool HitTest(Point point);

	public virtual void Move(int dx, int dy, Size area)
	{
		X = (int)Math.Clamp(X + dx, 0, Math.Max(0, area.Width - Width));
		Y = (int)Math.Clamp(Y + dy, 0, Math.Max(0, area.Height - Height));
	}

	public virtual void Offset(int dx, int dy)
	{
		X += dx;
		Y += dy;
	}

	// Для обычной фигуры меняются две кисти, группа переопределяет этот метод для своих детей.
	public virtual void SetColors(IBrush fill, IBrush border)
	{
		FillColor = fill;
		BorderColor = border;
	}

	// Предварительная проверка для группы. Она проверяет запрошенный размер до изменения полей.
	public virtual bool CanResizeBy(int widthDelta, int heightDelta, Size area)
	{
		int width = Width + widthDelta;
		int height = Height + heightDelta;
		return width >= MinWidth && width <= MaxWidth && width <= area.Width - X &&
			height >= MinHeight && height <= MaxHeight && height <= area.Height - Y;
	}

	public virtual void ResizeBy(int widthDelta, int heightDelta, Size area)
	{
		int width = (int)Math.Clamp(Width + widthDelta, MinWidth, Math.Min(MaxWidth, area.Width - X));
		int height = (int)Math.Clamp(Height + heightDelta, MinHeight, Math.Min(MaxHeight, area.Height - Y));

		Width = Math.Clamp(width, MinWidth, MaxWidth);
		Height = Math.Clamp(height, MinHeight, MaxHeight);
	}

	// Обычная фигура целиком помещается в одну строку.
	public virtual Task Load(string data, TextReader reader, ShapeFactory factory)
	{
		static string ReadValue(string field, string name)
		{
			var parts = field.Split('=', 2);
			if (parts.Length != 2 || parts[0] != name)
				throw new FormatException();

			return parts[1];
		}

		// В строке ожидаются шесть последовательных полей key=value.
		var values = data.Split(';');
		if (values.Length != 6)
			throw new FormatException();

		X = int.Parse(ReadValue(values[0], "x"), CultureInfo.InvariantCulture);
		Y = int.Parse(ReadValue(values[1], "y"), CultureInfo.InvariantCulture);
		Width = int.Parse(ReadValue(values[2], "width"), CultureInfo.InvariantCulture);
		Height = int.Parse(ReadValue(values[3], "Height"), CultureInfo.InvariantCulture);
		FillColor = SolidColorBrush.Parse(ReadValue(values[4], "FillColor"));
		BorderColor = SolidColorBrush.Parse(ReadValue(values[5], "BorderColor"));
		return Task.CompletedTask;
	}

	// Invariant сохраняет числа в одном формате при разных настройках системы.
	public virtual void Save(TextWriter writer, ref int groupNumber) =>
		writer.WriteLine(FormattableString.Invariant($"{Type}|x={X};y={Y};width={Width};Height={Height};FillColor={FillColor};BorderColor={BorderColor}"));
}
