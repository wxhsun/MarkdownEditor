using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using MarkdownEditor.Controls;
using MarkdownEditor.Resources;
using MarkdownEditor.Services;

namespace MarkdownEditor
{
    /// <summary>
    /// Panel view mode
    /// </summary>
    public enum PanelView
    {
        EditorOnly,
        PreviewOnly,
        Split
    }

    /// <summary>
    /// Main application form with split layout for editor and preview
    /// </summary>
    public partial class MainForm : Form
    {
        // Controls
        private MenuStrip _menuStrip = null!;
        private ToolStrip _toolStrip = null!;
        private StatusStrip _statusStrip = null!;
        private SplitContainer _splitContainer = null!;
        private ToolStripStatusLabel _statusLabel = null!;
        private ToolStripStatusLabel _fileLabel = null!;
        private ToolStripStatusLabel _cursorLabel = null!;
        
        // System tray
        private NotifyIcon _notifyIcon = null!;
        private ContextMenuStrip _trayContextMenu = null!;
        private bool _isReallyClosing = false;
        private FormWindowState _windowStateBeforeMinimize = FormWindowState.Normal;

        // Custom controls
        private EditorPanel _editorPanel = null!;
        private PreviewPanel _previewPanel = null!;

        // Services
        private FileManager _fileManager;
        private LanguageService _languageService;
        private ConfigService _configService;
        private System.Threading.Timer? _debounceTimer;
        private string _pendingMarkdown = string.Empty;
        private bool _isUpdating = false;
        private const int DebounceInterval = 100; // ms - reduced for faster real-time preview

        // Current theme
        private string _currentTheme = "light";
        
        // Auto-save
        private System.Threading.Timer? _autoSaveTimer;
        private bool _autoSaveEnabled = false;
        private const int AutoSaveIntervalMs = 60000; // 60 seconds default
        
        // Menu items for language switching
        private ToolStripMenuItem _fileMenu = null!;
        private ToolStripMenuItem _editMenu = null!;
        private ToolStripMenuItem _viewMenu = null!;
        private ToolStripMenuItem _recentMenu = null!;
        private ToolStripMenuItem _helpMenu = null!;
        private ToolStripMenuItem _themeMenu = null!;
        private ToolStripMenuItem _languageMenu = null!;
        private ToolStripMenuItem _syncScrollMenuItem = null!;
        private ToolStripMenuItem _wordWrapMenuItem = null!;
        private ToolStripMenuItem _editorOnlyMenuItem = null!;
        private ToolStripMenuItem _previewOnlyMenuItem = null!;
        private ToolStripMenuItem _splitViewMenuItem = null!;
        private ToolStripMenuItem _autoSaveMenuItem = null!;
        
        // Sync scroll state
        private bool _syncScrollEnabled = true;
        
        // Double Ctrl key detection
        private DateTime _lastCtrlPressTime = DateTime.MinValue;
        private const int DoubleCtrlIntervalMs = 400; // Max interval between two Ctrl presses
        
        // Toolbar buttons for language switching
        private ToolStripButton _newButton = null!;
        private ToolStripButton _openButton = null!;
        private ToolStripButton _saveButton = null!;
        private ToolStripButton _saveAsButton = null!;
        private ToolStripButton _undoButton = null!;
        private ToolStripButton _redoButton = null!;
        private ToolStripButton _boldButton = null!;
        private ToolStripButton _italicButton = null!;
        private ToolStripButton _codeButton = null!;
        private ToolStripButton _linkButton = null!;
        private ToolStripButton _imageButton = null!;
        private ToolStripButton _listButton = null!;
        private ToolStripButton _headerButton = null!;
        
        // File to open on startup (from command line)
        private string? _startupFilePath;
        
        // Find/Replace dialog
        private FindReplaceDialog? _findReplaceDialog;

        public MainForm() : this(null)
        {
        }

        public MainForm(string? filePath)
        {
            _startupFilePath = filePath;
            _fileManager = new FileManager();
            _configService = new ConfigService();
            _languageService = new LanguageService();
            _languageService.LanguageChanged += OnLanguageChanged;
            
            // Load saved recent files from config
            _fileManager.LoadRecentFiles(_configService.Settings.RecentFiles);
            
            _currentTheme = _configService.Settings.Theme;
            _autoSaveEnabled = _configService.Settings.AutoSave;
            
            InitializeComponent();
            
            // Load saved language from config (after menus are created)
            _languageService.CurrentLanguage = _configService.Settings.Language;
            
            SetupEventHandlers();
            UpdateStatusBar();
            
            // Apply initial theme to editor
            _editorPanel.ApplyTheme(_currentTheme);
            
            // Start auto-save timer if enabled
            if (_autoSaveEnabled)
            {
                StartAutoSaveTimer();
            }
        }

        private void InitializeComponent()
        {
            // Form settings
            this.Text = $"{_languageService.GetString("Title_AppName")} - {_languageService.GetString("Title_Untitled")}";
            this.StartPosition = FormStartPosition.CenterScreen;
            this.MinimumSize = new Size(800, 600);
            this.Icon = IconGenerator.GetAppIcon();
            
            // Restore window size and state - set size before maximizing
            this.Size = new Size(_configService.Settings.WindowWidth, _configService.Settings.WindowHeight);
            if (_configService.Settings.WindowMaximized)
            {
                this.WindowState = FormWindowState.Maximized;
            }

            // Menu Strip
            _menuStrip = new MenuStrip();
            CreateMenus();

            // Tool Strip
            _toolStrip = new ToolStrip();
            CreateToolbar();

            // Status Strip
            _statusStrip = new StatusStrip();
            _statusLabel = new ToolStripStatusLabel(_languageService.GetString("Status_Ready"));
            _fileLabel = new ToolStripStatusLabel($"{_languageService.GetString("Status_File")} {_languageService.GetString("Title_Untitled")}");
            _cursorLabel = new ToolStripStatusLabel($"{_languageService.GetString("Status_Line")} 1, {_languageService.GetString("Status_Col")} 1");
            _statusStrip.Items.AddRange(new ToolStripItem[] { _statusLabel, _fileLabel, _cursorLabel });

            // Split Container - don't set SplitterDistance in initializer as the control isn't sized yet
            _splitContainer = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterWidth = 6,
                Panel1MinSize = 100,
                Panel2MinSize = 100
            };

            // Editor Panel
            _editorPanel = new EditorPanel
            {
                Dock = DockStyle.Fill
            };

            // Preview Panel
            _previewPanel = new PreviewPanel
            {
                Dock = DockStyle.Fill
            };

