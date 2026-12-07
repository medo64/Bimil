namespace Bimil;

using System;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Styling;

internal class ThemeImageResources {

    public static ThemeImageResources? Enabled { get; private set; }
    public static ThemeImageResources? Disabled { get; private set; }
    public static event EventHandler<EventArgs>? Updated;

    internal static void Setup(MainWindow mainWindow, bool attachToScaleChangedEvent = true) {
        var topWindow = TopLevel.GetTopLevel(mainWindow);
        var currentScreen = mainWindow?.Screens?.ScreenFromWindow(mainWindow);
        var scale = topWindow?.RenderScaling ?? currentScreen?.Scaling ?? 1;

        AssetSize = (scale * 16) switch {
            >= 56.0 => 64,
            >= 40.0 => 48,
            >= 28.0 => 32,
            >= 20.0 => 24,
            _ => 16
        };
        Debug.WriteLine($"Assets are {AssetSize}x{AssetSize} pixels ({scale})");

        if (mainWindow != null) {
            mainWindow.MinWidth = 480 * scale;
            mainWindow.MinHeight = 320 * scale;
        }

        IsDarkThemeVariant = !((AppAvalonia.Current?.ActualThemeVariant ?? ThemeVariant.Light) == ThemeVariant.Light);
        Updated?.Invoke(null, EventArgs.Empty);

        var app = AppAvalonia.Current;
        if (app != null) {
            app.ActualThemeVariantChanged += (sender, e) => {
                var isDarkThemeVariant = !((AppAvalonia.Current?.ActualThemeVariant ?? ThemeVariant.Light) == ThemeVariant.Light);
                Updated?.Invoke(null, EventArgs.Empty);
            };
        }

        if ((mainWindow != null) && attachToScaleChangedEvent) {
            TopLevel.GetTopLevel(mainWindow)!.ScalingChanged += (sender, e) => {
                Setup(mainWindow, attachToScaleChangedEvent: false);
            };
        }
    }

    public static void SetImage(Button button, string bitmapName, bool doubleScale = false) {
        Image? image = null;
        if (button.Content is Image childT) {
            image = childT;
        } else if (button.Content is Panel panel) {
            foreach (var childControl in panel.Children) {
                if (childControl is Image childControlT) {
                    image = childControlT;
                }
            }
        }
        if (image != null) {
            var bitmapColor = GetAssetBitmap(bitmapName, IsDarkThemeVariant, grayscale: false, doubleScale);
            var bitmapGray = GetAssetBitmap(bitmapName, IsDarkThemeVariant, grayscale: true, doubleScale);
            image.Source = button.IsEnabled ? bitmapColor : bitmapGray;
            var scaledSize = AssetSize * (doubleScale ? 2 : 1);
            image.Height = scaledSize;
            image.Width = scaledSize;
            button.Height = double.NaN;
            button.PropertyChanged += (sender, e) => {
                if (e.Property == Button.IsEnabledProperty) {
                    image.Source = button.IsEnabled ? bitmapColor : bitmapGray;
                }
            };
        }
    }

    public static void SetImage(CommandBarButton button, string bitmapName, bool doubleScale = false) {
        var bitmapColor = GetAssetBitmap(bitmapName, IsDarkThemeVariant, grayscale: false, doubleScale);
        var bitmapGray = GetAssetBitmap(bitmapName, IsDarkThemeVariant, grayscale: true, doubleScale);

        button.Icon ??= new Image();
        if (button.Icon is Image image) {
            image.Source = button.IsEnabled ? bitmapColor : bitmapGray;
            var scaledSize = AssetSize * (doubleScale ? 2 : 1);
            image.Height = scaledSize;
            image.Width = scaledSize;
            button.Height = double.NaN;
            button.PropertyChanged += (sender, e) => {
                if (e.Property == Button.IsEnabledProperty) {
                    image.Source = button.IsEnabled ? bitmapColor : bitmapGray;
                }
            };
        }
    }

    public static void SetImage(Image image, string bitmapName, bool doubleScale = false) {
        var bitmap = GetAssetBitmap(bitmapName, IsDarkThemeVariant, doubleScale: doubleScale);
        image.Source = bitmap;
        var scaledSize = AssetSize * (doubleScale ? 2 : 1);
        image.Height = scaledSize;
        image.Width = scaledSize;
    }

