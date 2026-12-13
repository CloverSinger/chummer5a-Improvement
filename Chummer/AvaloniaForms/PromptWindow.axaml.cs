using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;

namespace Chummer.AvaloniaForms;

public partial class PromptWindow : Window
{
    private TextBlock _messageText;
    private Button _yesButton;
    private Button _noButton;
    private Button _okButton;

    public PromptWindow()
    {
        AvaloniaXamlLoader.Load(this);
        _messageText = this.FindControl<TextBlock>("MessageText");
        _yesButton = this.FindControl<Button>("YesButton");
        _noButton = this.FindControl<Button>("NoButton");
        _okButton = this.FindControl<Button>("OkButton");
    }

    public static async System.Threading.Tasks.Task<PromptResult> Show(
        Window owner, string message, string title, bool yesNo)
    {
        PromptWindow window = new PromptWindow();
        window.Title = title;
        window._messageText.Text = message;
        window._yesButton.IsVisible = yesNo;
        window._noButton.IsVisible = yesNo;
        window._okButton.IsVisible = !yesNo;
        object result = await window.ShowDialog<object>(owner);
        return result is PromptResult prompt ? prompt : PromptResult.Cancel;
    }

    private void Yes_Click(object sender, RoutedEventArgs e) => Close(PromptResult.Yes);
    private void No_Click(object sender, RoutedEventArgs e) => Close(PromptResult.No);
    private void Ok_Click(object sender, RoutedEventArgs e) => Close(PromptResult.Ok);
}