using System.Windows.Forms;
using ScintillaNET;

namespace MarkdownEditor.Controls
{
    /// <summary>
    /// Editor panel for Markdown text editing using Scintilla
    /// </summary>
    public class EditorPanel : UserControl
    {
        private Scintilla _editor = null!;
        private Label _statusLabel = null!;
        private bool _isSyncingScroll = false;
        private int _lastLineCount = 0;
        private int _lastMarginWidth = 40;
        private string _currentTheme = "light";

        public new event EventHandler? TextChanged;
        public event EventHandler? SelectionChanged;
        public event EventHandler<ScrollEventArgs>? ScrollChanged;
        
        public class ScrollEventArgs : EventArgs
        {
            public double ScrollRatio { get; }
            public ScrollEventArgs(double ratio) => ScrollRatio = ratio;
        }

        public new string Text
        {
            get => _editor.Text;
            set => _editor.Text = value;
        }

        public string SelectedText
        {
            get => _editor.SelectedText;
            set
            {
                if (_editor.SelectionStart >= 0)
                {
                    _editor.ReplaceSelection(value);
                }
            }
        }

        public int SelectionStart
        {
            get => _editor.SelectionStart;
            set => _editor.SelectionStart = value;
        }

        public int SelectionLength
        {
            get => _editor.SelectionEnd - _editor.SelectionStart;
            set => _editor.SelectionEnd = _editor.SelectionStart + value;
        }

        public EditorPanel()
        {
            InitializeComponents();
        }

        private void InitializeComponents()
        {
            // Status label at bottom
            _statusLabel = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 24,
                Text = "Line: 1, Col: 1",
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(5, 0, 0, 0),
                BackColor = Color.FromArgb(245, 245, 245)
            };

            // Scintilla editor
            _editor = new Scintilla
            {
                Dock = DockStyle.Fill,
                WrapMode = WrapMode.None,
                IndentationGuides = IndentView.LookBoth,
                TabWidth = 4,
                UseTabs = false
            };

            // Configure font
            _editor.StyleResetDefault();
            _editor.Styles[Style.Default].Font = "Consolas";
            _editor.Styles[Style.Default].Size = 11;
            _editor.StyleClearAll();

            // Configure line numbers
            _editor.Margins[0].Type = MarginType.Number;
            _editor.Margins[0].Width = 40;
            _editor.Margins[0].Sensitive = false;

            // Configure Markdown syntax highlighting (light theme by default)
            ApplyTheme("light");

            // Event handlers
            _editor.TextChanged += OnTextChanged;
            _editor.UpdateUI += OnUpdateUI;

            // Layout
            this.Controls.Add(_editor);
            this.Controls.Add(_statusLabel);
        }

        /// <summary>
        /// Applies a theme (light or dark) to the editor
        /// </summary>
        public void ApplyTheme(string theme)
        {
            _currentTheme = theme;
            bool isDark = theme == "dark";

            // Editor background and default text
            _editor.Styles[Style.Default].BackColor = isDark ? Color.FromArgb(30, 30, 30) : Color.White;
            _editor.Styles[Style.Default].ForeColor = isDark ? Color.FromArgb(220, 220, 220) : Color.Black;
            _editor.StyleClearAll();

            // Caret color
            _editor.CaretForeColor = isDark ? Color.FromArgb(220, 220, 220) : Color.Black;

            // Line numbers
            _editor.Styles[Style.LineNumber].ForeColor = isDark ? Color.FromArgb(128, 128, 128) : Color.Gray;
            _editor.Styles[Style.LineNumber].BackColor = isDark ? Color.FromArgb(45, 45, 48) : Color.FromArgb(240, 240, 240);

            // Selection
            _editor.SetSelectionBackColor(true, isDark ? Color.FromArgb(38, 79, 120) : Color.FromArgb(173, 214, 255));

            // Status label
            _statusLabel.BackColor = isDark ? Color.FromArgb(45, 45, 48) : Color.FromArgb(245, 245, 245);
            _statusLabel.ForeColor = isDark ? Color.FromArgb(200, 200, 200) : SystemColors.ControlText;

            // Configure Markdown syntax highlighting
            ConfigureMarkdownLexer(isDark);
        }

