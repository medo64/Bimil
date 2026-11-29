namespace Bimil;

using System;
using System.Diagnostics;
using System.Threading;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Medo;

internal static class ClipboardHelper {

    public static async void SetSensitiveText(string? text, IClipboard? avaloniaClipboard) {
        SetTextInternal(text, isSensitive: true, avaloniaClipboard);
    }

    public static async void SetText(string? text, IClipboard? avaloniaClipboard) {
        SetTextInternal(text, isSensitive: false, avaloniaClipboard);
    }

    private static async void SetTextInternal(string? text, bool isSensitive, IClipboard? avaloniaClipboard) {
        text ??= "";

        if (PTClipboard.Main.IsAvailable) {
            if (Settings.Current.SyncPrimaryClipboard) {  // set both primary and clipboard
                PTClipboard.SetText(text);
                Debug.WriteLine("Clipboard set");
            } else {
                PTClipboard.Main.SetText(text);
                Debug.WriteLine("Clipboard set (main only)");
            }
        } else if (avaloniaClipboard != null) {  // Avalonia fallback
            Debug.WriteLine("Clipboard fallback");
            var data = new DataTransfer();
            data.Add(DataTransferItem.CreateText(text));
            await avaloniaClipboard.SetDataAsync(data);
        } else {
            Debug.WriteLine("Clipboard not available");
        }

        lock (SyncTimer) {
            var clearNormal = !isSensitive && Settings.Current.ClipboardAutoClear;
            var clearSensitive = isSensitive && (Settings.Current.ClipboardAutoClear || Settings.Current.ClipboardAutoClearOnlySensitive);
            if (clearNormal || clearSensitive) {
                Timer?.Dispose();
                Timer = new Timer((_) => {
                    lock (SyncTimer) {
                        if (Settings.Current.SyncPrimaryClipboard) {
                            PTClipboard.SetText("");
                            PTClipboard.Clear();
                            Debug.WriteLine("Clipboard cleared");
                        } else {
                            PTClipboard.Main.SetText("");
                            PTClipboard.Main.Clear();
                            Debug.WriteLine("Clipboard cleared (main only)");
                        }
                    }
                }, state: null, TimeSpan.FromSeconds(Settings.Current.ClipboardAutoClearTimeout), TimeSpan.Zero);
                Debug.WriteLine($"Clipboard clear scheduled in {Settings.Current.ClipboardAutoClearTimeout} seconds");
            }
        }
    }

    private static readonly Lock SyncTimer = new();
    private static Timer? Timer;

}
