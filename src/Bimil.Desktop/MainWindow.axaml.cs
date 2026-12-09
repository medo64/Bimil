namespace Bimil;

using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using Avalonia.Threading;
using Medo;
using Medo.Avalonia;
using Medo.Diagnostics;

internal partial class MainWindow : Window {

    public MainWindow() {
        InitializeComponent();
        AutoCloseHelper.RegisterApplication(this, mnuFileSave_Click);

        ThemeImageResources.Updated += (s, e) => {
            ThemeImageResources.SetImage(mnuFileNew, "FileNew");
            ThemeImageResources.SetImage(mnuFileOpenRoot, "FileOpen");
            ThemeImageResources.SetImage(mnuFileSaveRoot, "FileSave");
            ThemeImageResources.SetImage(mnuFilePropertiesRoot, "FileEdit");
            ThemeImageResources.SetImage(mnuItemAdd, "ItemAdd");
            ThemeImageResources.SetImage(mnuItemView, "ItemView");
            ThemeImageResources.SetImage(mnuItemEdit, "ItemEdit");
            ThemeImageResources.SetImage(mnuItemRemove, "ItemRemove");
            ThemeImageResources.SetImage(mnuFind, "Find");
            ThemeImageResources.SetImage(mnuPasswordGenerator, "PasswordGenerate");
            ThemeImageResources.SetImage(mnuAppRoot, "App");
        };
        ThemeImageResources.Setup(this);

        // ThemeVariant
        switch (Settings.Current.Theme) {
            case Settings.ThemeVariant.Light: AppAvalonia.Current!.RequestedThemeVariant = ThemeVariant.Light; break;
            case Settings.ThemeVariant.Dark: AppAvalonia.Current!.RequestedThemeVariant = ThemeVariant.Dark; break;
            default: break;
        }

        // Centralized log handler
        UnhandledCatch.Attach();
        UnhandledCatch.UnhandledException += (_, e) => {
            if (e.Exception != null) {
                Trace.WriteLine(e.Exception.Message);
                Trace.WriteLine(e.Exception.StackTrace);
                Dispatcher.UIThread.Invoke(delegate {
                    Medo.Avalonia.FeedbackBox.ShowDialog(this, new Uri("https://medo64.com/feedback/"), e.Exception);
                });
            }
        };

        // State update
        AvaloniaHelpers.DisableTab(mnu);
        AvaloniaHelpers.DisableTab(mnu2);
        ReplenishDocument();

        // attach events
        AddHandler(InputElement.KeyDownEvent, Window_KeyDown, RoutingStrategies.Tunnel);
        mnuFileNew.Click += mnuFileNew_Click;
        mnuFileOpen.Click += mnuFileOpen_Click;
        mnuFileOpenRoot.Flyout?.Opened += mnuFileOpen_FlyoutOpened;
        mnuFileSave.Click += mnuFileSave_Click;
        mnuFileSaveAs.Click += mnuFileSaveAs_Click;
        mnuFileExport.Click += mnuFileExport_Click;
        mnuFileProperties.Click += mnuFileProperties_Click;
        mnuFilePropertiesRoot.Flyout?.Opened += mnuFileProperties_FlyoutOpened;
        mnuFilePropertiesPassword.Click += mnuFilePropertiesPassword_Click;
        mnuFilePropertiesReadonly.Click += mnuFilePropertiesReadonly_Click;
        mnuItemAdd.Click += mnuItemAdd_Click;
        mnuItemView.Click += mnuItemView_Click;
        mnuItemEdit.Click += mnuItemEdit_Click;
        mnuItemRemove.Click += mnuItemRemove_Click;
        mnuFind.Click += mnuFind_Click;
        mnuPasswordGenerator.Click += mnuPasswordGenerator_Click;
        mnuAppOptions.Click += mnuAppOptions_Click;
        mnuAppRoot.Flyout?.Opened += mnuApp_FlyoutOpened;
        mnuAppDarkMode.Click += mnuAppDarkMode_Click;
        mnuAppLightMode.Click += mnuAppLightMode_Click;
        mnuAppOptions.Click += mnuAppOptions_Click;
        mnuAppFeedback.Click += mnuAppFeedback_Click;
        mnuAppUpgrade.Click += mnuAppUpgrade_Click;
        mnuAppAbout.Click += mnuAppAbout_Click;
        mnuEntryCut.Click += mnuEntryCut_Click;
        mnuEntryCopy.Click += mnuEntryCopy_Click;
        mnuEntryPaste.Click += mnuEntryPaste_Click;
        txtFilter.TextChanged += (_, _) => { ReplenishEntries(); };
        cmbGroups.SelectionChanged += (_, _) => { ReplenishEntries(); };
    }