            // Add panels to split container
            _splitContainer.Panel1.Controls.Add(_editorPanel);
            _splitContainer.Panel2.Controls.Add(_previewPanel);

            // Layout
            this.MainMenuStrip = _menuStrip;
            this.Controls.Add(_splitContainer);
            this.Controls.Add(_statusStrip);
            this.Controls.Add(_toolStrip);
            this.Controls.Add(_menuStrip);

            // Set SplitterDistance after the form is loaded and sized
            this.Load += (s, e) =>
            {
                // Restore splitter position from config
                double ratio = _configService.Settings.SplitterRatio;
                int splitterDistance = (int)(this.ClientSize.Width * ratio);
                splitterDistance = Math.Max(_splitContainer.Panel1MinSize, Math.Min(this.ClientSize.Width - _splitContainer.Panel2MinSize, splitterDistance));
                _splitContainer.SplitterDistance = splitterDistance;
                
                // Show tray icon on startup
                _notifyIcon.Visible = true;
                
                // Open startup file if provided via command line
                if (!string.IsNullOrEmpty(_startupFilePath) && File.Exists(_startupFilePath))
                {
                    OpenFile(_startupFilePath);
                }
            };
            
            // Save splitter position when moved
            _splitContainer.SplitterMoved += (s, e) =>
            {
                if (this.ClientSize.Width > 0)
                {
                    double ratio = (double)_splitContainer.SplitterDistance / this.ClientSize.Width;
                    _configService.SetSplitterRatio(ratio);
                }
            };
        }

        private void CreateMenus()
        {
            // File Menu
            _fileMenu = new ToolStripMenuItem(_languageService.GetString("Menu_File"));
            var newMenuItem = new ToolStripMenuItem(_languageService.GetString("Menu_New"), null, (s, e) => NewFile()) { ShortcutKeys = Keys.Control | Keys.N };
            var openMenuItem = new ToolStripMenuItem(_languageService.GetString("Menu_Open"), null, (s, e) => OpenFile()) { ShortcutKeys = Keys.Control | Keys.O };
            var saveMenuItem = new ToolStripMenuItem(_languageService.GetString("Menu_Save"), null, (s, e) => SaveFile()) { ShortcutKeys = Keys.Control | Keys.S };
            var saveAsMenuItem = new ToolStripMenuItem(_languageService.GetString("Menu_SaveAs"), null, (s, e) => SaveFileAs()) { ShortcutKeys = Keys.Control | Keys.Shift | Keys.S };
            var exitMenuItem = new ToolStripMenuItem(_languageService.GetString("Menu_Exit"), null, (s, e) => this.Close()) { ShortcutKeys = Keys.Alt | Keys.F4 };
            _fileMenu.DropDownItems.AddRange(new ToolStripItem[] { newMenuItem, openMenuItem, saveMenuItem, saveAsMenuItem, new ToolStripSeparator(), exitMenuItem });

            // Edit Menu
            _editMenu = new ToolStripMenuItem(_languageService.GetString("Menu_Edit"));
            var undoMenuItem = new ToolStripMenuItem(_languageService.GetString("Menu_Undo"), null, (s, e) => _editorPanel.Undo()) { ShortcutKeys = Keys.Control | Keys.Z };
            var redoMenuItem = new ToolStripMenuItem(_languageService.GetString("Menu_Redo"), null, (s, e) => _editorPanel.Redo()) { ShortcutKeys = Keys.Control | Keys.Y };
            var cutMenuItem = new ToolStripMenuItem(_languageService.GetString("Menu_Cut"), null, (s, e) => _editorPanel.Cut()) { ShortcutKeys = Keys.Control | Keys.X };
            var copyMenuItem = new ToolStripMenuItem(_languageService.GetString("Menu_Copy"), null, (s, e) => _editorPanel.Copy()) { ShortcutKeys = Keys.Control | Keys.C };
            var pasteMenuItem = new ToolStripMenuItem(_languageService.GetString("Menu_Paste"), null, (s, e) => _editorPanel.Paste()) { ShortcutKeys = Keys.Control | Keys.V };
            var selectAllMenuItem = new ToolStripMenuItem(_languageService.GetString("Menu_SelectAll"), null, (s, e) => _editorPanel.SelectAll()) { ShortcutKeys = Keys.Control | Keys.A };
            var findMenuItem = new ToolStripMenuItem(_languageService.GetString("Menu_Find"), null, (s, e) => ShowFindDialog()) { ShortcutKeys = Keys.Control | Keys.F };
            var replaceMenuItem = new ToolStripMenuItem(_languageService.GetString("Menu_Replace"), null, (s, e) => ShowReplaceDialog()) { ShortcutKeys = Keys.Control | Keys.H };
            _editMenu.DropDownItems.AddRange(new ToolStripItem[] { undoMenuItem, redoMenuItem, new ToolStripSeparator(), cutMenuItem, copyMenuItem, pasteMenuItem, new ToolStripSeparator(), selectAllMenuItem, new ToolStripSeparator(), findMenuItem, replaceMenuItem });

            // View Menu
            _viewMenu = new ToolStripMenuItem(_languageService.GetString("Menu_View"));
            var zoomInMenuItem = new ToolStripMenuItem(_languageService.GetString("Menu_ZoomIn"), null, (s, e) => _previewPanel.ZoomIn()) { ShortcutKeys = Keys.Control | Keys.Oemplus };
            var zoomOutMenuItem = new ToolStripMenuItem(_languageService.GetString("Menu_ZoomOut"), null, (s, e) => _previewPanel.ZoomOut()) { ShortcutKeys = Keys.Control | Keys.OemMinus };
            var resetZoomMenuItem = new ToolStripMenuItem(_languageService.GetString("Menu_ResetZoom"), null, (s, e) => _previewPanel.ResetZoom()) { ShortcutKeys = Keys.Control | Keys.D0 };
            _themeMenu = new ToolStripMenuItem(_languageService.GetString("Menu_Theme"));
            var lightThemeMenuItem = new ToolStripMenuItem(_languageService.GetString("Menu_Light"), null, (s, e) => SetTheme("light"));
            var darkThemeMenuItem = new ToolStripMenuItem(_languageService.GetString("Menu_Dark"), null, (s, e) => SetTheme("dark"));
            _themeMenu.DropDownItems.AddRange(new ToolStripItem[] { lightThemeMenuItem, darkThemeMenuItem });
            
            // Language Menu
            _languageMenu = new ToolStripMenuItem(_languageService.GetString("Menu_Language"));
            var englishMenuItem = new ToolStripMenuItem(_languageService.GetString("Menu_English"), null, (s, e) => SetLanguage(Language.English));
            var chineseMenuItem = new ToolStripMenuItem(_languageService.GetString("Menu_Chinese"), null, (s, e) => SetLanguage(Language.Chinese));
            _languageMenu.DropDownItems.AddRange(new ToolStripItem[] { englishMenuItem, chineseMenuItem });
            
            // Sync Scroll toggle
            _syncScrollMenuItem = new ToolStripMenuItem(_languageService.GetString("Menu_SyncScroll"), null, OnSyncScrollToggle);
            _syncScrollMenuItem.Checked = _syncScrollEnabled;
            _syncScrollMenuItem.CheckOnClick = true;
            
            // Word Wrap toggle
            _wordWrapMenuItem = new ToolStripMenuItem(_languageService.GetString("Menu_WordWrap"), null, OnWordWrapToggle);
            _wordWrapMenuItem.Checked = false;
            _wordWrapMenuItem.CheckOnClick = true;
            
            // Panel view toggles
            _editorOnlyMenuItem = new ToolStripMenuItem(_languageService.GetString("Menu_EditorOnly"), null, (s, e) => SetPanelView(PanelView.EditorOnly)) { ShortcutKeys = Keys.Control | Keys.D1 };
            _previewOnlyMenuItem = new ToolStripMenuItem(_languageService.GetString("Menu_PreviewOnly"), null, (s, e) => SetPanelView(PanelView.PreviewOnly)) { ShortcutKeys = Keys.Control | Keys.D2 };
            _splitViewMenuItem = new ToolStripMenuItem(_languageService.GetString("Menu_SplitView"), null, (s, e) => SetPanelView(PanelView.Split)) { ShortcutKeys = Keys.Control | Keys.D3 };
            _splitViewMenuItem.Checked = true; // Default is split view
            
            // Auto-save toggle
            _autoSaveMenuItem = new ToolStripMenuItem(_languageService.GetString("Menu_AutoSave"), null, OnAutoSaveToggle);
            _autoSaveMenuItem.Checked = _autoSaveEnabled;
            _autoSaveMenuItem.CheckOnClick = true;

            _viewMenu.DropDownItems.AddRange(new ToolStripItem[] {
                _editorOnlyMenuItem, _previewOnlyMenuItem, _splitViewMenuItem,
                new ToolStripSeparator(),
                zoomInMenuItem, zoomOutMenuItem, resetZoomMenuItem,
                new ToolStripSeparator(),
                _syncScrollMenuItem,
                _wordWrapMenuItem,
                _autoSaveMenuItem,
                new ToolStripSeparator(),
                _themeMenu, _languageMenu
            });

            // Recent Menu (between View and Help)
            _recentMenu = new ToolStripMenuItem(_languageService.GetString("Menu_Recent"));
            _recentMenu.DropDownOpening += OnRecentMenuDropDownOpening;
            // Initialize recent menu to show arrow indicator if there are recent files
            InitializeRecentMenu();

            // Help Menu
            _helpMenu = new ToolStripMenuItem(_languageService.GetString("Menu_Help"));
            var helpDocMenuItem = new ToolStripMenuItem(_languageService.GetString("Menu_HelpDoc"), null, (s, e) => ShowHelpDocumentation()) { ShortcutKeys = Keys.F1 };
            var exportHtmlMenuItem = new ToolStripMenuItem(_languageService.GetString("Menu_ExportHtml"), null, (s, e) => ExportToHtml());
            var exportPdfMenuItem = new ToolStripMenuItem(_languageService.GetString("Menu_ExportPdf"), null, (s, e) => ExportToPdf());
            var aboutMenuItem = new ToolStripMenuItem(_languageService.GetString("Menu_About"), null, (s, e) => ShowAbout());
            _helpMenu.DropDownItems.Add(helpDocMenuItem);
            _helpMenu.DropDownItems.Add(new ToolStripSeparator());
            _helpMenu.DropDownItems.Add(exportHtmlMenuItem);
            _helpMenu.DropDownItems.Add(exportPdfMenuItem);
            _helpMenu.DropDownItems.Add(new ToolStripSeparator());
            _helpMenu.DropDownItems.Add(aboutMenuItem);

            _menuStrip.Items.AddRange(new ToolStripItem[] { _fileMenu, _editMenu, _viewMenu, _recentMenu, _helpMenu });
        }