        private void ConfigureMarkdownLexer(bool isDark = false)
        {
            _editor.LexerName = "markdown";

            if (isDark)
            {
                // Dark theme colors
                _editor.Styles[Style.Markdown.Default].ForeColor = Color.FromArgb(220, 220, 220);
                _editor.Styles[Style.Markdown.Strong1].ForeColor = Color.FromArgb(86, 156, 214);
                _editor.Styles[Style.Markdown.Strong1].Bold = true;
                _editor.Styles[Style.Markdown.Strong2].ForeColor = Color.FromArgb(86, 156, 214);
                _editor.Styles[Style.Markdown.Strong2].Bold = true;
                _editor.Styles[Style.Markdown.Em1].ForeColor = Color.FromArgb(96, 200, 128);
                _editor.Styles[Style.Markdown.Em1].Italic = true;
                _editor.Styles[Style.Markdown.Em2].ForeColor = Color.FromArgb(96, 200, 128);
                _editor.Styles[Style.Markdown.Em2].Italic = true;
                _editor.Styles[Style.Markdown.Header1].ForeColor = Color.FromArgb(220, 140, 100);
                _editor.Styles[Style.Markdown.Header1].Bold = true;
                _editor.Styles[Style.Markdown.Header1].Size = 14;
                _editor.Styles[Style.Markdown.Header2].ForeColor = Color.FromArgb(220, 140, 100);
                _editor.Styles[Style.Markdown.Header2].Bold = true;
                _editor.Styles[Style.Markdown.Header2].Size = 13;
                _editor.Styles[Style.Markdown.Header3].ForeColor = Color.FromArgb(220, 140, 100);
                _editor.Styles[Style.Markdown.Header3].Bold = true;
                _editor.Styles[Style.Markdown.Header3].Size = 12;
                _editor.Styles[Style.Markdown.Header4].ForeColor = Color.FromArgb(220, 140, 100);
                _editor.Styles[Style.Markdown.Header4].Bold = true;
                _editor.Styles[Style.Markdown.Header5].ForeColor = Color.FromArgb(220, 140, 100);
                _editor.Styles[Style.Markdown.Header5].Bold = true;
                _editor.Styles[Style.Markdown.Header6].ForeColor = Color.FromArgb(220, 140, 100);
                _editor.Styles[Style.Markdown.Header6].Bold = true;
                _editor.Styles[Style.Markdown.Code].ForeColor = Color.FromArgb(200, 160, 220);
                _editor.Styles[Style.Markdown.Code].BackColor = Color.FromArgb(45, 45, 48);
                _editor.Styles[Style.Markdown.Code2].ForeColor = Color.FromArgb(200, 160, 220);
                _editor.Styles[Style.Markdown.Code2].BackColor = Color.FromArgb(45, 45, 48);
                _editor.Styles[Style.Markdown.CodeBk].ForeColor = Color.FromArgb(200, 160, 220);
                _editor.Styles[Style.Markdown.CodeBk].BackColor = Color.FromArgb(40, 40, 40);
                _editor.Styles[Style.Markdown.Link].ForeColor = Color.FromArgb(86, 156, 214);
                _editor.Styles[Style.Markdown.Link].Underline = true;
                _editor.Styles[Style.Markdown.UListItem].ForeColor = Color.FromArgb(220, 180, 100);
                _editor.Styles[Style.Markdown.OListItem].ForeColor = Color.FromArgb(220, 180, 100);
                _editor.Styles[Style.Markdown.BlockQuote].ForeColor = Color.FromArgb(100, 180, 180);
                _editor.Styles[Style.Markdown.BlockQuote].Italic = true;
                _editor.Styles[Style.Markdown.HRule].ForeColor = Color.FromArgb(100, 100, 100);
            }
            else
            {
                // Light theme colors
                _editor.Styles[Style.Markdown.Default].ForeColor = Color.Black;
                _editor.Styles[Style.Markdown.Strong1].ForeColor = Color.DarkBlue;
                _editor.Styles[Style.Markdown.Strong1].Bold = true;
                _editor.Styles[Style.Markdown.Strong2].ForeColor = Color.DarkBlue;
                _editor.Styles[Style.Markdown.Strong2].Bold = true;
                _editor.Styles[Style.Markdown.Em1].ForeColor = Color.DarkGreen;
                _editor.Styles[Style.Markdown.Em1].Italic = true;
                _editor.Styles[Style.Markdown.Em2].ForeColor = Color.DarkGreen;
                _editor.Styles[Style.Markdown.Em2].Italic = true;
                _editor.Styles[Style.Markdown.Header1].ForeColor = Color.DarkRed;
                _editor.Styles[Style.Markdown.Header1].Bold = true;
                _editor.Styles[Style.Markdown.Header1].Size = 14;
                _editor.Styles[Style.Markdown.Header2].ForeColor = Color.DarkRed;
                _editor.Styles[Style.Markdown.Header2].Bold = true;
                _editor.Styles[Style.Markdown.Header2].Size = 13;
                _editor.Styles[Style.Markdown.Header3].ForeColor = Color.DarkRed;
                _editor.Styles[Style.Markdown.Header3].Bold = true;
                _editor.Styles[Style.Markdown.Header3].Size = 12;
                _editor.Styles[Style.Markdown.Header4].ForeColor = Color.DarkRed;
                _editor.Styles[Style.Markdown.Header4].Bold = true;
                _editor.Styles[Style.Markdown.Header5].ForeColor = Color.DarkRed;
                _editor.Styles[Style.Markdown.Header5].Bold = true;
                _editor.Styles[Style.Markdown.Header6].ForeColor = Color.DarkRed;
                _editor.Styles[Style.Markdown.Header6].Bold = true;
                _editor.Styles[Style.Markdown.Code].ForeColor = Color.Purple;
                _editor.Styles[Style.Markdown.Code].BackColor = Color.FromArgb(245, 245, 245);
                _editor.Styles[Style.Markdown.Code2].ForeColor = Color.Purple;
                _editor.Styles[Style.Markdown.Code2].BackColor = Color.FromArgb(245, 245, 245);
                _editor.Styles[Style.Markdown.CodeBk].ForeColor = Color.Purple;
                _editor.Styles[Style.Markdown.CodeBk].BackColor = Color.FromArgb(240, 240, 240);
                _editor.Styles[Style.Markdown.Link].ForeColor = Color.Blue;
                _editor.Styles[Style.Markdown.Link].Underline = true;
                _editor.Styles[Style.Markdown.UListItem].ForeColor = Color.DarkOrange;
                _editor.Styles[Style.Markdown.OListItem].ForeColor = Color.DarkOrange;
                _editor.Styles[Style.Markdown.BlockQuote].ForeColor = Color.DarkCyan;
                _editor.Styles[Style.Markdown.BlockQuote].Italic = true;
                _editor.Styles[Style.Markdown.HRule].ForeColor = Color.Gray;
            }
        }

