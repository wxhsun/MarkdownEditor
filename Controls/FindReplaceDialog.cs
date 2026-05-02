using System;
using System.Drawing;
using System.Windows.Forms;
using ScintillaNET;
using MarkdownEditor.Services;

namespace MarkdownEditor.Controls
{
    /// <summary>
    /// Find and Replace dialog similar to Notepad++
    /// </summary>
    public class FindReplaceDialog : Form
    {
        private readonly Scintilla _editor;
        private readonly LanguageService _languageService;
        
        // Controls
        private TextBox _findTextBox = null!;
        private TextBox _replaceTextBox = null!;
        private CheckBox _matchCaseCheckBox = null!;
        private CheckBox _wholeWordCheckBox = null!;
        private CheckBox _wrapAroundCheckBox = null!;
        private RadioButton _upRadioButton = null!;
        private RadioButton _downRadioButton = null!;
        private Button _findNextButton = null!;
        private Button _findPrevButton = null!;
        private Button _replaceButton = null!;
        private Button _replaceAllButton = null!;
        private Button _closeButton = null!;
        private Button _closeButton2 = null!;
        private Label _statusLabel = null!;
        private TabControl _tabControl = null!;
        private TabPage _findTab = null!;
        private TabPage _replaceTab = null!;
        private GroupBox _directionGroup = null!;
        private Label _findLabel = null!;
        private Label _findLabel2 = null!;
        private Label _replaceLabel = null!;
        private CheckBox _matchCaseCheckBox2 = null!;
        private CheckBox _wholeWordCheckBox2 = null!;
        private Button _findNextButton2 = null!;
        
        // Search state
        private int _lastSearchPos = -1;
        private string _lastSearchText = string.Empty;

        public FindReplaceDialog(Scintilla editor, LanguageService languageService)
        {
            _editor = editor;
            _languageService = languageService;
            _languageService.LanguageChanged += OnLanguageChanged;
            InitializeComponents();
            UpdateTexts();
        }

        private void InitializeComponents()
        {
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.ShowInTaskbar = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.Size = new Size(520, 260);
            this.KeyPreview = true;
            this.KeyDown += OnKeyDown;

            _tabControl = new TabControl
            {
                Location = new Point(10, 10),
                Size = new Size(492, 205)
            };

            // Find tab
            _findTab = new TabPage();
            CreateFindTabContent(_findTab);
            _tabControl.TabPages.Add(_findTab);

            // Replace tab
            _replaceTab = new TabPage();
            CreateReplaceTabContent(_replaceTab);
            _tabControl.TabPages.Add(_replaceTab);

            this.Controls.Add(_tabControl);
        }

        private void CreateFindTabContent(TabPage tab)
        {
            // Find what label
            _findLabel = new Label
            {
                Location = new Point(15, 22),
                Size = new Size(80, 20)
            };
            tab.Controls.Add(_findLabel);

            // Find text box
            _findTextBox = new TextBox
            {
                Location = new Point(100, 19),
                Size = new Size(260, 23)
            };
            _findTextBox.TextChanged += (s, e) => _statusLabel.Text = string.Empty;
            tab.Controls.Add(_findTextBox);

            // Options - first row
            _matchCaseCheckBox = new CheckBox
            {
                Location = new Point(15, 55),
                Size = new Size(110, 22)
            };
            tab.Controls.Add(_matchCaseCheckBox);

            _wrapAroundCheckBox = new CheckBox
            {
                Location = new Point(130, 55),
                Size = new Size(110, 22),
                Checked = true
            };
            tab.Controls.Add(_wrapAroundCheckBox);

            _wholeWordCheckBox = new CheckBox
            {
                Location = new Point(15, 80),
                Size = new Size(110, 22)
            };
            tab.Controls.Add(_wholeWordCheckBox);

            // Direction group
            _directionGroup = new GroupBox
            {
                Location = new Point(250, 50),
                Size = new Size(110, 65)
            };

            _upRadioButton = new RadioButton
            {
                Location = new Point(10, 18),
                Size = new Size(90, 22)
            };
            _directionGroup.Controls.Add(_upRadioButton);

            _downRadioButton = new RadioButton
            {
                Location = new Point(10, 40),
                Size = new Size(90, 22),
                Checked = true
            };
            _directionGroup.Controls.Add(_downRadioButton);
            tab.Controls.Add(_directionGroup);

            // Buttons
            _findNextButton = new Button
            {
                Location = new Point(375, 18),
                Size = new Size(95, 28)
            };
            _findNextButton.Click += (s, e) => FindNext();
            tab.Controls.Add(_findNextButton);

            _findPrevButton = new Button
            {
                Location = new Point(375, 52),
                Size = new Size(95, 28)
            };
            _findPrevButton.Click += (s, e) => FindPrevious();
            tab.Controls.Add(_findPrevButton);

            _closeButton = new Button
            {
                Location = new Point(375, 86),
                Size = new Size(95, 28)
            };
            _closeButton.Click += (s, e) => this.Hide();
            tab.Controls.Add(_closeButton);

            // Status label
            _statusLabel = new Label
            {
                Location = new Point(15, 125),
                Size = new Size(350, 20),
                ForeColor = Color.Red
            };
            tab.Controls.Add(_statusLabel);
        }