    public Document Document = new();


    protected override async void OnClosing(WindowClosingEventArgs e) {
        if (Document.HasChanged) {
            switch (MessageBox.ShowQuestionDialog(this, "Save File", "File has been modified.\nDo you want to save the changes?", "Yes", "No", "Cancel")) {
                case 0: mnuFileSave_Click(this, new RoutedEventArgs()); break;
                case 1: return;
                default: break;
            }
        }
        if (Document.HasChanged) { e.Cancel = true; }
        base.OnClosing(e);
    }

    protected override async void OnOpened(EventArgs e) {
        base.OnOpened(e);

        while (!IsActive) { await Task.Delay(10); }  // wait for window to be fully initialized; otherwise it doesn't center right

        var files = Config.Recent.Files;
        if (Settings.Current.ShowStart) {
            var frm = new StartWindow();
            await frm.ShowDialog(this);
            if (frm.SelectedFile != null) {
                OpenFile(frm.SelectedFile, frm.SelectedReadonly);
            }
        } else if (Settings.Current.LoadLast) {
            OpenFile(files[0], @readonly: false);
        }
    }

    private void Window_KeyDown(object? sender, KeyEventArgs e) {
        Debug.WriteLine($"{GetType().Name}_KeyDown: {(e.KeyModifiers != KeyModifiers.None ? $"{e.KeyModifiers}+" : "")}{e.Key}");
        e.Handled = true;  // assume it is handled

        switch ((e.KeyModifiers, e.Key)) {
            case (KeyModifiers.None, Key.Escape):
                if (Settings.Current.CloseOnEscape) { Close(); }
                break;

            case (KeyModifiers.None, Key.Enter):
                lsbEntries_DoubleTapped(null!, null!);
                break;

            case (KeyModifiers.None, Key.Down):
                if (lsbEntries.SelectedIndex < lsbEntries.Items.Count - 1) {
                    lsbEntries.SelectedIndex += 1;
                }
                break;

            case (KeyModifiers.None, Key.Up):
                if (lsbEntries.SelectedIndex > 0) {
                    lsbEntries.SelectedIndex -= 1;
                }
                break;

            case (KeyModifiers.None, Key.PageDown):
                if (cmbGroups.SelectedIndex < cmbGroups.Items.Count - 1) {
                    cmbGroups.SelectedIndex += 1;
                }
                break;

            case (KeyModifiers.Control, Key.C):
            case (KeyModifiers.Control, Key.Insert):
                mnuEntryCopy_Click(null!, null!);
                break;

            case (KeyModifiers.Control, Key.N):
            case (KeyModifiers.Alt, Key.N):
                mnuFileNew_Click(null!, null!);
                break;

            case (KeyModifiers.Control, Key.O):
                mnuFileOpen_Click(null!, null!);
                break;

            case (KeyModifiers.Alt, Key.O):
                mnuFileOpenRoot.Flyout?.IsOpen = true;
                break;

            case (KeyModifiers.Control, Key.S):
                mnuFileSave_Click(null!, null!);
                break;

            case (KeyModifiers.Control | KeyModifiers.Shift, Key.S):
                mnuFileSaveAs_Click(null!, null!);
                break;

            case (KeyModifiers.Alt, Key.S):
                mnuFileSaveRoot.Flyout?.IsOpen = true;
                break;

            case (KeyModifiers.Control, Key.V):
            case (KeyModifiers.Shift, Key.Insert):
                mnuEntryPaste_Click(null!, null!);
                break;

            case (KeyModifiers.Control, Key.X):
            case (KeyModifiers.Shift, Key.Delete):
                mnuEntryCut_Click(null!, null!);
                break;


            case (KeyModifiers.Alt, Key.Enter):
                mnuFileProperties_Click(null!, null!);
                break;

            case (KeyModifiers.Alt, Key.A):
            case (KeyModifiers.None, Key.OemPlus):
            case (KeyModifiers.None, Key.Add):
            case (KeyModifiers.None, Key.Insert):
                mnuItemAdd_Click(null!, null!);
                break;

            case (KeyModifiers.None, Key.OemPipe):
            case (KeyModifiers.None, Key.Multiply):
            case (KeyModifiers.None, Key.F2):
                mnuItemEditOrView_Click(null, null!);
                break;

            case (KeyModifiers.Alt, Key.E):
                mnuItemEdit_Click(null, null!);
                break;

            case (KeyModifiers.Alt, Key.V):
                mnuItemView_Click(null, null!);
                break;

            case (KeyModifiers.Alt, Key.R):
            case (KeyModifiers.None, Key.OemMinus):
            case (KeyModifiers.None, Key.Subtract):
            case (KeyModifiers.None, Key.Delete):
                mnuItemRemove_Click(null!, null!);
                break;

            case (KeyModifiers.Control, Key.F):
                mnuFind_Click(null!, null!);
                break;

            case (KeyModifiers.Control, Key.OemComma):
                mnuAppOptions_Click(null!, null!);
                break;

            case (KeyModifiers.None, Key.F1):
                mnuAppRoot.Flyout?.IsOpen = true;
                break;

            case (KeyModifiers.None, Key.F5):
                ReplenishEntries();
                break;

            default: e.Handled = false; break;
        }
    }


