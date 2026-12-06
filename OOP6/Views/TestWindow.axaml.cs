using Avalonia.Controls;

namespace OOP6.Views;

public partial class TestWindow : Window
{
	public int I { get; set; }

	public TestWindow()
	{
		InitializeComponent();

		Content = I.ToString();
	}
}