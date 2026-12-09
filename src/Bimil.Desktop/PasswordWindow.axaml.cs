namespace Bimil;

using System;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

internal partial class PasswordWindow : Window {
    private enum PasswordWindowType { New, Enter, Change, ChangeInFile }

    public static PasswordWindow GetNewPasswordWindow(string title) {
        return new PasswordWindow(title, PasswordWindowType.New);
    }

    public static PasswordWindow GetEnterPasswordWindow(string title) {
        return new PasswordWindow(title, PasswordWindowType.Enter);
    }

    public static PasswordWindow GetChangePasswordWindow(string title, bool hasFile) {
        return new PasswordWindow(title, hasFile ? PasswordWindowType.ChangeInFile : PasswordWindowType.Change);
    }

    private PasswordWindow(string title, PasswordWindowType type) {
        InitializeComponent();
        AvaloniaHelpers.SetupDialog(this);
        AutoCloseHelper.RegisterWindow(this, okButton: null, btnCancel_Click );

        Title = title;
        btnCancel.Click += btnCancel_Click;

        switch (type) {
            case PasswordWindowType.New:
                lblPasswordNew.IsVisible = true;
                txtPasswordNew.IsVisible = true;
                lblPasswordCompare.IsVisible = true;
                txtPasswordCompare.IsVisible = true;
                txtPasswordNew.TextChanged += (sender, e) => { CheckPasswordsAreSame(btnOK, txtPasswordNew, txtPasswordCompare, lblPasswordMismatch); };
                txtPasswordCompare.TextChanged += (sender, e) => { CheckPasswordsAreSame(btnOK, txtPasswordNew, txtPasswordCompare, lblPasswordMismatch); };
                btnOK.Click += (sender, e) => {
                    NewPassword = txtPasswordNew.Text ?? "";  // Text is null if not changed
                    Close();
                };
                AvaloniaHelpers.FocusControl(txtPasswordNew);  // FocusFirstControl(this);
                break;

            case PasswordWindowType.Enter:
                lblPasswordExisting.IsVisible = true;
                txtPasswordExisting.IsVisible = true;
                txtPasswordExisting.TextChanged += (sender, e) => { CheckPasswordIsEntered(btnOK, txtPasswordExisting); };
                btnOK.Click += (sender, e) => {
                    ExistingPassword = txtPasswordExisting.Text ?? "";  // Text is null if not changed
                    Close();
                };
                AvaloniaHelpers.FocusControl(txtPasswordExisting);  // FocusFirstControl(this);
                break;

            case PasswordWindowType.Change:
                lblPasswordNew.IsVisible = true;
                txtPasswordNew.IsVisible = true;
                lblPasswordCompare.IsVisible = true;
                txtPasswordCompare.IsVisible = true;
                txtPasswordNew.TextChanged += (sender, e) => { CheckPasswordsAreSame(btnOK, txtPasswordNew, txtPasswordCompare, lblPasswordMismatch); };
                txtPasswordCompare.TextChanged += (sender, e) => { CheckPasswordsAreSame(btnOK, txtPasswordNew, txtPasswordCompare, lblPasswordMismatch); };
                btnOK.Click += (sender, e) => {
                    NewPassword = txtPasswordNew.Text ?? "";  // Text is null if not changed
                    Close();
                };
                AvaloniaHelpers.FocusControl(txtPasswordNew);  // FocusFirstControl(this);
                break;

            case PasswordWindowType.ChangeInFile:
                lblPasswordExisting.IsVisible = true;
                txtPasswordExisting.IsVisible = true;
                lblPasswordNew.IsVisible = true;
                txtPasswordNew.IsVisible = true;
                lblPasswordCompare.IsVisible = true;
                txtPasswordCompare.IsVisible = true;
                txtPasswordNew.TextChanged += (sender, e) => { CheckPasswordsAreSame(btnOK, txtPasswordNew, txtPasswordCompare, lblPasswordMismatch); };
                txtPasswordCompare.TextChanged += (sender, e) => { CheckPasswordsAreSame(btnOK, txtPasswordNew, txtPasswordCompare, lblPasswordMismatch); };
                btnOK.Click += (sender, e) => {
                    ExistingPassword = txtPasswordExisting.Text ?? "";  // Text is null if not changed
                    NewPassword = txtPasswordNew.Text ?? "";  // Text is null if not changed
                    Close();
                };
                AvaloniaHelpers.FocusControl(txtPasswordExisting);  // FocusFirstControl(this);
                break;
        }
    }


    private static void CheckPasswordsAreSame(Button okButton, TextBox textBox1, TextBox textBox2, Label mismatchLabel) {
        var pass1 = textBox1.Text ?? "";
        var pass2 =  textBox2.Text ?? "";
        var areSame = string.Equals(pass1, pass2, StringComparison.Ordinal);
        okButton.IsEnabled = areSame && (pass1.Length > 0);
        mismatchLabel.IsVisible = !areSame;
    }

    private static void CheckPasswordIsEntered(Button okButton, TextBox textBox) {
        var pass = textBox.Text ?? "";
        okButton.IsEnabled = (pass.Length > 0);
    }


    public string? ExistingPassword { get; private set; }
    public string? NewPassword { get; private set; }


    public void txtPassword_KeyDown(object sender, KeyEventArgs e) {
        if (e.Key == Key.Enter) {
            if (btnOK.IsEnabled) {
                btnOK.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            }
        }
    }

    public void chbShowPassword_IsCheckedChanged(object? sender, RoutedEventArgs e) {
        txtPasswordExisting.RevealPassword = !txtPasswordExisting.RevealPassword;
        txtPasswordCompare.RevealPassword = !txtPasswordCompare.RevealPassword;
    }

    public void btnCancel_Click(object? sender, RoutedEventArgs e) {
        Close();
    }

}