        private void CreateToolbar()
        {
            _newButton = new ToolStripButton(_languageService.GetString("Toolbar_New"), null, (s, e) => NewFile()) { ToolTipText = _languageService.GetString("Tooltip_New") };
            _openButton = new ToolStripButton(_languageService.GetString("Toolbar_Open"), null, (s, e) => OpenFile()) { ToolTipText = _languageService.GetString("Tooltip_Open") };
            _saveButton = new ToolStripButton(_languageService.GetString("Toolbar_Save"), null, (s, e) => SaveFile()) { ToolTipText = _languageService.GetString("Tooltip_Save") };
            _saveAsButton = new ToolStripButton(_languageService.GetString("Toolbar_SaveAs"), null, (s, e) => SaveFileAs()) { ToolTipText = _languageService.GetString("Tooltip_SaveAs") };
            _undoButton = new ToolStripButton(_languageService.GetString("Toolbar_Undo"), null, (s, e) => _editorPanel.Undo()) { ToolTipText = _languageService.GetString("Tooltip_Undo") };
            _redoButton = new ToolStripButton(_languageService.GetString("Toolbar_Redo"), null, (s, e) => _editorPanel.Redo()) { ToolTipText = _languageService.GetString("Tooltip_Redo") };
            _boldButton = new ToolStripButton(_languageService.GetString("Toolbar_Bold"), null, (s, e) => _editorPanel.WrapSelection("**", "**")) { ToolTipText = _languageService.GetString("Tooltip_Bold") };
            _italicButton = new ToolStripButton(_languageService.GetString("Toolbar_Italic"), null, (s, e) => _editorPanel.WrapSelection("*", "*")) { ToolTipText = _languageService.GetString("Tooltip_Italic") };
            _codeButton = new ToolStripButton(_languageService.GetString("Toolbar_Code"), null, (s, e) => _editorPanel.WrapSelection("`", "`")) { ToolTipText = _languageService.GetString("Tooltip_Code") };
            _linkButton = new ToolStripButton(_languageService.GetString("Toolbar_Link"), null, (s, e) => InsertLink()) { ToolTipText = _languageService.GetString("Tooltip_Link") };
            _imageButton = new ToolStripButton(_languageService.GetString("Toolbar_Image"), null, (s, e) => InsertImage()) { ToolTipText = _languageService.GetString("Tooltip_Image") };
            _listButton = new ToolStripButton(_languageService.GetString("Toolbar_List"), null, (s, e) => InsertList()) { ToolTipText = _languageService.GetString("Tooltip_List") };
            _headerButton = new ToolStripButton(_languageService.GetString("Toolbar_Header"), null, (s, e) => InsertHeader()) { ToolTipText = _languageService.GetString("Tooltip_Header") };

            _toolStrip.Items.AddRange(new ToolStripItem[] {
                _newButton, _openButton, _saveButton, _saveAsButton,
                new ToolStripSeparator(),
                _undoButton, _redoButton,
                new ToolStripSeparator(),
                _boldButton, _italicButton, _codeButton, _linkButton, _imageButton, _listButton, _headerButton
            });
        }