    public static Bitmap GetBitmap(string bitmapName, Control control, out double scale) {
        var topWindow = TopLevel.GetTopLevel(control);
        scale = topWindow?.RenderScaling ?? 1;
        var maxSize = (int)(Math.Min(control.Bounds.Width, control.Bounds.Height) * scale);
        var bitmap = new Bitmap(AssetLoader.Open(GetAssetUri(bitmapName, IsDarkThemeVariant, maxSize)));
        Debug.WriteLine($"Loaded bitmap '{bitmapName}' with size {bitmap.PixelSize.Width}x{bitmap.PixelSize.Height} pixels.");
        return bitmap;
    }


    public static void Update() {
        Updated?.Invoke(null, EventArgs.Empty);
    }


    private static bool IsDarkThemeVariant = false;
    private static int AssetSize = 24;


    private static Bitmap GetAssetBitmap(string baseName, bool isDarkThemeVariant, bool grayscale = false, bool doubleScale = false) {
        var bitmap = new Bitmap(AssetLoader.Open(GetAssetUri(baseName, isDarkThemeVariant, Math.Min(AssetSize * (doubleScale ? 2 : 1), 64))));

        if (grayscale) {
            var width = bitmap.PixelSize.Width;
            var height = bitmap.PixelSize.Height;

            var buffer = new byte[width * height * 4];
            var bufferPtr = GCHandle.Alloc(buffer, GCHandleType.Pinned);
            try {
                var stride = 4 * width;
                bitmap.CopyPixels(default, bufferPtr.AddrOfPinnedObject(), buffer.Length, stride);

                for (var i = 0; i < buffer.Length; i += 4) {
                    var b = buffer[i + 0];
                    var g = buffer[i + 1];
                    var r = buffer[i + 2];

                    var offset = isDarkThemeVariant ? -64 : +64;
                    var grey = byte.CreateSaturating(0.299 * r + 0.587 * g + 0.114 * b + offset);

                    buffer[i + 0] = grey;
                    buffer[i + 1] = grey;
                    buffer[i + 2] = grey;
                }

                var writableBitmap = new WriteableBitmap(new PixelSize(width, height), new Vector(96, 96), Avalonia.Platform.PixelFormat.Bgra8888);
                using (var stream = writableBitmap.Lock()) {
                    Marshal.Copy(buffer, 0, stream.Address, buffer.Length);
                }

                bitmap = writableBitmap;
            } finally {
                bufferPtr.Free();
            }
        }

        return bitmap;
    }

    private static Uri GetAssetUri(string baseName, bool isDarkThemeVariant, int size) {
        size = size switch {
            >= 64 => 64,
            >= 48 => 48,
            >= 32 => 32,
            >= 24 => 24,
            _ => 16
        };
        var suffix = isDarkThemeVariant ? "D" : "L";
        return new Uri("avares://Bimil/Assets/Images/" + baseName + "_" + size.ToString(CultureInfo.InvariantCulture) + suffix + ".png");
    }


    public Bitmap FileNew => GetAssetBitmap("FileNew", IsDarkThemeVariant);
    public Bitmap FileOpen => GetAssetBitmap("FileOpen", IsDarkThemeVariant);
    public Bitmap FileSave => GetAssetBitmap("FileSave", IsDarkThemeVariant);
    public Bitmap FileEdit => GetAssetBitmap("FileEdit", IsDarkThemeVariant);
    public Bitmap ItemAdd => GetAssetBitmap("ItemAdd", IsDarkThemeVariant);
    public Bitmap ItemView => GetAssetBitmap("ItemView", IsDarkThemeVariant);
    public Bitmap ItemEdit => GetAssetBitmap("ItemEdit", IsDarkThemeVariant);
    public Bitmap ItemRemove => GetAssetBitmap("ItemRemove", IsDarkThemeVariant);
    public Bitmap Find => GetAssetBitmap("Find", IsDarkThemeVariant);
    public Bitmap PasswordGenerate => GetAssetBitmap("PasswordGenerate", IsDarkThemeVariant);
    public Bitmap App => GetAssetBitmap("App", IsDarkThemeVariant);

}