        private void OnTextChanged(object? sender, EventArgs e)
        {
            // Update line number margin width based on line count (optimized with caching)
            int lineCount = _editor.Lines.Count;
            
            // Only recalculate width when line count changes significantly (order of magnitude)
            if (lineCount != _lastLineCount)
            {
                int oldDigits = Math.Max(3, _lastLineCount.ToString().Length);
                int newDigits = Math.Max(3, lineCount.ToString().Length);
                
                // Only update margin if digit count changed
                if (oldDigits != newDigits)
                {
                    int width = _editor.TextWidth(Style.LineNumber, new string('9', newDigits + 1)) + 5;
                    if (_lastMarginWidth != width)
                    {
                        _editor.Margins[0].Width = width;
                        _lastMarginWidth = width;
                    }
                }
                _lastLineCount = lineCount;
            }

            TextChanged?.Invoke(this, e);
        }

        private int _lastFirstVisibleLine = -1;

        private void OnUpdateUI(object? sender, UpdateUIEventArgs e)
        {
            if (e.Change.HasFlag(UpdateChange.Selection) || e.Change.HasFlag(UpdateChange.Content))
            {
                UpdateCursorPosition();
                SelectionChanged?.Invoke(this, EventArgs.Empty);
            }
            
            // Check for vertical scroll changes
            if (e.Change.HasFlag(UpdateChange.VScroll))
            {
                OnVScrollChanged();
            }
        }

