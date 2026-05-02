using System.Reflection;
using System.Windows.Forms;
using Microsoft.Web.WebView2.WinForms;
using Microsoft.Web.WebView2.Core;
using MarkdownEditor.Services;

namespace MarkdownEditor.Controls
{
    /// <summary>
    /// Preview panel for rendering Markdown to HTML using WebView2
    /// </summary>
    public class PreviewPanel : UserControl
    {
        private WebView2 _webView = null!;
        private MarkdownParser _parser = null!;
        private string _currentTheme = "light";
        private int _zoomLevel = 100;
        private bool _isWebViewReady = false;
        private bool _isPageLoaded = false;
        private string _pendingContent = string.Empty;
        private static string? _mermaidJsPath = null;
        private string _documentTitle = "Preview";
        private bool _isSyncingScroll = false;
        
        // Cached CSS strings for themes
        private static readonly Lazy<string> _lightCss = new(() => GenerateCssForTheme("light"));
        private static readonly Lazy<string> _darkCss = new(() => GenerateCssForTheme("dark"));

        public event EventHandler? PreviewUpdated;
        public event EventHandler<ScrollEventArgs>? ScrollChanged;
        public event EventHandler<KeyEventArgs>? ShortcutKeyPressed;
        public event EventHandler? PreviewClicked;
        
        public class ScrollEventArgs : EventArgs
        {
            public double ScrollRatio { get; }
            public ScrollEventArgs(double ratio) => ScrollRatio = ratio;
        }

        public string CurrentTheme
        {
            get => _currentTheme;
        }

        /// <summary>
        /// Whether the WebView2 control is fully initialized and ready
        /// </summary>
        public bool IsWebViewReady => _isWebViewReady && _isPageLoaded && _webView.CoreWebView2 != null;

        public int ZoomLevel
        {
            get => _zoomLevel;
            set
            {
                _zoomLevel = Math.Max(50, Math.Min(200, value));
                ApplyZoom();
            }
        }

        public PreviewPanel()
        {
            _parser = new MarkdownParser();
            InitializeComponents();
        }

        private async void InitializeComponents()
        {
            _webView = new WebView2
            {
                Dock = DockStyle.Fill
            };

            this.Controls.Add(_webView);
            
            try
            {
                await _webView.EnsureCoreWebView2Async(null);
                _isWebViewReady = true;
                
                // Setup virtual host mapping for local resources
                string tempDir = GetResourceDirectory();
                _webView.CoreWebView2.SetVirtualHostNameToFolderMapping(
                    "local.resources",
                    tempDir,
                    CoreWebView2HostResourceAccessKind.Allow);
                
                // Handle navigation completed to know when page is ready
                _webView.NavigationCompleted += OnNavigationCompleted;
                
                // Handle navigation starting to intercept external links
                _webView.CoreWebView2.NavigationStarting += OnNavigationStarting;
                
                // Handle web messages from JavaScript
                _webView.CoreWebView2.WebMessageReceived += OnWebMessageReceived;
                
                // Keyboard shortcuts are handled via JavaScript postMessage
                // See the keydown event listener in the template HTML
                
                // Load the initial template page
                LoadTemplatePage();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"WebView2 initialization failed: {ex.Message}\nPlease install WebView2 Runtime.",
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnNavigationStarting(object? sender, CoreWebView2NavigationStartingEventArgs e)
        {
            // Allow data: URLs (our template page uses NavigateToString which creates a data: URL)
            // and local.resources (our virtual host)
            if (e.Uri.StartsWith("data:") || e.Uri.StartsWith("https://local.resources/"))
            {
                return;
            }
            
            // For external URLs, cancel navigation and open in default browser
            if (e.Uri.StartsWith("http://") || e.Uri.StartsWith("https://"))
            {
                e.Cancel = true;
                try
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = e.Uri,
                        UseShellExecute = true
                    });
                }
                catch
                {
                    // Ignore errors opening browser
                }
            }
        }