        private void CreateReplaceTabContent(TabPage tab)
        {
            // Find what label
            _findLabel2 = new Label
            {
                Location = new Point(15, 22),
                Size = new Size(85, 20)
            };
            tab.Controls.Add(_findLabel2);

            // Find text box (synced with main find textbox)
            var findTextBox = new TextBox
            {
                Location = new Point(105, 19),
                Size = new Size(255, 23)
            };
            findTextBox.TextChanged += (s, e) => 
            {
                _findTextBox.Text = findTextBox.Text;
                _statusLabel.Text = string.Empty;
            };
            _findTextBox.TextChanged += (s, e) => findTextBox.Text = _findTextBox.Text;
            tab.Controls.Add(findTextBox);

            // Replace with label
            _replaceLabel = new Label
            {
                Location = new Point(15, 52),
                Size = new Size(85, 20)
            };
            tab.Controls.Add(_replaceLabel);

            // Replace text box
            _replaceTextBox = new TextBox
            {
                Location = new Point(105, 49),
                Size = new Size(255, 23)
            };
            tab.Controls.Add(_replaceTextBox);

            // Options
            _matchCaseCheckBox2 = new CheckBox
            {
                Location = new Point(15, 85),
                Size = new Size(110, 22)
            };
            _matchCaseCheckBox2.CheckedChanged += (s, e) => _matchCaseCheckBox.Checked = _matchCaseCheckBox2.Checked;
            _matchCaseCheckBox.CheckedChanged += (s, e) => _matchCaseCheckBox2.Checked = _matchCaseCheckBox.Checked;
            tab.Controls.Add(_matchCaseCheckBox2);

            _wholeWordCheckBox2 = new CheckBox
            {
                Location = new Point(130, 85),
                Size = new Size(110, 22)
            };
            _wholeWordCheckBox2.CheckedChanged += (s, e) => _wholeWordCheckBox.Checked = _wholeWordCheckBox2.Checked;
            _wholeWordCheckBox.CheckedChanged += (s, e) => _wholeWordCheckBox2.Checked = _wholeWordCheckBox.Checked;
            tab.Controls.Add(_wholeWordCheckBox2);

            // Buttons
            _findNextButton2 = new Button
            {
                Location = new Point(375, 18),
                Size = new Size(95, 28)
            };
            _findNextButton2.Click += (s, e) => FindNext();
            tab.Controls.Add(_findNextButton2);

            _replaceButton = new Button
            {
                Location = new Point(375, 52),
                Size = new Size(95, 28)
            };
            _replaceButton.Click += (s, e) => Replace();
            tab.Controls.Add(_replaceButton);

            _replaceAllButton = new Button
            {
                Location = new Point(375, 86),
                Size = new Size(95, 28)
            };
            _replaceAllButton.Click += (s, e) => ReplaceAll();
            tab.Controls.Add(_replaceAllButton);

            _closeButton2 = new Button
            {
                Location = new Point(375, 120),
                Size = new Size(95, 28)
            };
            _closeButton2.Click += (s, e) => this.Hide();
            tab.Controls.Add(_closeButton2);
        }

        private void OnLanguageChanged(object? sender, EventArgs e)
        {
            UpdateTexts();
        }

        private void UpdateTexts()
        {
            this.Text = _languageService.GetString("FindReplace_Title");
            _findTab.Text = _languageService.GetString("FindReplace_FindTab");
            _replaceTab.Text = _languageService.GetString("FindReplace_ReplaceTab");
            
            _findLabel.Text = _languageService.GetString("FindReplace_FindWhat");
            _findLabel2.Text = _languageService.GetString("FindReplace_FindWhat");
            _replaceLabel.Text = _languageService.GetString("FindReplace_ReplaceWith");
            
            _matchCaseCheckBox.Text = _languageService.GetString("FindReplace_MatchCase");
            _matchCaseCheckBox2.Text = _languageService.GetString("FindReplace_MatchCase");
            _wholeWordCheckBox.Text = _languageService.GetString("FindReplace_WholeWord");
            _wholeWordCheckBox2.Text = _languageService.GetString("FindReplace_WholeWord");
            _wrapAroundCheckBox.Text = _languageService.GetString("FindReplace_WrapAround");
            
            _directionGroup.Text = _languageService.GetString("FindReplace_Direction");
            _upRadioButton.Text = _languageService.GetString("FindReplace_Up");
            _downRadioButton.Text = _languageService.GetString("FindReplace_Down");
            
            _findNextButton.Text = _languageService.GetString("FindReplace_FindNext");
            _findNextButton2.Text = _languageService.GetString("FindReplace_FindNext");
            _findPrevButton.Text = _languageService.GetString("FindReplace_FindPrev");
            _replaceButton.Text = _languageService.GetString("FindReplace_Replace");
            _replaceAllButton.Text = _languageService.GetString("FindReplace_ReplaceAll");
            _closeButton.Text = _languageService.GetString("FindReplace_Close");
            _closeButton2.Text = _languageService.GetString("FindReplace_Close");
        }