        private void OnVScrollChanged()
        {
            if (_isSyncingScroll) return;
            
            int firstVisibleLine = _editor.FirstVisibleLine;
            
            // Only fire event if scroll position actually changed
            if (firstVisibleLine == _lastFirstVisibleLine) return;
            _lastFirstVisibleLine = firstVisibleLine;
            
            // Calculate scroll ratio based on first visible line
            int totalLines = _editor.Lines.Count;
            int visibleLines = _editor.LinesOnScreen;
            
            // Calculate the ratio (0 to 1)
            double maxScroll = Math.Max(1, totalLines - visibleLines);
            double ratio = firstVisibleLine / maxScroll;
            ratio = Math.Max(0, Math.Min(1, ratio));
            
            ScrollChanged?.Invoke(this, new ScrollEventArgs(ratio));
        }

        /// <summary>
        /// Scrolls the editor to a specific ratio (0-1)
        /// </summary>
        public void ScrollToRatio(double ratio)
        {
            _isSyncingScroll = true;
            try
            {
                int totalLines = _editor.Lines.Count;
                int visibleLines = _editor.LinesOnScreen;
                int maxScroll = Math.Max(0, totalLines - visibleLines);
                int targetLine = (int)(ratio * maxScroll);
                _editor.FirstVisibleLine = targetLine;
            }
            finally
            {
                _isSyncingScroll = false;
            }
        }

        private void UpdateCursorPosition()
        {
            int pos = _editor.CurrentPosition;
            int line = _editor.LineFromPosition(pos) + 1;
            int col = _editor.GetColumn(pos) + 1;
            _statusLabel.Text = $"Line: {line}, Col: {col}";
        }

        public void Undo()
        {
            if (_editor.CanUndo)
            {
                _editor.Undo();
            }
        }

        public void Redo()
        {
            if (_editor.CanRedo)
            {
                _editor.Redo();
            }
        }

        public void Cut()
        {
            _editor.Cut();
        }

        public void Copy()
        {
            _editor.Copy();
        }

        public void Paste()
        {
            _editor.Paste();
        }

        public void SelectAll()
        {
            _editor.SelectAll();
        }

        public void Clear()
        {
            _editor.ClearAll();
        }

        public void InsertText(string text)
        {
            _editor.ReplaceSelection(text);
        }

        public void InsertAtCursor(string text)
        {
            int pos = _editor.CurrentPosition;
            _editor.InsertText(pos, text);
            _editor.GotoPosition(pos + text.Length);
        }

        public void WrapSelection(string prefix, string suffix)
        {
            if (_editor.SelectionStart != _editor.SelectionEnd)
            {
                int start = _editor.SelectionStart;
                int end = _editor.SelectionEnd;
                string selected = _editor.GetTextRange(start, end - start);
                _editor.ReplaceSelection($"{prefix}{selected}{suffix}");
                _editor.SetSelection(start + prefix.Length, start + prefix.Length + selected.Length);
            }
            else
            {
                int pos = _editor.CurrentPosition;
                _editor.InsertText(pos, $"{prefix}{suffix}");
                _editor.GotoPosition(pos + prefix.Length);
            }
        }

        public void FocusEditor()
        {
            _editor.Focus();
        }

        /// <summary>
        /// Gets the internal Scintilla editor for advanced operations like Find/Replace
        /// </summary>
        internal Scintilla GetScintilla()
        {
            return _editor;
        }

        /// <summary>
        /// Gets or sets whether word wrap is enabled
        /// </summary>
        public bool WordWrap
        {
            get => _editor.WrapMode != WrapMode.None;
            set => _editor.WrapMode = value ? WrapMode.Word : WrapMode.None;
        }
    }
}