        private void OnNavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e)
        {
            _isPageLoaded = true;
            
            // If there's pending content, render it now
            if (!string.IsNullOrEmpty(_pendingContent))
            {
                UpdateContentViaScript(_pendingContent);
                _pendingContent = string.Empty;
            }
        }

        /// <summary>
        /// Gets the resource directory path, creating it if needed
        /// </summary>
        private static string GetResourceDirectory()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "MarkdownEditor");
            Directory.CreateDirectory(tempDir);
            return tempDir;
        }

        /// <summary>
        /// Extracts Mermaid.js from embedded resource to temp file
        /// </summary>
        private static void ExtractMermaidJs()
        {
            string tempDir = GetResourceDirectory();
            _mermaidJsPath = Path.Combine(tempDir, "mermaid.min.js");
            
            if (File.Exists(_mermaidJsPath))
                return;
            
            var assembly = Assembly.GetExecutingAssembly();
            var resourceName = "MarkdownEditor.Resources.mermaid.min.js";
            
            using (var stream = assembly.GetManifestResourceStream(resourceName))
            {
                if (stream != null)
                {
                    using (var fileStream = File.Create(_mermaidJsPath))
                    {
                        stream.CopyTo(fileStream);
                    }
                }
            }
        }

        private void LoadTemplatePage()
        {
            // Ensure mermaid.js is extracted
            ExtractMermaidJs();
            
            string css = GetCssForTheme(_currentTheme);
            string mermaidTheme = _currentTheme == "dark" ? "dark" : "default";
            string hljsTheme = _currentTheme == "dark" ? "github-dark" : "github";
            
            // Use virtual host URL for local resources
            string mermaidJsUrl = "https://local.resources/mermaid.min.js";
            
            string templateHtml = $@"<!DOCTYPE html>
<html lang='en'>
<head>
    <meta charset='UTF-8'>
    <meta name='viewport' content='width=device-width, initial-scale=1.0'>
    <title>{_documentTitle}</title>
    <link rel='stylesheet' href='https://cdnjs.cloudflare.com/ajax/libs/highlight.js/11.9.0/styles/{hljsTheme}.min.css'>
    <script src='https://cdnjs.cloudflare.com/ajax/libs/highlight.js/11.9.0/highlight.min.js'></script>
    <script src='{mermaidJsUrl}'></script>
    <style id='theme-style'>
        {css}
    </style>
</head>
<body class='{_currentTheme}'>
    <div id='content'></div>
    <script>
        var mermaidTheme = '{mermaidTheme}';
        mermaid.initialize({{
            startOnLoad: false,
            theme: mermaidTheme,
            securityLevel: 'loose'
        }});
        
        function updateContent(html) {{
            document.getElementById('content').innerHTML = html;
            highlightCode();
            renderMermaid();
            addCopyButtons();
            addMermaidCopyButtons();
        }}
        
        function highlightCode() {{
            document.querySelectorAll('pre code').forEach(function(block) {{
                // Skip mermaid blocks
                if (block.parentElement && block.parentElement.classList.contains('mermaid')) return;
                hljs.highlightElement(block);
            }});
        }}
        
        function renderMermaid() {{
            var mermaidDivs = document.querySelectorAll('.mermaid');
            if (mermaidDivs.length > 0) {{
                // Store original code before rendering
                mermaidDivs.forEach(function(div, index) {{
                    if (!div.hasAttribute('data-original-code')) {{
                        div.setAttribute('data-original-code', div.textContent.trim());
                    }}
                    div.removeAttribute('data-processed');
                    div.id = 'mermaid-' + index;
                }});
                mermaid.run({{ nodes: mermaidDivs }});
            }}
        }}
        
        var copyIcon = '<svg xmlns=""http://www.w3.org/2000/svg"" width=""16"" height=""16"" viewBox=""0 0 24 24"" fill=""none"" stroke=""currentColor"" stroke-width=""2"" stroke-linecap=""round"" stroke-linejoin=""round""><rect x=""9"" y=""9"" width=""13"" height=""13"" rx=""2"" ry=""2""></rect><path d=""M5 15H4a2 2 0 0 1-2-2V4a2 2 0 0 1 2-2h9a2 2 0 0 1 2 2v1""></path></svg>';
        var checkIcon = '<svg xmlns=""http://www.w3.org/2000/svg"" width=""16"" height=""16"" viewBox=""0 0 24 24"" fill=""none"" stroke=""#22c55e"" stroke-width=""2"" stroke-linecap=""round"" stroke-linejoin=""round""><polyline points=""20 6 9 17 4 12""></polyline></svg>';
        
        function copyToClipboard(text, btn) {{
            // Try modern API first
            if (navigator.clipboard && navigator.clipboard.writeText) {{
                navigator.clipboard.writeText(text).then(function() {{
                    showCopySuccess(btn);
                }}).catch(function() {{
                    fallbackCopy(text, btn);
                }});
            }} else {{
                fallbackCopy(text, btn);
            }}
        }}
        
        function fallbackCopy(text, btn) {{
            var textarea = document.createElement('textarea');
            textarea.value = text;
            textarea.style.position = 'fixed';
            textarea.style.left = '-9999px';
            textarea.style.top = '0';
            document.body.appendChild(textarea);
            textarea.focus();
            textarea.select();
            try {{
                document.execCommand('copy');
                showCopySuccess(btn);
            }} catch (err) {{
                console.error('Copy failed:', err);
            }}
            document.body.removeChild(textarea);
        }}
        
        function showCopySuccess(btn) {{
            btn.innerHTML = checkIcon;
            btn.title = 'Copied!';
            btn.style.opacity = '1';
            setTimeout(function() {{
                btn.innerHTML = copyIcon;
                btn.title = 'Copy code';
            }}, 2000);
        }}
        
        function addCopyButtons() {{
            document.querySelectorAll('pre').forEach(function(pre) {{
                // Skip if parent is already a wrapper or is mermaid
                if (pre.parentElement && pre.parentElement.classList.contains('code-block-wrapper')) return;
                if (pre.classList.contains('mermaid')) return;
                
                // Create wrapper div for positioning
                var wrapper = document.createElement('div');
                wrapper.className = 'code-block-wrapper';
                pre.parentNode.insertBefore(wrapper, pre);
                wrapper.appendChild(pre);
                
                // Create copy button
                var btn = document.createElement('button');
                btn.className = 'copy-btn';
                btn.innerHTML = copyIcon;
                btn.title = 'Copy code';
                btn.onclick = function(e) {{
                    e.preventDefault();
                    e.stopPropagation();
                    var code = pre.querySelector('code');
                    var text = code ? code.textContent : pre.textContent;
                    copyToClipboard(text, btn);
                }};
                wrapper.appendChild(btn);
            }});
        }}
        
        function addMermaidCopyButtons() {{
            document.querySelectorAll('.mermaid').forEach(function(mermaidDiv) {{
                // Skip if already has a wrapper
                if (mermaidDiv.parentElement && mermaidDiv.parentElement.classList.contains('mermaid-wrapper')) return;
                
                // Create wrapper div for positioning
                var wrapper = document.createElement('div');
                wrapper.className = 'mermaid-wrapper';
                mermaidDiv.parentNode.insertBefore(wrapper, mermaidDiv);
                wrapper.appendChild(mermaidDiv);
                
                // Create copy button
                var btn = document.createElement('button');
                btn.className = 'copy-btn mermaid-copy-btn';
                btn.innerHTML = copyIcon;
                btn.title = 'Copy mermaid code';
                btn.onclick = function(e) {{
                    e.preventDefault();
                    e.stopPropagation();
                    var originalCode = mermaidDiv.getAttribute('data-original-code') || '';
                    copyToClipboard(originalCode, btn);
                }};
                wrapper.appendChild(btn);
            }});
        }}
        
        function setTheme(theme, css) {{
            document.body.className = theme;
            document.getElementById('theme-style').textContent = css;
            mermaidTheme = theme === 'dark' ? 'dark' : 'default';
            mermaid.initialize({{
                startOnLoad: false,
                theme: mermaidTheme,
                securityLevel: 'loose'
            }});
            // Update highlight.js theme
            var hljsTheme = theme === 'dark' ? 'github-dark' : 'github';
            var hljsLink = document.querySelector('link[href*=""highlight.js""]');
            if (hljsLink) {{
                hljsLink.href = 'https://cdnjs.cloudflare.com/ajax/libs/highlight.js/11.9.0/styles/' + hljsTheme + '.min.css';
            }}
            highlightCode();
            renderMermaid();
        }}
        
        function setTitle(title) {{
            document.title = title;
        }}
        
        var isSyncingScroll = false;
        
        function scrollToRatio(ratio) {{
            isSyncingScroll = true;
            var scrollHeight = document.documentElement.scrollHeight - window.innerHeight;
            var targetScroll = ratio * scrollHeight;
            window.scrollTo(0, targetScroll);
            setTimeout(function() {{ isSyncingScroll = false; }}, 50);
        }}
        
        function getScrollRatio() {{
            var scrollHeight = document.documentElement.scrollHeight - window.innerHeight;
            if (scrollHeight <= 0) return 0;
            return window.scrollY / scrollHeight;
        }}
        
        window.addEventListener('scroll', function() {{
            if (isSyncingScroll) return;
            var ratio = getScrollRatio();
            window.chrome.webview.postMessage(JSON.stringify({{ type: 'scroll', ratio: ratio }}));
        }});
        
        // Only forward Ctrl+1/2/3 (panel view switching) to C#
        // Other shortcuts like Ctrl+F remain as browser functionality
        document.addEventListener('keydown', function(e) {{
            var dominated = false;
            var key = e.key;
            
            // Only intercept panel view switching shortcuts
            if (e.ctrlKey && !e.altKey && !e.shiftKey) {{
                switch (key) {{
                    case '1':  // Editor only
                    case '2':  // Preview only
                    case '3':  // Split view
                        dominated = true;
                        break;
                }}
            }}
            
            if (dominated) {{
                e.preventDefault();
                e.stopPropagation();
                window.chrome.webview.postMessage(JSON.stringify({{
                    type: 'shortcut',
                    key: key,
                    ctrl: e.ctrlKey,
                    shift: e.shiftKey,
                    alt: e.altKey
                }}));
            }}
        }}, true);
        
        // Notify C# when preview is clicked (to close menus)
        document.addEventListener('mousedown', function(e) {{
            window.chrome.webview.postMessage(JSON.stringify({{ type: 'click' }}));
        }});
    </script>
</body>
</html>";
            
            _webView.NavigateToString(templateHtml);
        }

        /// <summary>
        /// Updates the preview with the given Markdown content
        /// </summary>
        public void UpdatePreview(string markdown)
        {
            string html = _parser.ConvertToHtml(markdown);
            
            if (_isWebViewReady && _isPageLoaded && _webView.CoreWebView2 != null)
            {
                UpdateContentViaScript(html);
            }
            else
            {
                _pendingContent = html;
            }
            
            PreviewUpdated?.Invoke(this, EventArgs.Empty);
        }

        private async void UpdateContentViaScript(string html)
        {
            try
            {
                // Escape the HTML for JavaScript string
                string escapedHtml = html
                    .Replace("\\", "\\\\")
                    .Replace("'", "\\'")
                    .Replace("\r", "\\r")
                    .Replace("\n", "\\n");
                
                await _webView.CoreWebView2.ExecuteScriptAsync($"updateContent('{escapedHtml}')");
            }
            catch
            {
                // Fallback to full page reload if script fails
                _isPageLoaded = false;
                _pendingContent = html;
                LoadTemplatePage();
            }
        }

        /// <summary>
        /// Sets the theme for the preview
        /// </summary>
        public void SetTheme(string theme)
        {
            _currentTheme = theme;
            
            if (_isWebViewReady && _isPageLoaded && _webView.CoreWebView2 != null)
            {
                string css = GetCssForTheme(theme);
                string escapedCss = css
                    .Replace("\\", "\\\\")
                    .Replace("'", "\\'")
                    .Replace("\r", "\\r")
                    .Replace("\n", "\\n");
                
                try
                {
                    _webView.CoreWebView2.ExecuteScriptAsync($"setTheme('{theme}', '{escapedCss}')");
                }
                catch
                {
                    // Reload page if theme change fails
                    _isPageLoaded = false;
                    LoadTemplatePage();
                }
            }
        }

        private void OnWebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            try
            {
                string message = e.TryGetWebMessageAsString();
                if (string.IsNullOrEmpty(message)) return;
                
                if (message.Contains("\"type\":\"scroll\""))
                {
                    // Parse the JSON message for scroll
                    int ratioStart = message.IndexOf("\"ratio\":") + 8;
                    int ratioEnd = message.IndexOf("}", ratioStart);
                    if (ratioStart > 7 && ratioEnd > ratioStart)
                    {
                        string ratioStr = message.Substring(ratioStart, ratioEnd - ratioStart).Trim();
                        if (double.TryParse(ratioStr, System.Globalization.NumberStyles.Any,
                            System.Globalization.CultureInfo.InvariantCulture, out double ratio))
                        {
                            if (!_isSyncingScroll)
                            {
                                ScrollChanged?.Invoke(this, new ScrollEventArgs(ratio));
                            }
                        }
                    }
                }
                else if (message.Contains("\"type\":\"shortcut\""))
                {
                    // Parse keyboard shortcut message
                    // Format: {"type":"shortcut","key":"n","ctrl":true,"shift":false,"alt":false}
                    string key = ExtractJsonString(message, "key");
                    bool ctrl = message.Contains("\"ctrl\":true");
                    bool shift = message.Contains("\"shift\":true");
                    bool alt = message.Contains("\"alt\":true");
                    
                    if (!string.IsNullOrEmpty(key))
                    {
                        HandleKeyboardShortcut(key, ctrl, shift, alt);
                    }
                }
                else if (message.Contains("\"type\":\"click\""))
                {
                    // Preview was clicked - notify parent to close menus
                    PreviewClicked?.Invoke(this, EventArgs.Empty);
                }
            }
            catch
            {
                // Ignore parse errors
            }
        }
        
        private static string ExtractJsonString(string json, string key)
        {
            string searchKey = $"\"{key}\":\"";
            int start = json.IndexOf(searchKey);
            if (start < 0) return string.Empty;
            start += searchKey.Length;
            int end = json.IndexOf("\"", start);
            if (end < 0) return string.Empty;
            return json.Substring(start, end - start);
        }

        private void HandleKeyboardShortcut(string key, bool ctrl, bool shift, bool alt)
        {
            // Build the key data from JavaScript key info
            Keys keyCode = key.ToUpper() switch
            {
                "N" => Keys.N,
                "O" => Keys.O,
                "S" => Keys.S,
                "F" => Keys.F,
                "H" => Keys.H,
                "1" => Keys.D1,
                "2" => Keys.D2,
                "3" => Keys.D3,
                "0" => Keys.D0,
                "=" => Keys.Oemplus,
                "+" => Keys.Oemplus,
                "-" => Keys.OemMinus,
                "F1" => Keys.F1,
                _ => Keys.None
            };
            
            if (keyCode == Keys.None) return;
            
            Keys keyData = keyCode;
            if (ctrl) keyData |= Keys.Control;
            if (shift) keyData |= Keys.Shift;
            if (alt) keyData |= Keys.Alt;
            
            var args = new KeyEventArgs(keyData);
            ShortcutKeyPressed?.Invoke(this, args);
        }

        /// <summary>
        /// Scrolls the preview to a specific ratio (0-1)
        /// </summary>
        public void ScrollToRatio(double ratio)
        {
            if (!_isWebViewReady || !_isPageLoaded || _webView.CoreWebView2 == null)
                return;
            
            _isSyncingScroll = true;
            try
            {
                _webView.CoreWebView2.ExecuteScriptAsync($"scrollToRatio({ratio.ToString(System.Globalization.CultureInfo.InvariantCulture)})");
            }
            catch
            {
                // Ignore errors
            }
            finally
            {
                // Reset flag after a short delay
                Task.Delay(50).ContinueWith(_ => _isSyncingScroll = false);
            }
        }

        /// <summary>
        /// Sets the document title (used for PDF filename when printing)
        /// </summary>
        public void SetDocumentTitle(string title)
        {
            // Sanitize title for use as filename
            string sanitized = title;
            foreach (char c in Path.GetInvalidFileNameChars())
            {
                sanitized = sanitized.Replace(c, '_');
            }
            _documentTitle = sanitized;
            
            if (_isWebViewReady && _isPageLoaded && _webView.CoreWebView2 != null)
            {
                string escapedTitle = sanitized
                    .Replace("\\", "\\\\")
                    .Replace("'", "\\'");
                
                try
                {
                    _webView.CoreWebView2.ExecuteScriptAsync($"setTitle('{escapedTitle}')");
                }
                catch
                {
                    // Ignore errors
                }
            }
        }

        /// <summary>
        /// Shows the WebView2 print dialog (supports Save as PDF)
        /// </summary>
        public async Task ShowPrintDialogAsync()
        {
            if (_isWebViewReady && _isPageLoaded && _webView.CoreWebView2 != null)
            {
                // Show print dialog - user can choose "Save as PDF" printer
                _webView.CoreWebView2.ShowPrintUI(CoreWebView2PrintDialogKind.Browser);
                await Task.CompletedTask;
            }
        }

        /// <summary>
        /// Zooms in the preview
        /// </summary>
        public void ZoomIn()
        {
            ZoomLevel += 10;
        }

        /// <summary>
        /// Zooms out the preview
        /// </summary>
        public void ZoomOut()
        {
            ZoomLevel -= 10;
        }

        /// <summary>
        /// Resets the zoom level
        /// </summary>
        public void ResetZoom()
        {
            _zoomLevel = 100;
            ApplyZoom();
        }

        /// <summary>
        /// Shows an error message in the preview
        /// </summary>
        public void ShowError(string errorMessage)
        {
            string errorHtml = $"<div class='error'><h3>⚠️ Preview Error</h3><p>{errorMessage}</p></div>";
            
            if (_isWebViewReady && _isPageLoaded && _webView.CoreWebView2 != null)
            {
                UpdateContentViaScript(errorHtml);
            }
        }

        private void ApplyZoom()
        {
            if (_isWebViewReady && _webView.CoreWebView2 != null)
            {
                _webView.ZoomFactor = _zoomLevel / 100.0;
            }
        }

        private string GetCssForTheme(string theme)
        {
            return theme == "dark" ? _darkCss.Value : _lightCss.Value;
        }

        private static string GenerateCssForTheme(string theme)
        {
            string commonCss = @"
                body {
                    font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Oxygen, Ubuntu, Cantarell, sans-serif;
                    line-height: 1.6;
                    padding: 20px;
                    max-width: 900px;
                    margin: 0 auto;
                }
                h1, h2, h3, h4, h5, h6 {
                    margin-top: 1.5em;
                    margin-bottom: 0.5em;
                    font-weight: 600;
                    line-height: 1.25;
                }
                h1 { font-size: 2em; border-bottom: 2px solid #eee; padding-bottom: 0.3em; }
                h2 { font-size: 1.5em; border-bottom: 1px solid #eee; padding-bottom: 0.3em; }
                h3 { font-size: 1.25em; }
                p { margin: 1em 0; }
                a { text-decoration: none; }
                a:hover { text-decoration: underline; }
                code {
                    background-color: #f6f8fa;
                    border-radius: 3px;
                    padding: 0.2em 0.4em;
                    font-family: 'SFMono-Regular', Consolas, 'Liberation Mono', Menlo, monospace;
                    font-size: 0.9em;
                }
                pre {
                    border-radius: 6px;
                    padding: 16px;
                    overflow: auto;
                    font-family: 'SFMono-Regular', Consolas, 'Liberation Mono', Menlo, monospace;
                    font-size: 0.9em;
                    line-height: 1.45;
                }
                pre code {
                    background: none;
                    padding: 0;
                }
                blockquote {
                    border-left: 4px solid #dfe2e5;
                    padding: 0 1em;
                    margin: 1em 0;
                }
                ul, ol { padding-left: 2em; }
                table {
                    border-collapse: collapse;
                    width: 100%;
                    margin: 1em 0;
                }
                table th, table td {
                    border: 1px solid #dfe2e5;
                    padding: 6px 13px;
                }
                table th { font-weight: 600; }
                img { max-width: 100%; height: auto; }
                hr { border: none; border-top: 1px solid #dfe2e5; margin: 2em 0; }
                .mermaid { text-align: center; margin: 1em 0; }
                .mermaid-wrapper {
                    position: relative;
                    display: inline-block;
                    width: 100%;
                }
                .error { background: #fee; padding: 10px; border-radius: 5px; color: #c00; }
                .code-block-wrapper {
                    position: relative;
                }
                .copy-btn {
                    position: absolute;
                    top: 8px;
                    right: 8px;
                    padding: 4px 8px;
                    background: rgba(128, 128, 128, 0.2);
                    border: 1px solid rgba(128, 128, 128, 0.3);
                    border-radius: 4px;
                    cursor: pointer;
                    opacity: 0;
                    transition: opacity 0.2s, background 0.2s;
                    display: flex;
                    align-items: center;
                    justify-content: center;
                }
                .code-block-wrapper:hover .copy-btn,
                .mermaid-wrapper:hover .copy-btn {
                    opacity: 1;
                }
                .copy-btn:hover {
                    background: rgba(128, 128, 128, 0.4);
                }
                .copy-btn svg {
                    color: #666;
                }
            ";

            if (theme == "dark")
            {
                return commonCss + @"
                    body { background-color: #1e1e1e; color: #d4d4d4; }
                    h1, h2, h3, h4, h5, h6 { color: #e0e0e0; }
                    h1 { border-bottom-color: #404040; }
                    h2 { border-bottom-color: #404040; }
                    a { color: #569cd6; }
                    code { background-color: #2d2d2d; color: #d4d4d4; }
                    pre { background-color: #2d2d2d; color: #d4d4d4; }
                    blockquote { border-left-color: #404040; color: #a0a0a0; }
                    table th, table td { border-color: #404040; }
                    table th { background-color: #2d2d2d; }
                    hr { border-top-color: #404040; }
                ";
            }
            else
            {
                return commonCss + @"
                    body { background-color: #ffffff; color: #333333; }
                    h1, h2, h3, h4, h5, h6 { color: #2c3e50; }
                    a { color: #0366d6; }
                    code { background-color: #f6f8fa; color: #24292e; }
                    pre { background-color: #f6f8fa; color: #24292e; }
                    blockquote { border-left-color: #dfe2e5; color: #6a737d; }
                    table th, table td { border-color: #dfe2e5; }
                    table th { background-color: #f6f8fa; }
                    hr { border-top-color: #dfe2e5; }
                ";
            }
        }
    }
}