    private async void OpenFile(FileInfo file, bool @readonly) {
        if (Settings.Current.TryCurrentPassword && Document.ActiveKeyBlock.HasPassphrase) {
            var passphraseBytes = Document.ActiveKeyBlock.Passphrase.GetBytes();
            try {
                var wasReadOnly = Document.IsReadOnly;
                Document = Document.Load(file, passphraseBytes);
                Document.IsReadOnly = wasReadOnly;
                ReplenishDocument();
                return;
            } catch (Exception) {
            } finally {
                CryptographicOperations.ZeroMemory(passphraseBytes);
            }
        }
        while (true) {  // repeat until successful or given up
            var frm = PasswordWindow.GetEnterPasswordWindow($"Enter password ({file.Name})");
            await frm.ShowDialog(this);
            try {
                if (frm.ExistingPassword != null) {
                    Document = Document.Load(file, frm.ExistingPassword);
                    Document.IsReadOnly = @readonly;
                }
                ReplenishDocument();
                break;
            } catch (Exception ex) {
                await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);  // allow UI to update
                MessageBox.ShowErrorDialog(this, "Error opening file", ex.Message);
            }
        }
        AvaloniaHelpers.FocusControl(txtFilter);
    }


    #region Menu

    public async void mnuFileNew_Click(object? sender, RoutedEventArgs e) {
        if (mnuFileNew.IsEnabled == false) { return; }

        var frm = PasswordWindow.GetNewPasswordWindow("Select password");
        await frm.ShowDialog(this);
        if (frm.NewPassword != null) {
            Document = new Document();
            Document.ChangePassphrase("", frm.NewPassword);
        }
    }

    public void mnuFileOpen_FlyoutOpened(object? sender, EventArgs e) {
        if (mnuFileOpenRoot.Flyout is not MenuFlyout menu) { return; }

        for (var i = menu.Items.Count - 1; i >= 1; i--) {
            menu.Items.RemoveAt(i);
        }

        var files = Config.Recent.Files;
        if (files.Count > 0) {
            menu.Items.Add(new MenuItem { Header = "-" });

            foreach (var file in files) {
                var menuItem = new MenuItem { Header = file.Name, Tag = file };
                menuItem.Click += (s, e) => {
                    OpenFile((FileInfo)((MenuItem)s!).Tag!, @readonly: false);
                };
                menu.Items.Add(menuItem);
            }

        }
    }

    public async void mnuFileOpen_Click(object? sender, RoutedEventArgs e) {
        if (mnuFileOpen.IsEnabled == false) { return; }

        var filePickerOptions = new FilePickerOpenOptions {
            Title = "Open File",
            FileTypeFilter = new FilePickerFileType[] {
                new("Bimil and PasswordSafe") { Patterns = [ "*.bimil", "*.passwordsafe" ], MimeTypes = [ "/*" ] },
                new("Bimil") { Patterns = [ "*.bimil" ], MimeTypes = [ "/*" ] },
                new("PasswordSafe") { Patterns = [ "*.passwordsafe" ], MimeTypes = [ "/*" ] },
                FilePickerFileTypes.All
            },
            AllowMultiple = false,
        };
        if (Config.Recent.Files.TryGet(0, out var recentFile) && (recentFile.DirectoryName != null)) {
            filePickerOptions.SuggestedStartLocation = await StorageProvider.TryGetFolderFromPathAsync(recentFile.DirectoryName);
        }

        var files = await StorageProvider.OpenFilePickerAsync(filePickerOptions);
        if (files.Count > 0) {
            var fileInfo = new FileInfo(Uri.UnescapeDataString(files[0].Path.AbsolutePath));
            OpenFile(fileInfo, @readonly: false);
        }
    }

    public void mnuFileSave_Click(object? sender, RoutedEventArgs e) {
        if (mnuFileSave.IsEnabled == false) { return; }

        if (Document.File != null) {
            try {
                Document.Save();
            } catch (Exception ex) {
                MessageBox.ShowErrorDialog(this, "Save file", ex.Message);
            }
        } else {
            mnuFileSaveAs_Click(sender, e);
        }
    }

    public async void mnuFileSaveAs_Click(object? sender, RoutedEventArgs e) {
        if (mnuFileSave.IsEnabled == false) { return; }

        var filePickerOptions = new FilePickerSaveOptions {
            Title = "Save File",
            FileTypeChoices = new FilePickerFileType[] {
                new("Bimil") { Patterns = [ "*.bimil" ], MimeTypes = [ "/*" ] },
                new("PasswordSafe") { Patterns = [ "*.passwordsafe" ], MimeTypes = [ "/*" ] },
            },
            DefaultExtension = ".bimil",
            ShowOverwritePrompt = false,
        };
        if (Document.File != null) {
            filePickerOptions.SuggestedStartLocation = await StorageProvider.TryGetFolderFromPathAsync(Document.File.DirectoryName!);
            filePickerOptions.SuggestedFileName = Document.File.Name;
        } else if (Config.Recent.Files.TryGet(0, out var recentFile) && (recentFile.DirectoryName != null)) {
            filePickerOptions.SuggestedStartLocation = await StorageProvider.TryGetFolderFromPathAsync(recentFile.DirectoryName);
        }

        var file = await StorageProvider.SaveFilePickerAsync(filePickerOptions);
        if (file != null) {
            var fileInfo = new FileInfo(Uri.UnescapeDataString(file.Path.AbsolutePath));
            try {
                Document.Save(fileInfo);
            } catch (Exception ex) {
                MessageBox.ShowErrorDialog(this, "Save file", ex.Message);
            }
        }
    }

    public async void mnuFileExport_Click(object? sender, RoutedEventArgs e) {
        if (mnuFileSave.IsEnabled == false) { return; }

        var filePickerOptions = new FilePickerSaveOptions {
            Title = "Export File",
            FileTypeChoices = new FilePickerFileType[] {
                new("JSON") { Patterns = [ "*.json" ], MimeTypes = [ "/*" ] }
            },
            DefaultExtension = ".json",
            ShowOverwritePrompt = false,
        };

        var file = await StorageProvider.SaveFilePickerAsync(filePickerOptions);
        if (file != null) {
            var fileInfo = new FileInfo(Uri.UnescapeDataString(file.Path.AbsolutePath));
            try {
                using var sw = fileInfo.CreateText();
                var txt = Document.ExportRecordsToJson(Document.Records, prettyPrint: true);
                sw.Write(txt);
                GC.Collect();  // just to remove stuff from memory, not really helping much with security
            } catch (Exception ex) {
                MessageBox.ShowErrorDialog(this, "Export file", ex.Message);
            }
        }
    }

    public void mnuFileProperties_FlyoutOpened(object? sender, EventArgs e) {
        mnuFilePropertiesReadonly.Header = (Document.IsReadOnly)
                                         ? "Make read/write"
                                         : "Make read-only";
    }

    public async void mnuFileProperties_Click(object? sender, RoutedEventArgs e) {
        if (mnuFileProperties.IsEnabled == false) { return; }

        var frm = new PropertiesWindow(Document);
        await frm.ShowDialog(this);
    }

    public async void mnuFilePropertiesPassword_Click(object? sender, RoutedEventArgs e) {
        var title = (Document.File != null) ? $"Change password ({Document.File.Name})" : $"Change password";
        while (true) {  // repeat until successful or given up
            var frm = PasswordWindow.GetChangePasswordWindow(title, hasFile: true);
            await frm.ShowDialog(this);
            if ((frm.ExistingPassword != null) && (frm.NewPassword != null)) {
                try {
                    Document.ChangePassphrase(frm.ExistingPassword, frm.NewPassword);
                    break;
                } catch (Exception ex) {
                    MessageBox.ShowErrorDialog(this, "Error changing password", ex.Message);
                }
            } else {
                break;
            }
        }
    }

    public void mnuFilePropertiesReadonly_Click(object? sender, RoutedEventArgs e) {
        Document.IsReadOnly = !Document.IsReadOnly;
    }


    public async void mnuItemAdd_Click(object? sender, RoutedEventArgs e) {
        if (mnuItemAdd.IsEnabled == false) { return; }

        var frmTemplate = new EntryTemplateWindow();
        if (await frmTemplate.ShowDialog<bool>(this)) {
            var newEntry = frmTemplate.Entry!;
            var frm = new EntryEditorWindow(newEntry, startReadonly: false, Document);
            if (await frm.ShowDialog<bool>(this)) {
                newEntry.Fields.Clear();
                newEntry.Fields.AddRange(frm.Entry.Fields);
                Document.Records.Add(newEntry);
                ReplenishEntries();
            }
        }
    }

    public async void mnuItemEditOrView_Click(object? sender, RoutedEventArgs e) {
        var isEditable = Settings.Current.EditableByDefault;
        if (!mnuItemEdit.IsEnabled || !mnuItemEdit.IsVisible) { isEditable = false; }
        if (isEditable) {
            mnuItemEdit_Click(sender, e);
        } else {
            mnuItemView_Click(sender, e);
        }
    }

    public async void mnuItemEdit_Click(object? sender, RoutedEventArgs e) {
        if (!mnuItemEdit.IsEnabled) { return; }

        if (lsbEntries.SelectedItem is ListBoxItem { Tag: EntryRecord selectedEntry }) {
            var frm = new EntryEditorWindow(selectedEntry, startReadonly: false, Document);
            if (await frm.ShowDialog<bool>(this)) {
                selectedEntry.Fields.Clear();
                selectedEntry.Fields.AddRange(frm.Entry.Fields);
                ReplenishEntries();
            }
        }
    }

    public async void mnuItemView_Click(object? sender, RoutedEventArgs e) {
        if (!mnuItemView.IsEnabled) { return; }

        if (lsbEntries.SelectedItem is ListBoxItem { Tag: EntryRecord selectedEntry }) {
            var frm = new EntryEditorWindow(selectedEntry, startReadonly: true, Document);
            if (await frm.ShowDialog<bool>(this)) {
                selectedEntry.Fields.Clear();
                selectedEntry.Fields.AddRange(frm.Entry.Fields);
                ReplenishEntries();
            }
        }
    }

    public void mnuItemRemove_Click(object? sender, RoutedEventArgs e) {
        if (mnuItemRemove.IsEnabled == false) { return; }

        if (lsbEntries.SelectedItem is ListBoxItem { Tag: EntryRecord selectedEntry }) {
            if (MessageBox.ShowQuestionDialog(this, "Remove entry", $"Do you really want to remove entry '{selectedEntry.Title}'?", "Yes", "No") == 0) {
                var index = lsbEntries.Items.IndexOf(lsbEntries.SelectedItem);
                if (index + 1 < lsbEntries.Items.Count) {
                    lsbEntries.SelectedItem = lsbEntries.Items[index + 1];
                } else if (index > 0) {
                    lsbEntries.SelectedItem = lsbEntries.Items[index - 1];
                }
                Document?.Records.Remove(selectedEntry);
                ReplenishEntries();
            }
        }
    }


    public async void mnuFind_Click(object? sender, RoutedEventArgs e) {
        var frm = new FindWindow(Document);
        await frm.ShowDialog(this);
    }

    public async void mnuPasswordGenerator_Click(object? sender, RoutedEventArgs e) {
        var frm = new PasswordGeneratorWindow();
        await frm.ShowDialog(this);
    }


    public async void mnuApp_FlyoutOpened(object? sender, EventArgs e) {
        var app = AppAvalonia.Current!;
        var menuItemDark = this.FindControl<MenuItem>("mnuAppDarkMode") ?? throw new InvalidOperationException("Cannot find menu item.");
        var menuItemLight = this.FindControl<MenuItem>("mnuAppLightMode") ?? throw new InvalidOperationException("Cannot find menu item.");

        if ((app.ActualThemeVariant ?? ThemeVariant.Light) == ThemeVariant.Light) {
            menuItemDark.IsVisible = true;
            menuItemLight.IsVisible = false;
        } else {
            menuItemDark.IsVisible = false;
            menuItemLight.IsVisible = true;
        }
    }

    public void mnuAppDarkMode_Click(object? sender, RoutedEventArgs e) {
        AppAvalonia.Current!.RequestedThemeVariant = ThemeVariant.Dark;
        Settings.Current.Theme = Settings.ThemeVariant.Dark;
    }

    public void mnuAppLightMode_Click(object? sender, RoutedEventArgs e) {
        AppAvalonia.Current!.RequestedThemeVariant = ThemeVariant.Light;
        Settings.Current.Theme = Settings.ThemeVariant.Light;
    }

    public async void mnuAppOptions_Click(object? sender, RoutedEventArgs e) {
        var frm = new OptionsWindow();
        if (await frm.ShowDialog<bool>(this)) {
            switch (Settings.Current.Theme) {
                case Settings.ThemeVariant.Dark:
                    AppAvalonia.Current!.RequestedThemeVariant = ThemeVariant.Dark;
                    break;
                case Settings.ThemeVariant.Light:
                    AppAvalonia.Current!.RequestedThemeVariant = ThemeVariant.Light;
                    break;
                default:
                    AppAvalonia.Current!.RequestedThemeVariant = ThemeVariant.Default;
                    break;
            }
        }
    }

    public void mnuAppFeedback_Click(object? sender, RoutedEventArgs e) {
        Medo.Avalonia.FeedbackBox.ShowDialog(this, new Uri("https://medo64.com/feedback/"));
    }

    public void mnuAppUpgrade_Click(object? sender, RoutedEventArgs e) {
        Medo.Avalonia.UpgradeBox.ShowDialog(this, new Uri("https://medo64.com/upgrade/"));
    }

    public void mnuAppAbout_Click(object? sender, RoutedEventArgs e) {
        Medo.Avalonia.AboutBox.ShowDialog(this, new Uri("https://medo64.com/bimil/"));
    }


    public void mnuEntry_Opening(object? sender, CancelEventArgs e) {
        var text = PTClipboard.GetText();
        var canPaste = Document.TryImportRecordsFromJson(text, out _);
        var canCopy = (lsbEntries.SelectedItem as ListBoxItem)?.Tag is EntryRecord;
        mnuEntryCut.IsEnabled = canCopy;
        mnuEntryCopy.IsEnabled = canCopy;
        mnuEntryPaste.IsEnabled = canPaste;
    }

    public void mnuEntryCut_Click(object? sender, RoutedEventArgs e) {
        if ((lsbEntries.SelectedItem as ListBoxItem)?.Tag is not EntryRecord entry) { return; }
        var json = Document.ExportRecordsToJson(entry);
        PTClipboard.SetText(json);
        lsbEntries.Items.Remove(lsbEntries.SelectedItem);
        Document?.Records.Remove(entry);
    }

    public void mnuEntryCopy_Click(object? sender, RoutedEventArgs e) {
        if ((lsbEntries.SelectedItem as ListBoxItem)?.Tag is not EntryRecord entry) { return; }
        var json = Document.ExportRecordsToJson(entry);
        PTClipboard.SetText(json);
    }

    public void mnuEntryPaste_Click(object? sender, RoutedEventArgs e) {
        var text = PTClipboard.GetText();
        EntryRecord? newSelection = null;
        if (Document.TryImportRecordsFromJson(text, out var pastedRecords)) {
            foreach (var pastedRecord in pastedRecords) {
                if (pastedRecord is EntryRecord pastedEntry) {
                    var foundUuid = false;
                    foreach (var currRecord in Document.Records) {
                        if (currRecord is EntryRecord currEntry) {
                            if (currEntry.Uuid == pastedEntry.Uuid) {
                                foundUuid = true;
                                break;
                            }
                        }
                    }
                    if (foundUuid) {
                        Trace.WriteLine("Updated pasted UUID");
                        pastedEntry.Uuid = Guid.NewGuid();
                        pastedEntry.Title += " - Copy";
                    }
                    Document.Records.Add(pastedEntry);
                    newSelection ??= pastedEntry;
                }
                ReplenishEntries(newSelection);
            }
        }
    }

    #endregion Menu

    #region Events

    public void lsbEntries_SelectionChanged(object? sender, SelectionChangedEventArgs e) {
        var selectedEntry = (lsbEntries.SelectedItem as ListBoxItem)?.Tag as EntryRecord;
        var isViewable = (selectedEntry != null);
        var isEditable = isViewable && Settings.Current.EditableByDefault && !Document.IsReadOnly;
        mnuItemView.IsEnabled = isViewable;
        mnuItemEdit.IsEnabled = isEditable;
        mnuItemRemove.IsEnabled = isViewable;
    }

    public void lsbEntries_DoubleTapped(object? sender, TappedEventArgs e) {
        mnuItemEditOrView_Click(null, null!);
    }

    #endregion

    private void ReplenishDocument() {
        var file = Document.File;
        if (file != null) {
            Title = file.Name;
            Config.Recent.Files.Add(file);
        } else {
            Title = "Bimil";
        }

        var isReadWrite = !(Document?.IsReadOnly ?? true);
        var isEditable = Settings.Current.EditableByDefault && isReadWrite;
        mnuFileSave.IsEnabled = true;
        mnuFileProperties.IsEnabled = true;
        mnuFilePropertiesPassword.IsEnabled = isReadWrite;
        mnuItemAdd.IsEnabled = isReadWrite;
        mnuItemView.IsVisible = !isEditable;
        mnuItemView.IsEnabled = false;
        mnuItemEdit.IsVisible = isEditable;
        mnuItemEdit.IsEnabled = false;
        mnuItemRemove.IsEnabled = false;

        txtFilter.IsVisible = true;
        cmbGroups.IsVisible = true;
        lsbEntries.IsVisible = true;

        ThemeImageResources.Update();  // enable/disable buttons

        txtFilter.Text = "";
        cmbGroups.SelectedItem = null;

        Replenishment.FillGroups(Document!, cmbGroups, includeAnyGroup: true);
        ReplenishEntries();
    }

    private void ReplenishEntries(EntryRecord? selectedEntry = null) {
        if (selectedEntry == null) {
            if (lsbEntries.SelectedItem is ListBoxItem { Tag: EntryRecord entry }) {
                selectedEntry = entry;
            }
        }

        lsbEntries.Items.Clear();

        var filter = txtFilter.Text ?? "";
        var group = (cmbGroups.SelectedItem as ComboBoxItem)?.Tag as string;
        var items = Document.GetEntryList(filter, group);
        foreach (var item in items) {
            var titleBlock = new TextBlock() {
                Text = item.Title,
                FontSize = FontSize * 1.25,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Center,
            };
            var groupBlock = new TextBlock() {
                Text = !string.IsNullOrEmpty(item.Group) ? item.Group : "(no group)",
                TextAlignment = TextAlignment.Right,
                FontSize = FontSize * 0.75,
                VerticalAlignment = VerticalAlignment.Center,
            };
            var dock = new DockPanel();
            dock.Children.Add(titleBlock);
            dock.Children.Add(groupBlock);
            DockPanel.SetDock(titleBlock, Dock.Left);
            DockPanel.SetDock(groupBlock, Dock.Right);

            var newLBItem = new ListBoxItem { Content = dock, Tag = item };
            lsbEntries.Items.Add(newLBItem);
            if (item == selectedEntry) {
                lsbEntries.SelectedItem = newLBItem;
            }
        }

        if ((lsbEntries.SelectedIndex < 0) && (lsbEntries.Items.Count > 0)) {
            lsbEntries.SelectedIndex = 0;
        }

        if (Document.File != null) {
            var newTitle = Document.File.Name;
            if (Document.HasChanged) { newTitle += "*"; }
            newTitle += " - Bimil";
            Title = newTitle;
        } else if (lsbEntries.Items.Count > 0) {
            Title = "[Untitled] - Bimil";
        } else {
            Title = "Bimil";
        }
    }

}
