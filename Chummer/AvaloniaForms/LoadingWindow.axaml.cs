using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;

namespace Chummer.AvaloniaForms;

public partial class LoadingWindow : Window, ILoadProgress
{
    private TextBlock _statusText;
    private ProgressBar _loadProgress;

    public LoadingWindow()
    {
        AvaloniaXamlLoader.Load(this);
        _statusText = this.FindControl<TextBlock>("StatusText");
        _loadProgress = this.FindControl<ProgressBar>("LoadProgress");
    }

    public void Reset(int maximum)
    {
        Dispatcher.UIThread.Post(() =>
        {
            _statusText.Text = "Loading...";
            _loadProgress.Value = 0;
            _loadProgress.Maximum = maximum;
        });
    }

    public void Step(string name)
    {
        Dispatcher.UIThread.Post(() =>
        {
            _statusText.Text = string.IsNullOrEmpty(name) ? "Loading..." : name;
            _loadProgress.Value = System.Math.Min(_loadProgress.Value + 1, _loadProgress.Maximum);
        });
    }
}