using Markdig;
using System.Text.RegularExpressions;

namespace MarkdownEditor.Services
{
    /// <summary>
    /// Service for parsing Markdown to HTML using Markdig
    /// </summary>
    public class MarkdownParser
    {
        private readonly MarkdownPipeline _pipeline;
        private static readonly Regex MermaidBlockRegex = new Regex(
            @"```mermaid\s*\n([\s\S]*?)```",
            RegexOptions.Compiled | RegexOptions.Multiline);

        public MarkdownParser()
        {
            // Configure Markdig pipeline with advanced extensions
            // Syntax highlighting is handled by highlight.js in the browser
            _pipeline = new MarkdownPipelineBuilder()
                .UseAdvancedExtensions()
                .UseEmphasisExtras()
                .UseAutoLinks()
                .UseTaskLists()
                .UseListExtras()
                .UseFootnotes()
                .UseCustomContainers()
                .UseGenericAttributes()
                .UseMathematics()
                .UseAbbreviations()
                .UseFigures()
                .Build();
        }

        /// <summary>
        /// Converts Markdown text to HTML
        /// </summary>
        /// <param name="markdown">The Markdown text to convert</param>
        /// <returns>HTML string</returns>
        public string ConvertToHtml(string markdown)
        {
            if (string.IsNullOrEmpty(markdown))
            {
                return string.Empty;
            }

            try
            {
                // Pre-process: Extract mermaid blocks and replace with placeholders
                var mermaidBlocks = new List<string>();
                string processed = MermaidBlockRegex.Replace(markdown, match =>
                {
                    mermaidBlocks.Add(match.Groups[1].Value.Trim());
                    return $"<!--MERMAID_PLACEHOLDER_{mermaidBlocks.Count - 1}-->";
                });

                // Convert markdown to HTML
                string html = Markdig.Markdown.ToHtml(processed, _pipeline);

                // Post-process: Replace placeholders with mermaid divs
                for (int i = 0; i < mermaidBlocks.Count; i++)
                {
                    html = html.Replace(
                        $"<!--MERMAID_PLACEHOLDER_{i}-->",
                        $"<div class=\"mermaid\">\n{System.Web.HttpUtility.HtmlEncode(mermaidBlocks[i])}\n</div>");
                }

                return html;
            }
            catch (Exception ex)
            {
                return $"<div class='error'><h3>Parse Error</h3><pre>{ex.Message}</pre></div>";
            }
        }
    }
}
