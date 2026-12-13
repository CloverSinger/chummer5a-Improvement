using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace Chummer.AvaloniaForms;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
