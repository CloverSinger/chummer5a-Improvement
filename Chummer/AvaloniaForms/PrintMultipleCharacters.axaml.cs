using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Markup.Xaml;

namespace Chummer.AvaloniaForms;

public partial class PrintMultipleCharacters : Window
{
    private ListBox LstCharacters;
    private Button CmdPrint;
    private ProgressBar PrgProgress;
    private readonly ObservableCollection<CharacterFileEntry> _files = new ObservableCollection<CharacterFileEntry>();
    private readonly CancellationTokenSource _lifetime = new CancellationTokenSource();

    public PrintMultipleCharacters()
    {
        AvaloniaXamlLoader.Load(this);
        LstCharacters = this.FindControl<ListBox>("LstCharacters");
        CmdPrint = this.FindControl<Button>("CmdPrint");
        PrgProgress = this.FindControl<ProgressBar>("PrgProgress");
        LstCharacters.ItemsSource = _files;
    }

    public IReadOnlyList<string> FilePaths
    {
        get
        {
            string[] paths = new string[_files.Count];
            for (int i = 0; i < _files.Count; i++)
                paths[i] = _files[i].Path;
            return paths;
        }
    }

    private async void CmdSelectCharacter_Click(object sender, RoutedEventArgs e)
    {
        if (_lifetime.IsCancellationRequested)
            return;

        IReadOnlyList<IStorageFile> files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = Title,
            AllowMultiple = true,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("Chummer5")
                {
                    Patterns = new[] { "*.chum5", "*.chum5lz" }
                },
                new FilePickerFileType("All files")
                {
                    Patterns = new[] { "*.*" }
                }
            }
        });

        foreach (IStorageFile file in files)
        {
            string path = file.TryGetLocalPath();
            if (string.IsNullOrEmpty(path))
                path = file.Path.IsAbsoluteUri ? file.Path.LocalPath : file.Path.ToString();
            _files.Add(new CharacterFileEntry(string.IsNullOrEmpty(file.Name) ? path : file.Name, path));
            file.Dispose();
        }

        CmdPrint.IsEnabled = true;
        PrgProgress.Value = 0;
    }

    private void CmdDelete_Click(object sender, RoutedEventArgs e)
    {
        if (LstCharacters.SelectedItem is CharacterFileEntry entry)
        {
            _files.Remove(entry);
            CmdPrint.IsEnabled = true;
            PrgProgress.Value = 0;
        }
    }

    private async void CmdPrint_Click(object sender, RoutedEventArgs e)
    {
        CmdPrint.IsEnabled = false;
        try
        {
            await DoPrintAsync(_lifetime.Token).ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
            // Window is closing.
        }
        finally
        {
            PrgProgress.Value = 0;
            CmdPrint.IsEnabled = true;
        }
    }

    private Task DoPrintAsync(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        PrgProgress.Value = 0;
        PrgProgress.Maximum = Math.Max(_files.Count, 1);
        // Character loading and CharacterSheetViewer stay on the WinForms form until that window is ported.
        return Task.CompletedTask;
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        _lifetime.Cancel();
        base.OnClosing(e);
    }

    protected override void OnClosed(EventArgs e)
    {
        _lifetime.Dispose();
        base.OnClosed(e);
    }

    private sealed class CharacterFileEntry
    {
        public CharacterFileEntry(string displayName, string path)
        {
            DisplayName = displayName;
            Path = path;
        }

        public string DisplayName { get; }

        public string Path { get; }

        public override string ToString() => DisplayName;
    }
}