        private void OnKeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                this.Hide();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Enter)
            {
                FindNext();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.F3)
            {
                if (e.Shift)
                    FindPrevious();
                else
                    FindNext();
                e.Handled = true;
            }
        }

        public void ShowFind()
        {
            _tabControl.SelectedIndex = 0;
            ShowAndFocus();
        }

        public void ShowReplace()
        {
            _tabControl.SelectedIndex = 1;
            ShowAndFocus();
        }

        private void ShowAndFocus()
        {
            // Pre-fill with selected text
            if (_editor.SelectedText.Length > 0 && !_editor.SelectedText.Contains('\n'))
            {
                _findTextBox.Text = _editor.SelectedText;
            }
            
            this.Show();
            this.BringToFront();
            _findTextBox.Focus();
            _findTextBox.SelectAll();
        }

        private SearchFlags GetSearchFlags()
        {
            SearchFlags flags = SearchFlags.None;
            if (_matchCaseCheckBox.Checked)
                flags |= SearchFlags.MatchCase;
            if (_wholeWordCheckBox.Checked)
                flags |= SearchFlags.WholeWord;
            return flags;
        }

        public void FindNext()
        {
            Find(true);
        }

        public void FindPrevious()
        {
            Find(false);
        }

        private void Find(bool forward)
        {
            string searchText = _findTextBox.Text;
            if (string.IsNullOrEmpty(searchText))
            {
                _statusLabel.Text = _languageService.GetString("FindReplace_EnterText");
                return;
            }

            // Reset search position if search text changed
            if (searchText != _lastSearchText)
            {
                _lastSearchPos = -1;
                _lastSearchText = searchText;
            }

            _editor.SearchFlags = GetSearchFlags();

            int startPos, endPos;
            bool searchForward = forward && _downRadioButton.Checked || !forward && _upRadioButton.Checked;

            if (searchForward)
            {
                startPos = _editor.SelectionEnd;
                endPos = _editor.TextLength;
            }
            else
            {
                startPos = _editor.SelectionStart;
                endPos = 0;
            }

            _editor.TargetStart = startPos;
            _editor.TargetEnd = endPos;

            int pos = _editor.SearchInTarget(searchText);

            // Wrap around if enabled and not found
            if (pos == -1 && _wrapAroundCheckBox.Checked)
            {
                if (searchForward)
                {
                    _editor.TargetStart = 0;
                    _editor.TargetEnd = startPos;
                }
                else
                {
                    _editor.TargetStart = _editor.TextLength;
                    _editor.TargetEnd = startPos;
                }
                pos = _editor.SearchInTarget(searchText);
            }

            if (pos >= 0)
            {
                _editor.SetSelection(_editor.TargetEnd, _editor.TargetStart);
                _editor.ScrollCaret();
                _lastSearchPos = pos;
                _statusLabel.Text = string.Empty;
            }
            else
            {
                _statusLabel.Text = _languageService.GetString("FindReplace_NoMatch");
            }
        }

        private void Replace()
        {
            string searchText = _findTextBox.Text;
            string replaceText = _replaceTextBox.Text;

            if (string.IsNullOrEmpty(searchText))
            {
                _statusLabel.Text = _languageService.GetString("FindReplace_EnterText");
                return;
            }

            // If current selection matches search text, replace it
            if (_editor.SelectedText.Length > 0)
            {
                bool matches;
                if (_matchCaseCheckBox.Checked)
                    matches = _editor.SelectedText == searchText;
                else
                    matches = _editor.SelectedText.Equals(searchText, StringComparison.OrdinalIgnoreCase);

                if (matches)
                {
                    _editor.ReplaceSelection(replaceText);
                }
            }

            // Find next occurrence
            FindNext();
        }

        private void ReplaceAll()
        {
            string searchText = _findTextBox.Text;
            string replaceText = _replaceTextBox.Text;

            if (string.IsNullOrEmpty(searchText))
            {
                _statusLabel.Text = _languageService.GetString("FindReplace_EnterText");
                return;
            }

            _editor.SearchFlags = GetSearchFlags();
            _editor.TargetStart = 0;
            _editor.TargetEnd = _editor.TextLength;

            int count = 0;
            _editor.BeginUndoAction();
            try
            {
                while (_editor.SearchInTarget(searchText) >= 0)
                {
                    _editor.ReplaceTarget(replaceText);
                    _editor.TargetStart = _editor.TargetEnd;
                    _editor.TargetEnd = _editor.TextLength;
                    count++;
                }
            }
            finally
            {
                _editor.EndUndoAction();
            }

            _statusLabel.ForeColor = count > 0 ? Color.Green : Color.Red;
            _statusLabel.Text = count > 0 
                ? string.Format(_languageService.GetString("FindReplace_Replaced"), count)
                : _languageService.GetString("FindReplace_NoMatch");
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                this.Hide();
            }
            base.OnFormClosing(e);
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (this.Visible)
            {
                _statusLabel.ForeColor = Color.Red;
            }
        }
    }
}
