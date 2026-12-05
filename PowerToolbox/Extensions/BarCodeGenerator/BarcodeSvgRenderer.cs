using System;
using System.Globalization;
using System.Text;

namespace PowerToolbox.Extensions.BarCodeGenerator
{
    /// <summary>
    /// Provides methods to render a barcode as an SVG string.
    /// </summary>
    internal static class BarcodeSvgRenderer
    {
        /// <summary>
        /// Renders the barcode as an SVG string with default options
        /// </summary>
        internal static string ToSvg(this Barcode barcode)
        {
            return ToSvg(barcode, new());
        }

        /// <summary>
        /// Renders the barcode as an SVG string with the specified options
        /// </summary>
        internal static string ToSvg(this Barcode barcode, BarcodeSvgOptions options)
        {
            if (barcode is null)
            {
                throw new ArgumentNullException(nameof(barcode));
            }

            if (options is null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            if (options.ModuleWidth < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(options), "ModuleWidth must be greater than or equal to 1.");
            }

            if (options.ModuleHeight < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(options), "ModuleHeight must be greater than or equal to 1.");
            }

            if (options.QuietZoneModules < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(options), "QuietZoneModules must be non-negative.");
            }

            int quietZone = options.QuietZoneModules;
            int moduleWidth = options.ModuleWidth;
            int moduleHeight = options.ModuleHeight;
            long totalWidth = (barcode.Width + (2L * quietZone)) * moduleWidth;
            long totalHeight = (long)barcode.Height * moduleHeight;
            string totalWidthStr = totalWidth.ToString(CultureInfo.InvariantCulture);
            string totalHeightStr = totalHeight.ToString(CultureInfo.InvariantCulture);
            string moduleHeightStr = moduleHeight.ToString(CultureInfo.InvariantCulture);

            StringBuilder stringBuilder = new(capacity: 1024);
            stringBuilder.Append("<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 ");
            stringBuilder.Append(totalWidthStr);
            stringBuilder.Append(' ');
            stringBuilder.Append(totalHeightStr);
            stringBuilder.Append("\">");

            stringBuilder.Append("<rect width=\"");
            stringBuilder.Append(totalWidthStr);
            stringBuilder.Append("\" height=\"");
            stringBuilder.Append(totalHeightStr);
            stringBuilder.Append("\" fill=\"");
            stringBuilder.Append(options.LightColor.ToCssString());
            stringBuilder.Append("\"/>");

            stringBuilder.Append("<path fill=\"");
            stringBuilder.Append(options.DarkColor.ToCssString());
            stringBuilder.Append("\" d=\"");

            for (int row = 0; row < barcode.Height; row++)
            {
                int col = 0;
                while (col < barcode.Width)
                {
                    if (barcode[row, col])
                    {
                        int runStart = col;
                        while (col < barcode.Width && barcode[row, col])
                        {
                            col++;
                        }

                        long x = ((long)runStart + quietZone) * moduleWidth;
                        long y = (long)row * moduleHeight;
                        long width = ((long)col - runStart) * moduleWidth;
                        string xStr = x.ToString(CultureInfo.InvariantCulture);
                        string yStr = y.ToString(CultureInfo.InvariantCulture);
                        string widthStr = width.ToString(CultureInfo.InvariantCulture);

                        stringBuilder.Append('M');
                        stringBuilder.Append(xStr);
                        stringBuilder.Append(' ');
                        stringBuilder.Append(yStr);
                        stringBuilder.Append('h');
                        stringBuilder.Append(widthStr);
                        stringBuilder.Append('v');
                        stringBuilder.Append(moduleHeightStr);
                        stringBuilder.Append('h');
                        stringBuilder.Append((-width).ToString(CultureInfo.InvariantCulture));
                        stringBuilder.Append('z');
                    }
                    else
                    {
                        col++;
                    }
                }
            }

            stringBuilder.Append("\"/></svg>");
            return stringBuilder.ToString();
        }
    }
}