        private void SetupEventHandlers()
        {
            // Editor text changed - trigger preview update with debounce
            _editorPanel.TextChanged += OnEditorTextChanged;
            _editorPanel.SelectionChanged += OnEditorSelectionChanged;
            
            // Scroll synchronization
            _editorPanel.ScrollChanged += OnEditorScrollChanged;
            _previewPanel.ScrollChanged += OnPreviewScrollChanged;
            
            // Handle shortcuts from preview panel (WebView2 captures keyboard)
            _previewPanel.ShortcutKeyPressed += OnPreviewShortcutKeyPressed;
            
            // Handle click on preview panel to close menus
            _previewPanel.PreviewClicked += OnPreviewClicked;

            // Setup debounce timer
            _debounceTimer = new System.Threading.Timer(DebounceTimerCallback, null, Timeout.Infinite, Timeout.Infinite);

            // Handle form closing
            this.FormClosing += OnFormClosing;

            // Handle drag and drop
            this.AllowDrop = true;
            this.DragEnter += OnDragEnter;
            this.DragDrop += OnDragDrop;
            
            // Handle keyboard for double Ctrl detection
            this.KeyPreview = true;
            this.KeyUp += OnKeyUp;
            
            // Setup system tray
            SetupSystemTray();
        }
        
        private void OnKeyUp(object? sender, KeyEventArgs e)
        {
            // Detect double Ctrl key press (either left or right Ctrl)
            if ((e.KeyCode == Keys.ControlKey || e.KeyCode == Keys.LControlKey || e.KeyCode == Keys.RControlKey)
                && !e.Alt && !e.Shift)
            {
                DateTime now = DateTime.Now;
                TimeSpan elapsed = now - _lastCtrlPressTime;
                
                // Require minimum 50ms to avoid single key bounce, max DoubleCtrlIntervalMs
                if (elapsed.TotalMilliseconds < DoubleCtrlIntervalMs && elapsed.TotalMilliseconds > 50)
                {
                    // Double Ctrl detected - toggle sync scroll
                    ToggleSyncScroll();
                    _lastCtrlPressTime = DateTime.MinValue; // Reset to prevent triple-tap
                }
                else
                {
                    _lastCtrlPressTime = now;
                }
            }
        }
        
        private void ToggleSyncScroll()
        {
            _syncScrollEnabled = !_syncScrollEnabled;
            _syncScrollMenuItem.Checked = _syncScrollEnabled;
            
            // Show brief status message
            string status = _syncScrollEnabled ? "ON" : "OFF";
            UpdateStatusBar($"Sync Scroll: {status}");
        }
        
        private void SetupSystemTray()
        {
            // Create context menu for tray icon
            _trayContextMenu = new ContextMenuStrip();
            var showMenuItem = new ToolStripMenuItem(_languageService.GetString("Tray_Show") ?? "Show Window", null, OnTrayShowClick);
            var exitMenuItem = new ToolStripMenuItem(_languageService.GetString("Tray_Exit") ?? "Exit", null, OnTrayExitClick);
            _trayContextMenu.Items.AddRange(new ToolStripItem[] { showMenuItem, new ToolStripSeparator(), exitMenuItem });
            
            // Create notify icon
            _notifyIcon = new NotifyIcon
            {
                Icon = this.Icon,
                Text = _languageService.GetString("Title_AppName") ?? "Markdown Editor",
                ContextMenuStrip = _trayContextMenu,
                Visible = false
            };
            
            // Left-click only to show window (not right-click which shows context menu)
            _notifyIcon.MouseClick += OnTrayMouseClick;
        }
        
        private void OnTrayMouseClick(object? sender, MouseEventArgs e)
        {
            // Only show window on left-click, right-click shows context menu automatically
            if (e.Button == MouseButtons.Left)
            {
                ShowFromTray();
            }
        }
        
        private void OnTrayShowClick(object? sender, EventArgs e)
        {
            ShowFromTray();
        }
        
        private void OnTrayExitClick(object? sender, EventArgs e)
        {
            _isReallyClosing = true;
            this.Close();
        }
        
        private void ShowFromTray()
        {
            this.Show();
            this.WindowState = _windowStateBeforeMinimize;
            this.Activate();
            // Keep tray icon visible
        }
        
        private void MinimizeToTray()
        {
            // Save current window state before minimizing
            _windowStateBeforeMinimize = this.WindowState;
            // Hide find/replace dialog if open
            _findReplaceDialog?.Hide();
            // Tray icon is always visible now
            this.Hide();
        }
        
