namespace Bimil;

using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

internal partial class OptionsGridWindow : Window {
    public OptionsGridWindow() {
        InitializeComponent();
        AvaloniaHelpers.SetupDialog(this);
        AutoCloseHelper.RegisterWindow(this, okButton: null, cancelButton: btnClose_Click);

        btnClose.Click += btnClose_Click;

        AvaloniaHelpers.FocusControl(btnClose);
        prgSettings.DataContext = Settings.Current;
    }


    public void btnClose_Click(object? sender, RoutedEventArgs e) {
        Close();
    }

}
