using System;
using System.Collections.Generic;

namespace MarkdownEditor.Services
{
    /// <summary>
    /// Supported languages
    /// </summary>
    public enum Language
    {
        English,
        Chinese
    }

    /// <summary>
    /// Service for managing application language/localization
    /// </summary>
    public class LanguageService
    {
        private Language _currentLanguage = Language.English;
        
        public event EventHandler? LanguageChanged;

        public Language CurrentLanguage
        {
            get => _currentLanguage;
            set
            {
                if (_currentLanguage != value)
                {
                    _currentLanguage = value;
                    LanguageChanged?.Invoke(this, EventArgs.Empty);
                }
            }
        }

        // Menu strings
        private static readonly Dictionary<string, Dictionary<Language, string>> Translations = new()
        {
            // File menu
            { "Menu_File", new() { [Language.English] = "&File", [Language.Chinese] = "文件(&F)" } },
            { "Menu_New", new() { [Language.English] = "&New", [Language.Chinese] = "新建(&N)" } },
            { "Menu_Open", new() { [Language.English] = "&Open...", [Language.Chinese] = "打开(&O)..." } },
            { "Menu_Save", new() { [Language.English] = "&Save", [Language.Chinese] = "保存(&S)" } },
            { "Menu_SaveAs", new() { [Language.English] = "Save &As...", [Language.Chinese] = "另存为(&A)..." } },
            { "Menu_RecentFiles", new() { [Language.English] = "Recent &Files", [Language.Chinese] = "最近文件(&F)" } },
            { "Menu_ClearRecent", new() { [Language.English] = "Clear Recent &Files", [Language.Chinese] = "清除最近文件(&F)" } },
            { "Menu_Exit", new() { [Language.English] = "E&xit", [Language.Chinese] = "退出(&X)" } },
            
            // Edit menu
            { "Menu_Edit", new() { [Language.English] = "&Edit", [Language.Chinese] = "编辑(&E)" } },
            { "Menu_Undo", new() { [Language.English] = "&Undo", [Language.Chinese] = "撤销(&U)" } },
            { "Menu_Redo", new() { [Language.English] = "&Redo", [Language.Chinese] = "重做(&R)" } },
            { "Menu_Cut", new() { [Language.English] = "Cu&t", [Language.Chinese] = "剪切(&T)" } },
            { "Menu_Copy", new() { [Language.English] = "&Copy", [Language.Chinese] = "复制(&C)" } },
            { "Menu_Paste", new() { [Language.English] = "&Paste", [Language.Chinese] = "粘贴(&P)" } },
            { "Menu_SelectAll", new() { [Language.English] = "Select &All", [Language.Chinese] = "全选(&A)" } },
            { "Menu_Find", new() { [Language.English] = "&Find...", [Language.Chinese] = "查找(&F)..." } },
            { "Menu_Replace", new() { [Language.English] = "R&eplace...", [Language.Chinese] = "替换(&E)..." } },
            
            // Recent menu
            { "Menu_Recent", new() { [Language.English] = "&Recent", [Language.Chinese] = "最近(&R)" } },
            
            // View menu
            { "Menu_View", new() { [Language.English] = "&View", [Language.Chinese] = "视图(&V)" } },
            { "Menu_ZoomIn", new() { [Language.English] = "Zoom &In", [Language.Chinese] = "放大(&I)" } },
            { "Menu_ZoomOut", new() { [Language.English] = "Zoom &Out", [Language.Chinese] = "缩小(&O)" } },
            { "Menu_ResetZoom", new() { [Language.English] = "&Reset Zoom", [Language.Chinese] = "重置缩放(&R)" } },
            { "Menu_Theme", new() { [Language.English] = "&Theme", [Language.Chinese] = "主题(&T)" } },
            { "Menu_Light", new() { [Language.English] = "&Light", [Language.Chinese] = "浅色(&L)" } },
            { "Menu_Dark", new() { [Language.English] = "&Dark", [Language.Chinese] = "深色(&D)" } },
            { "Menu_Language", new() { [Language.English] = "语言(&L)", [Language.Chinese] = "&Language" } },
            { "Menu_English", new() { [Language.English] = "&English", [Language.Chinese] = "&English" } },
            { "Menu_Chinese", new() { [Language.English] = "中文(&C)", [Language.Chinese] = "中文(&C)" } },
            { "Menu_SyncScroll", new() { [Language.English] = "Sync &Scroll", [Language.Chinese] = "同步滚动(&S)" } },
            { "Menu_WordWrap", new() { [Language.English] = "&Word Wrap", [Language.Chinese] = "自动换行(&W)" } },
            { "Menu_AutoSave", new() { [Language.English] = "&Auto Save", [Language.Chinese] = "自动保存(&A)" } },
            { "Menu_EditorOnly", new() { [Language.English] = "&Editor Only", [Language.Chinese] = "仅编辑器(&E)" } },
            { "Menu_PreviewOnly", new() { [Language.English] = "&Preview Only", [Language.Chinese] = "仅预览(&P)" } },
            { "Menu_SplitView", new() { [Language.English] = "Split &View", [Language.Chinese] = "分栏视图(&V)" } },
            
            // Help menu
            { "Menu_Help", new() { [Language.English] = "&Help", [Language.Chinese] = "帮助(&H)" } },
            { "Menu_HelpDoc", new() { [Language.English] = "&Documentation", [Language.Chinese] = "帮助文档(&D)" } },
            { "Menu_ExportHtml", new() { [Language.English] = "Export to &HTML...", [Language.Chinese] = "导出为 HTML(&H)..." } },
            { "Menu_ExportPdf", new() { [Language.English] = "Export to &PDF...", [Language.Chinese] = "导出为 PDF(&P)..." } },
            { "Menu_About", new() { [Language.English] = "&About", [Language.Chinese] = "关于(&A)" } },
            
            // Toolbar
            { "Toolbar_New", new() { [Language.English] = "New", [Language.Chinese] = "新建" } },
            { "Toolbar_Open", new() { [Language.English] = "Open", [Language.Chinese] = "打开" } },
            { "Toolbar_Save", new() { [Language.English] = "Save", [Language.Chinese] = "保存" } },
            { "Toolbar_SaveAs", new() { [Language.English] = "Save As", [Language.Chinese] = "另存为" } },
            { "Toolbar_Undo", new() { [Language.English] = "Undo", [Language.Chinese] = "撤销" } },
            { "Toolbar_Redo", new() { [Language.English] = "Redo", [Language.Chinese] = "重做" } },
            { "Toolbar_Bold", new() { [Language.English] = "Bold", [Language.Chinese] = "粗体" } },
            { "Toolbar_Italic", new() { [Language.English] = "Italic", [Language.Chinese] = "斜体" } },
            { "Toolbar_Code", new() { [Language.English] = "Code", [Language.Chinese] = "代码" } },
            { "Toolbar_Link", new() { [Language.English] = "Link", [Language.Chinese] = "链接" } },
            { "Toolbar_Image", new() { [Language.English] = "Image", [Language.Chinese] = "图片" } },
            { "Toolbar_List", new() { [Language.English] = "List", [Language.Chinese] = "列表" } },
            { "Toolbar_Header", new() { [Language.English] = "Header", [Language.Chinese] = "标题" } },
            
            // Tooltips
            { "Tooltip_New", new() { [Language.English] = "New (Ctrl+N)", [Language.Chinese] = "新建 (Ctrl+N)" } },
            { "Tooltip_Open", new() { [Language.English] = "Open (Ctrl+O)", [Language.Chinese] = "打开 (Ctrl+O)" } },
            { "Tooltip_Save", new() { [Language.English] = "Save (Ctrl+S)", [Language.Chinese] = "保存 (Ctrl+S)" } },
            { "Tooltip_SaveAs", new() { [Language.English] = "Save As (Ctrl+Shift+S)", [Language.Chinese] = "另存为 (Ctrl+Shift+S)" } },
            { "Tooltip_Undo", new() { [Language.English] = "Undo (Ctrl+Z)", [Language.Chinese] = "撤销 (Ctrl+Z)" } },
            { "Tooltip_Redo", new() { [Language.English] = "Redo (Ctrl+Y)", [Language.Chinese] = "重做 (Ctrl+Y)" } },
            { "Tooltip_Bold", new() { [Language.English] = "Bold (Ctrl+B)", [Language.Chinese] = "粗体 (Ctrl+B)" } },
            { "Tooltip_Italic", new() { [Language.English] = "Italic (Ctrl+I)", [Language.Chinese] = "斜体 (Ctrl+I)" } },
            { "Tooltip_Code", new() { [Language.English] = "Inline Code", [Language.Chinese] = "行内代码" } },
            { "Tooltip_Link", new() { [Language.English] = "Insert Link", [Language.Chinese] = "插入链接" } },
            { "Tooltip_Image", new() { [Language.English] = "Insert Image", [Language.Chinese] = "插入图片" } },
            { "Tooltip_List", new() { [Language.English] = "Insert List", [Language.Chinese] = "插入列表" } },
            { "Tooltip_Header", new() { [Language.English] = "Insert Header", [Language.Chinese] = "插入标题" } },
            
            // Status bar
            { "Status_Ready", new() { [Language.English] = "Ready", [Language.Chinese] = "就绪" } },
            { "Status_PreviewUpdated", new() { [Language.English] = "Preview updated", [Language.Chinese] = "预览已更新" } },
            { "Status_NewFile", new() { [Language.English] = "New file created", [Language.Chinese] = "已创建新文件" } },
            { "Status_AutoSaveOn", new() { [Language.English] = "Auto-save enabled", [Language.Chinese] = "自动保存已开启" } },
            { "Status_AutoSaveOff", new() { [Language.English] = "Auto-save disabled", [Language.Chinese] = "自动保存已关闭" } },
            { "Status_AutoSaved", new() { [Language.English] = "Auto-saved", [Language.Chinese] = "已自动保存" } },
            { "Status_File", new() { [Language.English] = "File:", [Language.Chinese] = "文件：" } },
            { "Status_Line", new() { [Language.English] = "Line:", [Language.Chinese] = "行：" } },
            { "Status_Col", new() { [Language.English] = "Col:", [Language.Chinese] = "列：" } },
            
            // Dialogs
            { "Dialog_OpenTitle", new() { [Language.English] = "Open Markdown File", [Language.Chinese] = "打开 Markdown 文件" } },
            { "Dialog_SaveTitle", new() { [Language.English] = "Save Markdown File", [Language.Chinese] = "保存 Markdown 文件" } },
            { "Dialog_ExportHtmlTitle", new() { [Language.English] = "Export HTML", [Language.Chinese] = "导出 HTML" } },
            { "Dialog_ExportPdfTitle", new() { [Language.English] = "Export PDF", [Language.Chinese] = "导出 PDF" } },
            { "Dialog_FilterMd", new() { [Language.English] = "Markdown Files (*.md;*.markdown;*.mdown)", [Language.Chinese] = "Markdown 文件 (*.md;*.markdown;*.mdown)" } },
            { "Dialog_FilterAll", new() { [Language.English] = "All Files (*.*)", [Language.Chinese] = "所有文件 (*.*)" } },
            
            // Messages
            { "Msg_Saved", new() { [Language.English] = "Saved:", [Language.Chinese] = "已保存：" } },
            { "Msg_Opened", new() { [Language.English] = "Opened:", [Language.Chinese] = "已打开：" } },
            { "Msg_Error", new() { [Language.English] = "Error", [Language.Chinese] = "错误" } },
            { "Msg_Theme", new() { [Language.English] = "Theme:", [Language.Chinese] = "主题：" } },
            { "Msg_ExportedHtml", new() { [Language.English] = "Exported HTML:", [Language.Chinese] = "已导出 HTML：" } },
            { "Msg_ExportedPdf", new() { [Language.English] = "PDF export initiated", [Language.Chinese] = "PDF 导出已启动" } },
            { "Msg_PreviewNotReady", new() { [Language.English] = "Preview is not ready yet. Please wait and try again.", [Language.Chinese] = "预览尚未就绪，请稍后重试。" } },
            
            // About
            { "About_Title", new() { [Language.English] = "About Markdown Editor", [Language.Chinese] = "关于 Markdown 编辑器" } },
            { "About_Text", new() { [Language.English] = "Markdown Editor v1.0\n\nA simple Markdown editor with real-time preview.\nBuilt with .NET 8.0 and Markdig.", [Language.Chinese] = "Markdown 编辑器 v1.0\n\n一个简单的 Markdown 编辑器，支持实时预览。\n基于 .NET 8.0 和 Markdig 构建。" } },
            
            // Title
            { "Title_AppName", new() { [Language.English] = "Markdown Editor", [Language.Chinese] = "Markdown 编辑器" } },
            { "Title_Untitled", new() { [Language.English] = "Untitled.md", [Language.Chinese] = "未命名.md" } },
            
            // System tray
            { "Tray_Show", new() { [Language.English] = "Show Window", [Language.Chinese] = "显示窗口" } },
            { "Tray_Exit", new() { [Language.English] = "Exit", [Language.Chinese] = "退出" } },
            { "Tray_Minimized", new() { [Language.English] = "Minimized to tray. Double-click to restore.", [Language.Chinese] = "已最小化到托盘。双击恢复窗口。" } },
            
            // Find/Replace dialog
            { "FindReplace_Title", new() { [Language.English] = "Find and Replace", [Language.Chinese] = "查找和替换" } },
            { "FindReplace_FindTab", new() { [Language.English] = "Find", [Language.Chinese] = "查找" } },
            { "FindReplace_ReplaceTab", new() { [Language.English] = "Replace", [Language.Chinese] = "替换" } },
            { "FindReplace_FindWhat", new() { [Language.English] = "Find what:", [Language.Chinese] = "查找内容:" } },
            { "FindReplace_ReplaceWith", new() { [Language.English] = "Replace with:", [Language.Chinese] = "替换为:" } },
            { "FindReplace_MatchCase", new() { [Language.English] = "Match case", [Language.Chinese] = "区分大小写" } },
            { "FindReplace_WholeWord", new() { [Language.English] = "Whole word", [Language.Chinese] = "全字匹配" } },
            { "FindReplace_WrapAround", new() { [Language.English] = "Wrap around", [Language.Chinese] = "循环查找" } },
            { "FindReplace_Direction", new() { [Language.English] = "Direction", [Language.Chinese] = "方向" } },
            { "FindReplace_Up", new() { [Language.English] = "Up", [Language.Chinese] = "向上" } },
            { "FindReplace_Down", new() { [Language.English] = "Down", [Language.Chinese] = "向下" } },
            { "FindReplace_FindNext", new() { [Language.English] = "Find Next", [Language.Chinese] = "查找下一个" } },
            { "FindReplace_FindPrev", new() { [Language.English] = "Find Prev", [Language.Chinese] = "查找上一个" } },
            { "FindReplace_Replace", new() { [Language.English] = "Replace", [Language.Chinese] = "替换" } },
            { "FindReplace_ReplaceAll", new() { [Language.English] = "Replace All", [Language.Chinese] = "全部替换" } },
            { "FindReplace_Close", new() { [Language.English] = "Close", [Language.Chinese] = "关闭" } },
            { "FindReplace_EnterText", new() { [Language.English] = "Please enter search text", [Language.Chinese] = "请输入搜索文本" } },
            { "FindReplace_NoMatch", new() { [Language.English] = "No matches found", [Language.Chinese] = "未找到匹配项" } },
            { "FindReplace_Replaced", new() { [Language.English] = "Replaced {0} occurrence(s)", [Language.Chinese] = "已替换 {0} 处" } },
        };

        /// <summary>
        /// Gets a translated string for the current language
        /// </summary>
        public string GetString(string key)
        {
            if (Translations.TryGetValue(key, out var translations))
            {
                return translations.TryGetValue(_currentLanguage, out var text) ? text : translations[Language.English];
            }
            return key;
        }

        /// <summary>
        /// Gets a translated string with format arguments
        /// </summary>
        public string GetString(string key, params object[] args)
        {
            string format = GetString(key);
            try
            {
                return string.Format(format, args);
            }
            catch
            {
                return format;
            }
        }
    }
}