        /// <summary>
        /// Opens a file from external source (e.g., another instance passing file path)
        /// </summary>
        public void OpenFileFromExternal(string filePath)
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action(() => OpenFileFromExternal(filePath)));
                return;
            }
            
            // Force window to foreground using Windows API
            Program.ForceForegroundWindow(this);
            
            // Open the file
            if (File.Exists(filePath))
            {
                OpenFile(filePath);
            }
        }

        private void OnEditorTextChanged(object? sender, EventArgs e)
        {
            _pendingMarkdown = _editorPanel.Text;
            _debounceTimer?.Change(DebounceInterval, Timeout.Infinite);
        }

        private void OnEditorSelectionChanged(object? sender, EventArgs e)
        {
            UpdateCursorLabel();
        }

        private void OnSyncScrollToggle(object? sender, EventArgs e)
        {
            _syncScrollEnabled = _syncScrollMenuItem.Checked;
        }

        private void OnWordWrapToggle(object? sender, EventArgs e)
        {
            _editorPanel.WordWrap = _wordWrapMenuItem.Checked;
        }

        private void OnEditorScrollChanged(object? sender, EditorPanel.ScrollEventArgs e)
        {
            if (_syncScrollEnabled)
            {
                _previewPanel.ScrollToRatio(e.ScrollRatio);
            }
        }

        private void OnPreviewScrollChanged(object? sender, PreviewPanel.ScrollEventArgs e)
        {
            if (_syncScrollEnabled)
            {
                _editorPanel.ScrollToRatio(e.ScrollRatio);
            }
        }

        private void OnPreviewShortcutKeyPressed(object? sender, KeyEventArgs e)
        {
            // Handle shortcuts forwarded from WebView2 preview panel
            Keys keyData = e.KeyData;
            
            // Call ProcessCmdKey to handle the shortcut
            var msg = new Message();
            ProcessCmdKey(ref msg, keyData);
            e.Handled = true;
        }
        
        private void OnPreviewClicked(object? sender, EventArgs e)
        {
            // Close any open menus when preview panel is clicked
            _menuStrip.MenuActivate -= null; // Force close
            foreach (ToolStripItem item in _menuStrip.Items)
            {
                if (item is ToolStripMenuItem menuItem)
                {
                    menuItem.HideDropDown();
                }
            }
        }

        private void DebounceTimerCallback(object? state)
        {
            if (_isUpdating)
                return;

            _isUpdating = true;

            try
            {
                if (this.IsHandleCreated && !this.IsDisposed)
                {
                    // Use BeginInvoke for async UI update to avoid blocking timer thread
                    this.BeginInvoke(new Action(() =>
                    {
                        try
                        {
                            _previewPanel.UpdatePreview(_pendingMarkdown);
                            UpdateStatusBar(_languageService.GetString("Status_PreviewUpdated"));
                        }
                        finally
                        {
                            _isUpdating = false;
                        }
                    }));
                    return; // _isUpdating will be reset in the UI thread
                }
            }
            catch
            {
                // Ignore invoke errors
            }
            _isUpdating = false;
        }

        private void OnFormClosing(object? sender, FormClosingEventArgs e)
        {
            // If user clicked X button, minimize to tray instead of closing
            if (e.CloseReason == CloseReason.UserClosing && !_isReallyClosing)
            {
                e.Cancel = true;
                MinimizeToTray();
                return;
            }
            
            // Really closing - cleanup
            _debounceTimer?.Dispose();
            _autoSaveTimer?.Dispose();
            _notifyIcon?.Dispose();
            
            // Save window size
            if (this.WindowState == FormWindowState.Maximized)
            {
                _configService.SetWindowSize(
                    this.RestoreBounds.Width,
                    this.RestoreBounds.Height,
                    true);
            }
            else
            {
                _configService.SetWindowSize(
                    this.Width,
                    this.Height,
                    false);
            }
        }

        private void OnDragEnter(object? sender, DragEventArgs e)
        {
            if (e.Data?.GetDataPresent(DataFormats.FileDrop) == true)
            {
                e.Effect = DragDropEffects.Copy;
            }
        }

        private void OnDragDrop(object? sender, DragEventArgs e)
        {
            string[]? files = e.Data?.GetData(DataFormats.FileDrop) as string[];
            if (files != null && files.Length > 0)
            {
                string filePath = files[0];
                if (Path.GetExtension(filePath).ToLower() is ".md" or ".markdown" or ".mdown")
                {
                    OpenFile(filePath);
                }
            }
        }

        // File Operations
        private void NewFile()
        {
            _fileManager.CreateNewFile();
            _editorPanel.Clear();
            _previewPanel.UpdatePreview(string.Empty);
            UpdateStatusBar(_languageService.GetString("Status_NewFile"));
            UpdateTitle();
        }

        private void OpenFile(string? filePath = null)
        {
            if (string.IsNullOrEmpty(filePath))
            {
                using var dialog = new OpenFileDialog
                {
                    Filter = $"{_languageService.GetString("Dialog_FilterMd")}|*.md;*.markdown;*.mdown|{_languageService.GetString("Dialog_FilterAll")}|*.*",
                    Title = _languageService.GetString("Dialog_OpenTitle"),
                    Multiselect = false
                };

                if (dialog.ShowDialog() != DialogResult.OK)
                    return;

                filePath = dialog.FileName;
            }

            var result = _fileManager.OpenFile(filePath);
            if (result.Success)
            {
                _editorPanel.Text = result.Content;
                _previewPanel.UpdatePreview(_editorPanel.Text);
                UpdateStatusBar($"{_languageService.GetString("Msg_Opened")} {Path.GetFileName(filePath)}");
                UpdateTitle();
                
                // Save recent files to config
                SaveRecentFilesToConfig();
            }
            else
            {
                MessageBox.Show(result.ErrorMessage, _languageService.GetString("Msg_Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SaveFile()
        {
            if (string.IsNullOrEmpty(_fileManager.CurrentFilePath))
            {
                SaveFileAs();
                return;
            }

            var result = _fileManager.SaveFile(_editorPanel.Text);
            if (result.Success)
            {
                UpdateStatusBar($"{_languageService.GetString("Msg_Saved")} {Path.GetFileName(_fileManager.CurrentFilePath)}");
                UpdateTitle();
                SaveRecentFilesToConfig();
            }
            else
            {
                MessageBox.Show(result.ErrorMessage, _languageService.GetString("Msg_Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SaveFileAs()
        {
            using var dialog = new SaveFileDialog
            {
                Filter = $"{_languageService.GetString("Dialog_FilterMd")}|*.md|{_languageService.GetString("Dialog_FilterAll")}|*.*",
                Title = _languageService.GetString("Dialog_SaveTitle"),
                DefaultExt = ".md",
                FileName = _fileManager.CurrentFileName
            };

            if (dialog.ShowDialog() != DialogResult.OK)
                return;

            var result = _fileManager.SaveFileAs(_editorPanel.Text, dialog.FileName);
            if (result.Success)
            {
                UpdateStatusBar($"Saved: {Path.GetFileName(_fileManager.CurrentFilePath)}");
                UpdateTitle();
                SaveRecentFilesToConfig();
            }
            else
            {
                MessageBox.Show(result.ErrorMessage, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SaveRecentFilesToConfig()
        {
            var recentFiles = _fileManager.GetRecentFiles();
            _configService.SetRecentFiles(recentFiles);
        }

        // Recent Menu Operations
        private void InitializeRecentMenu()
        {
            // Add placeholder items to show arrow indicator if there are recent files
            var recentFiles = _configService.Settings.RecentFiles;
            if (recentFiles.Count > 0)
            {
                // Add a placeholder item so the arrow shows up
                // This will be replaced when the dropdown opens
                var placeholder = new ToolStripMenuItem("...");
                placeholder.Enabled = false;
                _recentMenu.DropDownItems.Add(placeholder);
            }
        }
        
        private void OnRecentMenuDropDownOpening(object? sender, EventArgs e)
        {
            UpdateRecentMenu();
        }

        private void UpdateRecentMenu()
        {
            _recentMenu.DropDownItems.Clear();
            
            var recentFiles = _configService.Settings.RecentFiles;
            
            // Add recent files
            for (int i = 0; i < recentFiles.Count; i++)
            {
                string filePath = recentFiles[i];
                string fileName = Path.GetFileName(filePath);
                var item = new ToolStripMenuItem($"{i + 1}. {fileName}", null, OnRecentFileClick);
                item.Tag = filePath;
                item.ToolTipText = filePath;
                _recentMenu.DropDownItems.Add(item);
            }
            
            // Add separator and clear option
            if (recentFiles.Count > 0)
            {
                _recentMenu.DropDownItems.Add(new ToolStripSeparator());
            }
            
            // Always show clear recent files option
            var clearRecentMenuItem = new ToolStripMenuItem(_languageService.GetString("Menu_ClearRecent"), null, (s, e) => ClearRecentFiles());
            clearRecentMenuItem.Enabled = recentFiles.Count > 0;
            _recentMenu.DropDownItems.Add(clearRecentMenuItem);
        }

        private void OnRecentFileClick(object? sender, EventArgs e)
        {
            if (sender is ToolStripMenuItem item && item.Tag is string filePath)
            {
                if (File.Exists(filePath))
                {
                    OpenFile(filePath);
                }
                else
                {
                    MessageBox.Show($"{_languageService.GetString("Msg_Error")}: {filePath}", _languageService.GetString("Msg_Error"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    // Remove non-existent file from list
                    _configService.Settings.RecentFiles.Remove(filePath);
                    _configService.Save();
                }
            }
        }

        private void ClearRecentFiles()
        {
            _configService.Settings.RecentFiles.Clear();
            _configService.Save();
            _fileManager.ClearRecentFiles();
            UpdateRecentMenu();
        }

        // Formatting Operations
        private void InsertLink()
        {
            _editorPanel.FocusEditor();
            _editorPanel.WrapSelection("[", "](url)");
        }

        private void InsertImage()
        {
            _editorPanel.FocusEditor();
            _editorPanel.WrapSelection("![", "](url)");
        }

        private void InsertList()
        {
            _editorPanel.FocusEditor();
            _editorPanel.InsertAtCursor("\n- Item 1\n- Item 2\n- Item 3\n");
        }

        private void InsertHeader()
        {
            _editorPanel.FocusEditor();
            _editorPanel.InsertAtCursor("\n## Header\n");
        }

        // Find/Replace
        private void ShowFindDialog()
        {
            EnsureFindReplaceDialog();
            _findReplaceDialog!.ShowFind();
        }

        private void ShowReplaceDialog()
        {
            EnsureFindReplaceDialog();
            _findReplaceDialog!.ShowReplace();
        }

        private void EnsureFindReplaceDialog()
        {
            if (_findReplaceDialog == null)
            {
                _findReplaceDialog = new FindReplaceDialog(_editorPanel.GetScintilla(), _languageService);
                _findReplaceDialog.Owner = this;
            }
        }

        // Panel View
        private void SetPanelView(PanelView view)
        {
            _editorOnlyMenuItem.Checked = view == PanelView.EditorOnly;
            _previewOnlyMenuItem.Checked = view == PanelView.PreviewOnly;
            _splitViewMenuItem.Checked = view == PanelView.Split;

            switch (view)
            {
                case PanelView.EditorOnly:
                    _splitContainer.Panel2Collapsed = true;
                    _splitContainer.Panel1Collapsed = false;
                    break;
                case PanelView.PreviewOnly:
                    _splitContainer.Panel1Collapsed = true;
                    _splitContainer.Panel2Collapsed = false;
                    break;
                case PanelView.Split:
                    _splitContainer.Panel1Collapsed = false;
                    _splitContainer.Panel2Collapsed = false;
                    break;
            }
        }

        // Theme
        private void SetTheme(string theme)
        {
            _currentTheme = theme;
            _editorPanel.ApplyTheme(theme);
            _previewPanel.SetTheme(theme);
            _previewPanel.UpdatePreview(_editorPanel.Text);
            UpdateStatusBar($"{_languageService.GetString("Msg_Theme")} {theme}");
            _configService.SetTheme(theme);
        }

        // Language
        private void SetLanguage(Language language)
        {
            _languageService.CurrentLanguage = language;
            _configService.SetLanguage(language);
        }

        private void OnLanguageChanged(object? sender, EventArgs e)
        {
            UpdateAllTexts();
        }

        private void UpdateAllTexts()
        {
            // Update menus
            _fileMenu.Text = _languageService.GetString("Menu_File");
            _editMenu.Text = _languageService.GetString("Menu_Edit");
            _viewMenu.Text = _languageService.GetString("Menu_View");
            _recentMenu.Text = _languageService.GetString("Menu_Recent");
            _helpMenu.Text = _languageService.GetString("Menu_Help");
            _themeMenu.Text = _languageService.GetString("Menu_Theme");
            _languageMenu.Text = _languageService.GetString("Menu_Language");
            
            // Update file menu items
            if (_fileMenu.DropDownItems.Count >= 6)
            {
                _fileMenu.DropDownItems[0].Text = _languageService.GetString("Menu_New");
                _fileMenu.DropDownItems[1].Text = _languageService.GetString("Menu_Open");
                _fileMenu.DropDownItems[2].Text = _languageService.GetString("Menu_Save");
                _fileMenu.DropDownItems[3].Text = _languageService.GetString("Menu_SaveAs");
                _fileMenu.DropDownItems[5].Text = _languageService.GetString("Menu_Exit");
            }
            
            // Update edit menu items
            if (_editMenu.DropDownItems.Count >= 11)
            {
                _editMenu.DropDownItems[0].Text = _languageService.GetString("Menu_Undo");
                _editMenu.DropDownItems[1].Text = _languageService.GetString("Menu_Redo");
                _editMenu.DropDownItems[3].Text = _languageService.GetString("Menu_Cut");
                _editMenu.DropDownItems[4].Text = _languageService.GetString("Menu_Copy");
                _editMenu.DropDownItems[5].Text = _languageService.GetString("Menu_Paste");
                _editMenu.DropDownItems[7].Text = _languageService.GetString("Menu_SelectAll");
                // Index 8 is separator
                _editMenu.DropDownItems[9].Text = _languageService.GetString("Menu_Find");
                _editMenu.DropDownItems[10].Text = _languageService.GetString("Menu_Replace");
            }
            
            // Update view menu items
            _editorOnlyMenuItem.Text = _languageService.GetString("Menu_EditorOnly");
            _previewOnlyMenuItem.Text = _languageService.GetString("Menu_PreviewOnly");
            _splitViewMenuItem.Text = _languageService.GetString("Menu_SplitView");
            _syncScrollMenuItem.Text = _languageService.GetString("Menu_SyncScroll");
            _wordWrapMenuItem.Text = _languageService.GetString("Menu_WordWrap");
            _autoSaveMenuItem.Text = _languageService.GetString("Menu_AutoSave");
            
            if (_viewMenu.DropDownItems.Count >= 14)
            {
                // Index 0-2: panel view items, 3: separator
                // Index 4-6: zoom items, 7: separator
                _viewMenu.DropDownItems[4].Text = _languageService.GetString("Menu_ZoomIn");
                _viewMenu.DropDownItems[5].Text = _languageService.GetString("Menu_ZoomOut");
                _viewMenu.DropDownItems[6].Text = _languageService.GetString("Menu_ResetZoom");
                // Index 8: sync scroll, 9: word wrap, 10: separator
                if (_themeMenu.DropDownItems.Count >= 2)
                {
                    _themeMenu.DropDownItems[0].Text = _languageService.GetString("Menu_Light");
                    _themeMenu.DropDownItems[1].Text = _languageService.GetString("Menu_Dark");
                }
                if (_languageMenu.DropDownItems.Count >= 2)
                {
                    _languageMenu.DropDownItems[0].Text = _languageService.GetString("Menu_English");
                    _languageMenu.DropDownItems[1].Text = _languageService.GetString("Menu_Chinese");
                }
            }
            
            // Update help menu items
            if (_helpMenu.DropDownItems.Count >= 5)
            {
                _helpMenu.DropDownItems[0].Text = _languageService.GetString("Menu_HelpDoc");
                // Index 1 is separator
                _helpMenu.DropDownItems[2].Text = _languageService.GetString("Menu_ExportHtml");
                _helpMenu.DropDownItems[3].Text = _languageService.GetString("Menu_ExportPdf");
                // Index 4 is separator
                _helpMenu.DropDownItems[5].Text = _languageService.GetString("Menu_About");
            }
            
            // Update toolbar
            _newButton.Text = _languageService.GetString("Toolbar_New");
            _newButton.ToolTipText = _languageService.GetString("Tooltip_New");
            _openButton.Text = _languageService.GetString("Toolbar_Open");
            _openButton.ToolTipText = _languageService.GetString("Tooltip_Open");
            _saveButton.Text = _languageService.GetString("Toolbar_Save");
            _saveButton.ToolTipText = _languageService.GetString("Tooltip_Save");
            _saveAsButton.Text = _languageService.GetString("Toolbar_SaveAs");
            _saveAsButton.ToolTipText = _languageService.GetString("Tooltip_SaveAs");
            _undoButton.Text = _languageService.GetString("Toolbar_Undo");
            _undoButton.ToolTipText = _languageService.GetString("Tooltip_Undo");
            _redoButton.Text = _languageService.GetString("Toolbar_Redo");
            _redoButton.ToolTipText = _languageService.GetString("Tooltip_Redo");
            _boldButton.Text = _languageService.GetString("Toolbar_Bold");
            _boldButton.ToolTipText = _languageService.GetString("Tooltip_Bold");
            _italicButton.Text = _languageService.GetString("Toolbar_Italic");
            _italicButton.ToolTipText = _languageService.GetString("Tooltip_Italic");
            _codeButton.Text = _languageService.GetString("Toolbar_Code");
            _codeButton.ToolTipText = _languageService.GetString("Tooltip_Code");
            _linkButton.Text = _languageService.GetString("Toolbar_Link");
            _linkButton.ToolTipText = _languageService.GetString("Tooltip_Link");
            _imageButton.Text = _languageService.GetString("Toolbar_Image");
            _imageButton.ToolTipText = _languageService.GetString("Tooltip_Image");
            _listButton.Text = _languageService.GetString("Toolbar_List");
            _listButton.ToolTipText = _languageService.GetString("Tooltip_List");
            _headerButton.Text = _languageService.GetString("Toolbar_Header");
            _headerButton.ToolTipText = _languageService.GetString("Tooltip_Header");
            
            // Update status bar
            UpdateStatusBar();
            
            // Update title
            UpdateTitle();
        }

        // Auto-Save
        private void OnAutoSaveToggle(object? sender, EventArgs e)
        {
            _autoSaveEnabled = _autoSaveMenuItem.Checked;
            _configService.SetAutoSave(_autoSaveEnabled);

            if (_autoSaveEnabled)
            {
                StartAutoSaveTimer();
                UpdateStatusBar(_languageService.GetString("Status_AutoSaveOn"));
            }
            else
            {
                StopAutoSaveTimer();
                UpdateStatusBar(_languageService.GetString("Status_AutoSaveOff"));
            }
        }

        private void StartAutoSaveTimer()
        {
            _autoSaveTimer?.Dispose();
            _autoSaveTimer = new System.Threading.Timer(AutoSaveTimerCallback, null, AutoSaveIntervalMs, AutoSaveIntervalMs);
        }

        private void StopAutoSaveTimer()
        {
            _autoSaveTimer?.Dispose();
            _autoSaveTimer = null;
        }

        private void AutoSaveTimerCallback(object? state)
        {
            if (!_autoSaveEnabled) return;
            if (string.IsNullOrEmpty(_fileManager.CurrentFilePath)) return;

            try
            {
                if (this.IsHandleCreated && !this.IsDisposed)
                {
                    this.BeginInvoke(new Action(() =>
                    {
                        try
                        {
                            var result = _fileManager.SaveFile(_editorPanel.Text);
                            if (result.Success)
                            {
                                UpdateStatusBar(_languageService.GetString("Status_AutoSaved"));
                            }
                        }
                        catch
                        {
                            // Ignore auto-save errors silently
                        }
                    }));
                }
            }
            catch
            {
                // Ignore invoke errors
            }
        }

        // Export
        private void ExportToHtml()
        {
            using var dialog = new SaveFileDialog
            {
                Filter = "HTML Files (*.html)|*.html|All Files (*.*)|*.*",
                Title = _languageService.GetString("Dialog_ExportHtmlTitle"),
                DefaultExt = ".html",
                FileName = Path.GetFileNameWithoutExtension(_fileManager.CurrentFileName) + ".html"
            };

            if (dialog.ShowDialog() != DialogResult.OK)
                return;

            try
            {
                string markdown = _editorPanel.Text;
                string htmlBody = new MarkdownParser().ConvertToHtml(markdown);
                string theme = _currentTheme;
                string bgColor = theme == "dark" ? "#1e1e1e" : "#ffffff";
                string textColor = theme == "dark" ? "#d4d4d4" : "#333333";
                string hljsTheme = theme == "dark" ? "github-dark" : "github";

                string fullHtml = $@"<!DOCTYPE html>
<html lang='en'>
<head>
    <meta charset='UTF-8'>
    <meta name='viewport' content='width=device-width, initial-scale=1.0'>
    <title>{Path.GetFileNameWithoutExtension(_fileManager.CurrentFileName)}</title>
    <link rel='stylesheet' href='https://cdnjs.cloudflare.com/ajax/libs/highlight.js/11.9.0/styles/{hljsTheme}.min.css'>
    <script src='https://cdnjs.cloudflare.com/ajax/libs/highlight.js/11.9.0/highlight.min.js'></script>
    <style>
        body {{
            font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif;
            line-height: 1.6;
            padding: 20px;
            max-width: 900px;
            margin: 0 auto;
            background-color: {bgColor};
            color: {textColor};
        }}
        pre {{ border-radius: 6px; padding: 16px; overflow: auto; }}
        code {{ font-family: 'SFMono-Regular', Consolas, monospace; font-size: 0.9em; }}
        blockquote {{ border-left: 4px solid #888; padding: 0 1em; margin: 1em 0; }}
        table {{ border-collapse: collapse; width: 100%; }}
        table th, table td {{ border: 1px solid #888; padding: 6px 13px; }}
        img {{ max-width: 100%; }}
    </style>
</head>
<body>
    {htmlBody}
    <script>
        document.querySelectorAll('pre code').forEach(function(block) {{
            hljs.highlightElement(block);
        }});
    </script>
</body>
</html>";

                File.WriteAllText(dialog.FileName, fullHtml, System.Text.Encoding.UTF8);
                UpdateStatusBar($"{_languageService.GetString("Msg_ExportedHtml")} {Path.GetFileName(dialog.FileName)}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to export HTML: {ex.Message}", _languageService.GetString("Msg_Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void ExportToPdf()
        {
            using var dialog = new SaveFileDialog
            {
                Filter = "PDF Files (*.pdf)|*.pdf|All Files (*.*)|*.*",
                Title = _languageService.GetString("Dialog_ExportPdfTitle"),
                DefaultExt = ".pdf",
                FileName = Path.GetFileNameWithoutExtension(_fileManager.CurrentFileName) + ".pdf"
            };

            if (dialog.ShowDialog() != DialogResult.OK)
                return;

            try
            {
                // Use WebView2's built-in print to PDF capability
                if (_previewPanel.IsWebViewReady)
                {
                    // Ensure preview is up to date
                    _previewPanel.UpdatePreview(_editorPanel.Text);

                    // Show print dialog which allows saving as PDF
                    await _previewPanel.ShowPrintDialogAsync();
                    UpdateStatusBar(_languageService.GetString("Msg_ExportedPdf"));
                }
                else
                {
                    MessageBox.Show(_languageService.GetString("Msg_PreviewNotReady"), _languageService.GetString("Msg_Error"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to export PDF: {ex.Message}", _languageService.GetString("Msg_Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Help Documentation
        private void ShowHelpDocumentation()
        {
            // Load help file based on current language
            string resourceName = _languageService.CurrentLanguage == Language.Chinese
                ? "MarkdownEditor.Resources.Help_zh.md"
                : "MarkdownEditor.Resources.Help_en.md";
            
            try
            {
                var assembly = System.Reflection.Assembly.GetExecutingAssembly();
                using var stream = assembly.GetManifestResourceStream(resourceName);
                if (stream != null)
                {
                    using var reader = new StreamReader(stream);
                    string helpContent = reader.ReadToEnd();
                    _editorPanel.Text = helpContent;
                    _previewPanel.UpdatePreview(helpContent);
                    _fileManager.CreateNewFile(); // Reset file state
                    UpdateTitle();
                    UpdateStatusBar(_languageService.GetString("Menu_HelpDoc"));
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to load help: {ex.Message}", _languageService.GetString("Msg_Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // About
        private void ShowAbout()
        {
            MessageBox.Show(
                _languageService.GetString("About_Text"),
                _languageService.GetString("About_Title"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        // Status Bar Updates
        private void UpdateStatusBar(string? message = null)
        {
            if (message != null)
            {
                _statusLabel.Text = message;
            }
            _fileLabel.Text = $"{_languageService.GetString("Status_File")} {_fileManager.CurrentFileName}";
        }

        private void UpdateCursorLabel()
        {
            // Get cursor position from editor panel status
            // This is handled internally by the EditorPanel
        }

        private void UpdateTitle()
        {
            string fileName = _fileManager.CurrentFileName;
            this.Text = $"{_languageService.GetString("Title_AppName")} - {fileName}";
            
            // Set document title for PDF export (remove extension)
            string titleWithoutExt = Path.GetFileNameWithoutExtension(fileName);
            _previewPanel.SetDocumentTitle(titleWithoutExt);
        }

        /// <summary>
        /// Override ProcessCmdKey to handle shortcuts even when WebView2 has focus
        /// </summary>
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            // Handle shortcuts that should work regardless of focus
            switch (keyData)
            {
                case Keys.Control | Keys.N:
                    NewFile();
                    return true;
                case Keys.Control | Keys.O:
                    OpenFile();
                    return true;
                case Keys.Control | Keys.S:
                    SaveFile();
                    return true;
                case Keys.Control | Keys.Shift | Keys.S:
                    SaveFileAs();
                    return true;
                case Keys.Control | Keys.F:
                    ShowFindDialog();
                    return true;
                case Keys.Control | Keys.H:
                    ShowReplaceDialog();
                    return true;
                case Keys.Control | Keys.D1:
                    SetPanelView(PanelView.EditorOnly);
                    return true;
                case Keys.Control | Keys.D2:
                    SetPanelView(PanelView.PreviewOnly);
                    return true;
                case Keys.Control | Keys.D3:
                    SetPanelView(PanelView.Split);
                    return true;
                case Keys.Control | Keys.Oemplus:
                case Keys.Control | Keys.Add:
                    _previewPanel.ZoomIn();
                    return true;
                case Keys.Control | Keys.OemMinus:
                case Keys.Control | Keys.Subtract:
                    _previewPanel.ZoomOut();
                    return true;
                case Keys.Control | Keys.D0:
                case Keys.Control | Keys.NumPad0:
                    _previewPanel.ResetZoom();
                    return true;
                case Keys.F1:
                    ShowHelpDocumentation();
                    return true;
            }
            
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}
