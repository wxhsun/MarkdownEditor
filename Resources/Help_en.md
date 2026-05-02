# Markdown Editor User Guide

Welcome to Markdown Editor! This guide will help you get started with the application.

## Features

- **Real-time Preview**: See your Markdown rendered as you type
- **Syntax Highlighting**: Code blocks with syntax highlighting
- **Mermaid Diagrams**: Create flowcharts and diagrams
- **Theme Support**: Light and dark themes
- **Bilingual**: English and Chinese interface

## Getting Started

### Creating a New File

1. Click **File → New** or press `Ctrl+N`
2. Start typing your Markdown content
3. The preview panel on the right updates in real-time

### Opening a File

- Click **File → Open** or press `Ctrl+O`
- Drag and drop a `.md` file into the editor
- Double-click a `.md` file in Windows Explorer

### Saving a File

- Click **File → Save** or press `Ctrl+S`
- Click **File → Save As** or press `Ctrl+Shift+S` to save with a new name

## Markdown Syntax

### Headers

```markdown
# Heading 1
## Heading 2
### Heading 3
```

### Text Formatting

```markdown
**Bold text**
*Italic text*
~~Strikethrough~~
`Inline code`
```

### Lists

```markdown
- Unordered item 1
- Unordered item 2

1. Ordered item 1
2. Ordered item 2
```

### Links and Images

```markdown
[Link text](https://example.com)
![Image alt text](image.png)
```

### Code Blocks

Use triple backticks with language name for syntax highlighting:

```csharp
public class HelloWorld
{
    public static void Main(string[] args)
    {
        Console.WriteLine("Hello, World!");
    }
}
```

```javascript
function greet(name) {
    console.log(`Hello, ${name}!`);
}
```

### Tables

```markdown
| Column 1 | Column 2 | Column 3 |
|----------|----------|----------|
| Cell 1   | Cell 2   | Cell 3   |
| Cell 4   | Cell 5   | Cell 6   |
```

Result:

| Column 1 | Column 2 | Column 3 |
|----------|----------|----------|
| Cell 1   | Cell 2   | Cell 3   |
| Cell 4   | Cell 5   | Cell 6   |

## Mermaid Diagrams

This editor supports Mermaid diagrams. Use code blocks with `mermaid` language:

### Flowchart

```mermaid
flowchart TD
    A[Start] --> B{Is it working?}
    B -->|Yes| C[Great!]
    B -->|No| D[Debug]
    D --> B
    C --> E[End]
```

### Sequence Diagram

```mermaid
sequenceDiagram
    participant User
    participant Editor
    participant Preview
    User->>Editor: Type Markdown
    Editor->>Preview: Update content
    Preview-->>User: Show rendered HTML
```

### Pie Chart

```mermaid
pie title Project Time Distribution
    "Coding" : 45
    "Testing" : 25
    "Documentation" : 15
    "Meetings" : 15
```

## Keyboard Shortcuts

| Shortcut | Action |
|----------|--------|
| `Ctrl+N` | New file |
| `Ctrl+O` | Open file |
| `Ctrl+S` | Save file |
| `Ctrl+Shift+S` | Save as |
| `Ctrl+Z` | Undo |
| `Ctrl+Y` | Redo |
| `Ctrl+A` | Select all |
| `Ctrl+C` | Copy |
| `Ctrl+V` | Paste |
| `Ctrl+X` | Cut |
| `Ctrl++` | Zoom in preview |
| `Ctrl+-` | Zoom out preview |
| `Ctrl+0` | Reset zoom |
| `Double Ctrl` | Toggle sync scroll |

## View Options

### Sync Scroll

When enabled, scrolling in the editor will automatically scroll the preview to the corresponding position, and vice versa.

- Toggle via **View → Sync Scroll**
- Or double-press `Ctrl` key

### Themes

Switch between light and dark themes:
- **View → Theme → Light**
- **View → Theme → Dark**

### Language

Switch interface language:
- **View → Language → English**
- **View → Language → 中文**

## System Tray

- Closing the window minimizes to system tray
- Click the tray icon to restore the window
- Right-click the tray icon for options

## Tips

1. Use the toolbar buttons for quick formatting
2. Recent files are saved for quick access
3. Window size and position are remembered
4. Drag and drop files directly into the editor

---

*Markdown Editor v1.0 - Built with .NET 8.0*
