using System;
using System.Text;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using NLog;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using System.IO;
using System.Collections.Generic;
namespace Chummer.AvaloniaForms;


public partial class MainWindow : Window
{
    private bool _blnAbleToReceiveData;
    private int _intFormClosing;
    private static readonly Lazy<Logger> s_ObjLogger = new Lazy<Logger>(LogManager.GetCurrentClassLogger);
    private static Logger Log => s_ObjLogger.Value;

    private PrintMultipleCharacters _frmOpenPrintMultipleCharacters;
    private readonly DispatcherTimer _tmrCharactersToOpenCheck = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
    private readonly DispatcherTimer _tmrPerformLayoutCheck = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
    private readonly string _strCurrentVersion;
    private readonly CancellationTokenSource _objGenericCancellationTokenSource = new CancellationTokenSource();
    private readonly CancellationToken _objGenericToken;

    public MainWindow() : this(null)
    {
    }

    public MainWindow(IReadOnlyList<string> paths)
    {
        _objGenericToken = _objGenericCancellationTokenSource.Token;
        _strCurrentVersion = GetType().Assembly.GetName().Version?.ToString(3) ?? string.Empty;
        AvaloniaXamlLoader.Load(this);
        toolStrip = this.FindControl<CommandBar>("toolStrip");
        Title = BuildMainTitle();
        if (paths == null || paths.Count == 0)
            return;
        string[] opening = new string[paths.Count];
        for (int i = 0; i < paths.Count; i++)
            opening[i] = paths[i];
        Opened += async (_, __) =>
        {
            foreach (string path in opening)
            {
                if (string.IsNullOrWhiteSpace(path))
                    continue;
                await OpenPath(path);
            }
        };
    }

    // public CommandBar MainToolStrip => toolStrip;
    private CommandBar toolStrip;
    public Task<string> GetMainTitleAsync(CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        _objGenericToken.ThrowIfCancellationRequested();
        return Task.FromResult(BuildMainTitle());
    }

    public bool IsClosing => _intFormClosing > 0;

    private void MnuFilePrintMultiple_Click(object sender, RoutedEventArgs e)
    {
        PrintMultipleCharacters frm = _frmOpenPrintMultipleCharacters;
        if (frm == null || !frm.IsVisible)
        {
            frm = new PrintMultipleCharacters();
            _frmOpenPrintMultipleCharacters = frm;
            frm.Closed += OnPrintMultipleCharactersClosed;
            frm.Show(this);
            Log.Info("Opened Print Multiple Characters");
        }
        else
            frm.Activate();
    }

    private void OnPrintMultipleCharactersClosed(object sender, EventArgs e)
    {
        if (ReferenceEquals(_frmOpenPrintMultipleCharacters, sender))
            _frmOpenPrintMultipleCharacters = null;
    }

    private void MnuExit_Click(object sender, RoutedEventArgs e) => Close();

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        Interlocked.Increment(ref _intFormClosing);
        _tmrCharactersToOpenCheck.Stop();
        _tmrPerformLayoutCheck.Stop();
        _objGenericCancellationTokenSource.Cancel();
        base.OnClosing(e);
    }

    private string BuildMainTitle()
    {
        string product = GetType().Assembly.GetCustomAttribute<AssemblyProductAttribute>()?.Product ?? "Chummer5a";
        string title = product + " - Version " + _strCurrentVersion;
#if DEBUG
        title += " DEBUG BUILD";
#endif
        return title;
    }

    private async void OpenFile(object sender, RoutedEventArgs e)
    {
        IReadOnlyList<IStorageFile> files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Open",
            AllowMultiple = false,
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
            try
            {
                await OpenPath(path);
            }
            finally
            {
                file.Dispose();
            }
        }
    }

    private async Task OpenPath(string path)
    {
        LoadingWindow progress = new LoadingWindow();
        progress.Show(this);
        progress.Reset(1);
        progress.Step(Path.GetFileName(path));
        // todo: load xml for comrpessed files
        string xml = string.Empty;
        try
        {
            if (path.EndsWith(".chum5lz")) 
            {
                xml = await LZMARead(path);
            }
            else
            {
                xml = await XMLRead(path);
            }
        }
        catch (Exception ex)
        {
            xml = ex.Message;
        }
        progress.Close();
        string text = string.Empty;
        CharacterFile character = new CharacterFile();
        try
        {
            character.FromXml(xml);
        }
        catch (Exception ex)
        {
            text = ex.Message;
        }
        CharacterWindow window = new CharacterWindow(character);
        window.Show(this);
#if DEBUG
        
        // try
        // {
        //     foreach (CharacterNode attribute in character.Attributes)
        //     {
        //         text += attribute.Field("name") + " - " + attribute.Field("totalvalue") + "\n";
        //     }
        // }
        // catch (Exception ex)
        // {
        //     text = ex.Message;
        // }
        // try 
        // {
        //     Window viewXML = new Window
        //     {
        //         Title = "XML",
        //         Width = 800,
        //         Height = 600,
        //         Content = new TextBox
        //         {
        //             Text = xml,
        //             IsReadOnly = true,
        //             AcceptsReturn = true
        //         }
        //     };
        //     Window viewer = new Window
        //     {
        //         Title = Path.GetFileName(path),
        //         Width = 800,
        //         Height = 600,
        //         Content = new TextBox
        //         {
        //             Text = text,
        //             IsReadOnly = true,
        //             AcceptsReturn = true
        //         }
        //     };
        //     viewer.Show(this);
        //     viewXML.Show(this);
        // }
        // catch (Exception ex)
        // {
        //     Window viewer = new Window
        //     {
        //         Title = Path.GetFileName(path),
        //         Width = 800,
        //         Height = 600,
        //         Content = new TextBox
        //         {
        //             Text = ex.Message,
        //             IsReadOnly = true,
        //             AcceptsReturn = true
        //         }
        //     };
        //     viewer.Show(this);
        // }
#endif
    }
    async Task<string> LZMARead(string path) 
    {
        using (FileStream input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
        using (MemoryStream output = new MemoryStream())
        {
            byte[] properties = new byte[5];
            byte[] sizeBytes = new byte[8];
            if (await input.ReadAsync(properties, 0, 5) != 5
                || await input.ReadAsync(sizeBytes, 0, 8) != 8)
                throw new InvalidDataException(path);
            long uncompressedSize = BitConverter.ToInt64(sizeBytes, 0);
            long compressedSize = input.Length - input.Position;
            SharpCompress.Compressors.LZMA.Decoder decoder = new SharpCompress.Compressors.LZMA.Decoder();
            decoder.SetDecoderProperties(properties);
            decoder.Code(input, output, compressedSize, uncompressedSize, null);
            return Encoding.UTF8.GetString(output.ToArray());
        }
    }

    async Task<string> XMLRead(string path) 
    {
        using (FileStream input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
        using (MemoryStream output = new MemoryStream())
        {
            input.CopyTo(output);
            return Encoding.UTF8.GetString(output.ToArray());
        }
    }
}
