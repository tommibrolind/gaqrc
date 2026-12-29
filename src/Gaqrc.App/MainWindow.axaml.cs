using System.Runtime.InteropServices;
using System.Text;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using QRCoder.Exceptions;

namespace Gaqrc.App;

public sealed partial class MainWindow : Window
{
    private const int SsidLimit = 32;
    private static readonly FilePickerFileType PngFileType = new("PNG-bild")
    {
        Patterns = ["*.png"],
        MimeTypes = ["image/png"],
    };

    private bool _ready;
    private bool _saving;
    private byte[]? _png;
    private Bitmap? _preview;

    public MainWindow()
    {
        InitializeComponent();
        AddHandler(KeyDownEvent, HandleShortcut, RoutingStrategies.Tunnel);
        _ready = true;
        RefreshPreview();
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        RemoveNativeFrameHighlight();
        SsidInput.Focus();
    }

    protected override void OnClosed(EventArgs e)
    {
        SetPreview(null, null);
        base.OnClosed(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (!_ready || change.Property != WindowStateProperty)
            return;

        RemoveNativeFrameHighlight();
        var maximized = WindowState == WindowState.Maximized;
        var label = maximized ? "Återställ fönsterstorlek" : "Maximera";
        ToolTip.SetTip(MaximizeButton, label);
        AutomationProperties.SetName(MaximizeButton, label);
        MaximizeIcon.Data = Geometry.Parse(maximized
            ? "M 3,0 H 11 V 8 H 9 V 7 H 10 V 1 H 4 V 2 H 3 Z M 0,3 H 8 V 10 H 0 Z M 1,4 V 9 H 7 V 4 Z"
            : "M 0,0 H 11 V 10 H 0 Z M 1,2 V 9 H 10 V 2 Z");
    }

    private void NetworkChanged(object? sender, RoutedEventArgs e)
    {
        if (_ready)
            RefreshPreview();
    }

    private void RefreshPreview()
    {
        var ssid = SsidInput.Text ?? "";
        var password = PasswordInput.Text ?? "";
        var isOpen = SecurityInput.SelectedIndex == 1;
        var byteCount = Encoding.UTF8.GetByteCount(ssid);
        var invalidName = byteCount > SsidLimit;

        SsidCount.Text = $"{byteCount} / {SsidLimit}";
        SsidError.IsVisible = invalidName;
        PasswordField.IsVisible = !isOpen;
        PrivacyText.IsVisible = !isOpen;

        if (invalidName)
        {
            ShowPlaceholder("Nätverksnamnet är för långt", "Förkorta det till högst 32 byte.", "Kontrollera nätverksnamnet");
            return;
        }

        if (ssid.Length == 0 || (!isOpen && password.Length == 0))
        {
            ShowPlaceholder("Ingen QR-kod ännu", isOpen ? "Ange nätverksnamnet." : "Ange nätverksnamn och lösenord.",
                "Väntar på nätverksuppgifter");
            return;
        }

        try
        {
            var png = WifiQrCode.CreatePng(ssid, password, isOpen, HiddenInput.IsChecked == true);
            using var stream = new MemoryStream(png, writable: false);
            SetPreview(png, new Bitmap(stream));
            StatusText.Text = "QR-koden är klar att skanna";
        }
        catch (DataTooLongException)
        {
            ShowPlaceholder("QR-koden kunde inte skapas", "Nätverksuppgifterna får inte plats i QR-koden.",
                "Kunde inte skapa QR-koden");
        }
    }

    private void ShowPlaceholder(string message, string detail, string status)
    {
        SetPreview(null, null);
        PreviewMessage.Text = message;
        PreviewDetail.Text = detail;
        StatusText.Text = status;
    }

    private void SetPreview(byte[]? png, Bitmap? image)
    {
        var oldPreview = _preview;
        _png = png;
        _preview = image;
        QrImage.Source = image;
        QrImage.IsVisible = image is not null;
        Placeholder.IsVisible = image is null;
        PreviewArea.Classes.Set("has-code", image is not null);
        oldPreview?.Dispose();
        UpdateSaveButton();
    }

    private void UpdateSaveButton() => SaveButton.IsEnabled = _png is not null && !_saving;

    private void HandleShortcut(object? sender, KeyEventArgs e)
    {
        if (e.KeyModifiers != KeyModifiers.Control)
            return;

        switch (e.Key)
        {
            case Key.O:
            case Key.S:
                e.Handled = true;
                SavePng(sender, e);
                break;
            case Key.X:
                e.Handled = true;
                CloseWindow(sender, e);
                break;
            case Key.G:
                e.Handled = true;
                ShowHelp(sender, e);
                break;
            case Key.K when SsidInput.IsKeyboardFocusWithin || PasswordInput.IsKeyboardFocusWithin:
                e.Handled = true;
                var input = SsidInput.IsKeyboardFocusWithin ? SsidInput : PasswordInput;
                input.SelectAll();
                input.SelectedText = string.Empty;
                break;
        }
    }

    private void TogglePassword(object? sender, RoutedEventArgs e) => ShowPassword(!PasswordInput.RevealPassword);

    private void ShowPassword(bool visible)
    {
        PasswordInput.RevealPassword = visible;
        RevealButton.Content = visible ? "Dölj" : "Visa";
        AutomationProperties.SetName(RevealButton, visible ? "Dölj lösenordet" : "Visa lösenordet");
    }

    private void ClearFields(object? sender, RoutedEventArgs e)
    {
        _ready = false;
        SsidInput.Clear();
        PasswordInput.Clear();
        SecurityInput.SelectedIndex = 0;
        HiddenInput.IsChecked = false;
        ShowPassword(false);
        _ready = true;
        RefreshPreview();
        SsidInput.Focus();
    }

    private async void SavePng(object? sender, RoutedEventArgs e)
    {
        if (_saving || _png is not { } png)
            return;

        if (!StorageProvider.CanSave)
        {
            StatusText.Text = "Fildialogen är inte tillgänglig";
            return;
        }

        var invalidCharacters = Path.GetInvalidFileNameChars();
        var ssid = SsidInput.Text ?? "";
        var name = new string(ssid.Select(character => invalidCharacters.Contains(character) ? '_' : character).ToArray()).Trim();
        _saving = true;
        UpdateSaveButton();

        try
        {
            using var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Spara Wi-Fi-QR-koden",
                SuggestedFileName = $"gaqrc-{(name.Length == 0 ? "wifi" : name)}.png",
                FileTypeChoices = [PngFileType],
                DefaultExtension = "png",
                ShowOverwritePrompt = true,
            });
            if (file is null)
                return;

            await using (var stream = await file.OpenWriteAsync())
            {
                await stream.WriteAsync(png);
                if (stream.CanSeek)
                    stream.SetLength(stream.Position);
            }
            StatusText.Text = "PNG-bilden sparades";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            StatusText.Text = "PNG-bilden kunde inte sparas";
        }
        finally
        {
            _saving = false;
            UpdateSaveButton();
        }
    }

    private void DragTitleBar(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;

        if (e.ClickCount == 2)
            ToggleMaximized(sender, e);
        else
            BeginMoveDrag(e);
    }

    private void RemoveNativeFrameHighlight()
    {
        if (!OperatingSystem.IsWindows() || TryGetPlatformHandle() is not { HandleDescriptor: "HWND" } window)
            return;

        // Avalonia's BorderOnly mode extends the Windows frame one pixel into the client area.
        var margins = new FrameMargins();
        DwmExtendFrameIntoClientArea(window.Handle, in margins);

        if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000))
        {
            const int borderColorAttribute = 34;
            var noBorderColor = 0xFFFFFFFEu;
            DwmSetWindowAttribute(window.Handle, borderColorAttribute, in noBorderColor, sizeof(uint));
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct FrameMargins
    {
        public int Left;
        public int Right;
        public int Top;
        public int Bottom;
    }

    [DllImport("dwmapi.dll", ExactSpelling = true)]
    private static extern int DwmExtendFrameIntoClientArea(IntPtr window, in FrameMargins margins);

    [DllImport("dwmapi.dll", ExactSpelling = true)]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, in uint value, int size);

    private void ToggleMaximized(object? sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void MinimizeWindow(object? sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void CloseWindow(object? sender, RoutedEventArgs e) => Close();

    private async void ShowHelp(object? sender, RoutedEventArgs e)
    {
        var ok = new Button { Content = "OK", IsDefault = true, IsCancel = true, MinWidth = 96 };
        ok.Classes.Add("retro");
        var dialog = new Window
        {
            Title = "Om gaqrc",
            Width = 410,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ShowInTaskbar = false,
            CanResize = false,
            Content = new StackPanel
            {
                Margin = new Thickness(18),
                Spacing = 12,
                Children =
                {
                    new TextBlock { Text = "gaqrc – Generate A QR-Code", FontWeight = FontWeight.Bold },
                    new TextBlock
                    {
                        Text = "Rikta mobilens kamera mot QR-koden och tryck på förslaget att ansluta. På vissa Android-mobiler finns en QR-läsare i Wi-Fi-inställningarna.",
                        TextWrapping = TextWrapping.Wrap,
                    },
                    new TextBlock
                    {
                        Text = "Ctrl+O / Ctrl+S   Spara som PNG\nCtrl+X   Stäng gaqrc\nCtrl+G   Visa hjälp\nCtrl+K   Rensa det aktiva inmatningsfältet",
                        TextWrapping = TextWrapping.Wrap,
                    },
                    ok,
                },
            },
        };
        ok.Click += (_, _) => dialog.Close();
        dialog.Opened += (_, _) => ok.Focus();
        await dialog.ShowDialog(this);
    }
}
