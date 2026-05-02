using System.Drawing;
using System.Drawing.Drawing2D;

namespace MarkdownEditor.Resources
{
    /// <summary>
    /// Generates application icon programmatically
    /// </summary>
    public static class IconGenerator
    {
        private static Icon? _cachedIcon;

        /// <summary>
        /// Gets the application icon, creating it if necessary
        /// </summary>
        public static Icon GetAppIcon()
        {
            if (_cachedIcon != null)
                return _cachedIcon;

            _cachedIcon = CreateIcon(32);
            return _cachedIcon;
        }

        /// <summary>
        /// Creates an icon with the specified size
        /// </summary>
        public static Icon CreateIcon(int size)
        {
            using var bitmap = new Bitmap(size, size);
            using var g = Graphics.FromImage(bitmap);
            
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            
            // Background - rounded rectangle with blue gradient
            using var bgBrush = new LinearGradientBrush(
                new Rectangle(0, 0, size, size),
                Color.FromArgb(66, 133, 244),  // Google Blue
                Color.FromArgb(25, 103, 210),  // Darker blue
                LinearGradientMode.ForwardDiagonal);
            
            using var path = new GraphicsPath();
            int radius = size / 5;
            path.AddArc(0, 0, radius * 2, radius * 2, 180, 90);
            path.AddArc(size - radius * 2, 0, radius * 2, radius * 2, 270, 90);
            path.AddArc(size - radius * 2, size - radius * 2, radius * 2, radius * 2, 0, 90);
            path.AddArc(0, size - radius * 2, radius * 2, radius * 2, 90, 90);
            path.CloseFigure();
            
            g.FillPath(bgBrush, path);
            
            // Draw "M" for Markdown
            float fontSize = size * 0.6f;
            using var font = new Font("Segoe UI", fontSize, FontStyle.Bold, GraphicsUnit.Pixel);
            using var textBrush = new SolidBrush(Color.White);
            
            var textSize = g.MeasureString("M", font);
            float x = (size - textSize.Width) / 2;
            float y = (size - textSize.Height) / 2;
            
            g.DrawString("M", font, textBrush, x, y);
            
            // Draw down arrow (markdown symbol)
            float penWidth = Math.Max(1.5f, size / 16f);
            using var arrowPen = new Pen(Color.White, penWidth);
            int arrowX = size - size / 4;
            int arrowY = size - size / 4;
            int arrowSize = size / 8;
            g.DrawLine(arrowPen, arrowX, arrowY - arrowSize, arrowX, arrowY + arrowSize / 2);
            g.DrawLine(arrowPen, arrowX - arrowSize / 2, arrowY, arrowX, arrowY + arrowSize / 2);
            g.DrawLine(arrowPen, arrowX + arrowSize / 2, arrowY, arrowX, arrowY + arrowSize / 2);
            
            return Icon.FromHandle(bitmap.GetHicon());
        }

        /// <summary>
        /// Saves the icon to a file (for embedding in the executable)
        /// </summary>
        public static void SaveIconToFile(string filePath)
        {
            // Create multiple sizes for the ICO file
            int[] sizes = { 16, 32, 48, 256 };
            
            using var fs = new FileStream(filePath, FileMode.Create);
            using var bw = new BinaryWriter(fs);
            
            // ICO header
            bw.Write((short)0);      // Reserved
            bw.Write((short)1);      // Type: 1 = ICO
            bw.Write((short)sizes.Length);  // Number of images
            
            // Calculate offsets
            int headerSize = 6 + (sizes.Length * 16);  // 6 bytes header + 16 bytes per image entry
            var imageData = new List<byte[]>();
            
            foreach (int size in sizes)
            {
                using var icon = CreateIcon(size);
                using var ms = new MemoryStream();
                
                // Convert icon to PNG for better quality
                using var bitmap = new Bitmap(size, size);
                using var g = Graphics.FromImage(bitmap);
                g.DrawIcon(icon, new Rectangle(0, 0, size, size));
                bitmap.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                
                imageData.Add(ms.ToArray());
            }
            
            // Write image directory entries
            int offset = headerSize;
            for (int i = 0; i < sizes.Length; i++)
            {
                int size = sizes[i];
                byte[] data = imageData[i];
                
                bw.Write((byte)(size == 256 ? 0 : size));  // Width (0 = 256)
                bw.Write((byte)(size == 256 ? 0 : size));  // Height (0 = 256)
                bw.Write((byte)0);       // Color palette
                bw.Write((byte)0);       // Reserved
                bw.Write((short)1);      // Color planes
                bw.Write((short)32);     // Bits per pixel
                bw.Write(data.Length);   // Image size
                bw.Write(offset);        // Offset to image data
                
                offset += data.Length;
            }
            
            // Write image data
            foreach (var data in imageData)
            {
                bw.Write(data);
            }
        }
    }
}
