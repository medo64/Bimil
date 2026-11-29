namespace Bimil;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;

internal static class AutoCloseHelper {

    public static void RegisterApplication(MainWindow window, Action<object?, RoutedEventArgs>? saveButton) {
        RegisteredApplication = (window, saveButton);
        if (Settings.Current.AutoClose) {
            lock (SyncTimer) {
                ApplicationTimer?.Dispose();
                ApplicationTimer = new Timer(ApplicationTimer_Callback, state: null, TimeSpan.FromSeconds(Settings.Current.AutoCloseApplicationTimeout), TimeSpan.Zero);
                Debug.WriteLine($"Auto-close {window.GetType().Name} in {Settings.Current.AutoCloseApplicationTimeout} seconds");
            }

            window.PointerMoved += (_, _) => {
                lock (SyncTimer) {
                    ApplicationTimer?.Change(TimeSpan.FromSeconds(Settings.Current.AutoCloseApplicationTimeout), TimeSpan.Zero);
                }
            };
            window.KeyDown += (_, _) => {
                lock (SyncTimer) {
                    ApplicationTimer?.Change(TimeSpan.FromSeconds(Settings.Current.AutoCloseApplicationTimeout), TimeSpan.Zero);
                }
            };
        }
    }

    public static void RegisterWindow(Window window, Action<object?, RoutedEventArgs>? okButton, Action<object?, RoutedEventArgs>? cancelButton) {
        lock (SyncTimer) {
            if (Settings.Current.AutoClose) {
                WindowTimer?.Dispose();
                WindowTimer = new Timer(WindowTimer_Callback, state: null, TimeSpan.FromSeconds(Settings.Current.AutoCloseWindowTimeout), TimeSpan.Zero);
                Debug.WriteLine($"Auto-close {window.GetType().Name} in {Settings.Current.AutoCloseWindowTimeout} seconds");

                if ((RegisteredApplication != null) && (ApplicationTimer != null)) {
                    ApplicationTimer?.Dispose();
                    ApplicationTimer = null;
                    Debug.WriteLine($"Auto-close {RegisteredApplication.Value.Item1.GetType().Name} cancelled");
                }
            }
        }

        window.PointerMoved += (_, _) => {
            lock (SyncTimer) {
                WindowTimer?.Change(TimeSpan.FromSeconds(Settings.Current.AutoCloseWindowTimeout), TimeSpan.Zero);
            }
        };
        window.KeyDown += (_, _) => {
            lock (SyncTimer) {
                WindowTimer?.Change(TimeSpan.FromSeconds(Settings.Current.AutoCloseWindowTimeout), TimeSpan.Zero);
            }
        };

        var newIndex = RegisteredWindows.Count;
        RegisteredWindows.Add((window, okButton, cancelButton));
        window.Closed += (_, _) => {
            RegisteredWindows.RemoveAt(newIndex);
        };
    }


    private static (Window, Action<object?, RoutedEventArgs>?)? RegisteredApplication;
    private static readonly List<(Window, Action<object?, RoutedEventArgs>?, Action<object?, RoutedEventArgs>?)> RegisteredWindows = [];

    private static readonly Lock SyncTimer = new();
    private static Timer? ApplicationTimer;
    private static Timer? WindowTimer;

    private static void ApplicationTimer_Callback(object? state) {
        if (RegisteredApplication == null) { return; }

        var item = RegisteredApplication.Value;
        var window = item.Item1;
        var saveButton = item.Item2;
        Debug.WriteLine($"Auto-close {window.GetType().Name} activated");

        if (Settings.Current.AutoCloseSave) {
            Dispatcher.UIThread.Invoke(() => { saveButton?.Invoke(null, new RoutedEventArgs()); }, DispatcherPriority.Background);
        }
        Dispatcher.UIThread.Invoke(() => { window.Close(); }, DispatcherPriority.Background);
    }

    private static void WindowTimer_Callback(object? state) {
        for (var i = RegisteredWindows.Count - 1; i >= 0; i--) {
            var item = RegisteredWindows[i];
            var window = item.Item1;
            var okButton = item.Item2;
            var cancelButton = item.Item3;
            Debug.WriteLine($"Auto-close {window.GetType().Name} activated");

            if (Settings.Current.AutoCloseSave) {
                Dispatcher.UIThread.Invoke(() => { okButton?.Invoke(null, new RoutedEventArgs()); }, DispatcherPriority.Background);
            } else {
                Dispatcher.UIThread.Invoke(() => { cancelButton?.Invoke(null, new RoutedEventArgs()); }, DispatcherPriority.Background);
            }
            Dispatcher.UIThread.Invoke(() => { window.Close(); }, DispatcherPriority.Background);
        }

        lock (SyncTimer) {
            if (Settings.Current.AutoClose && (RegisteredApplication != null)) {
                var window = RegisteredApplication.Value.Item1;
                ApplicationTimer?.Dispose();
                ApplicationTimer = new Timer(ApplicationTimer_Callback, state: null, TimeSpan.FromSeconds(Settings.Current.AutoCloseApplicationTimeout), TimeSpan.Zero);
                Debug.WriteLine($"Auto-close {window.GetType().Name} restarted in {Settings.Current.AutoCloseApplicationTimeout} seconds");
            }
        }

    }

}