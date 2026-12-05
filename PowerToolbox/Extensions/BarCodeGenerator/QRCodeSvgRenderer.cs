using System;
using System.Globalization;
using System.Text;

namespace PowerToolbox.Extensions.BarCodeGenerator
{
    /// <summary>
    /// Provides methods to render a QR code as an SVG string
    /// </summary>
    internal static class QRCodeSvgRenderer
    {
        /// <summary>
        /// Renders the QR code as an SVG string with default options
        /// </summary>
        internal static string ToSvg(this QRCode qrCode)
        {
            return ToSvg(qrCode, new());
        }

        /// <summary>
        /// Renders the QR code as an SVG string with the specified options
        /// </summary>
        internal static string ToSvg(this QRCode qrCode, QRCodeSvgOptions options)
        {
            if (qrCode is null)
            {
                throw new ArgumentNullException(nameof(qrCode));
            }

            if (options is null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            int moduleSize = options.ModuleSize;
            if (moduleSize <= 0)
            {
                throw new ArgumentOutOfRangeException("options.ModuleSize", options.ModuleSize, "ModuleSize must be greater than 0.");
            }

            int quietZone = options.QuietZoneModules;
            if (quietZone < 0)
            {
                throw new ArgumentOutOfRangeException("options.QuietZoneModules", options.QuietZoneModules, "QuietZoneModules must be greater than or equal to 0.");
            }

            long totalWidth = (qrCode.Width + (2L * quietZone)) * moduleSize;
            long totalHeight = (qrCode.Height + (2L * quietZone)) * moduleSize;
            string totalWidthStr = totalWidth.ToString(CultureInfo.InvariantCulture);
            string totalHeightStr = totalHeight.ToString(CultureInfo.InvariantCulture);
            string moduleSizeStr = moduleSize.ToString(CultureInfo.InvariantCulture);

            StringBuilder stringBuilder = new(capacity: 1024);

            // SVG header
            stringBuilder.Append("<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 ");
            stringBuilder.Append(totalWidthStr);
            stringBuilder.Append(' ');
            stringBuilder.Append(totalHeightStr);
            stringBuilder.Append("\">");

            // Background
            stringBuilder.Append("<rect width=\"");
            stringBuilder.Append(totalWidthStr);
            stringBuilder.Append("\" height=\"");
            stringBuilder.Append(totalHeightStr);
            stringBuilder.Append("\" fill=\"");
            stringBuilder.Append(options.LightColor.ToCssString());
            stringBuilder.Append("\"/>");

            // Dark modules as a single path
            stringBuilder.Append("<path fill=\"");
            stringBuilder.Append(options.DarkColor.ToCssString());
            stringBuilder.Append("\" d=\"");

            for (int row = 0; row < qrCode.Height; row++)
            {
                int col = 0;
                while (col < qrCode.Width)
                {
                    if (qrCode[row, col])
                    {
                        // Find the run of consecutive dark modules in this row
                        int runStart = col;
                        while (col < qrCode.Width && qrCode[row, col])
                        {
                            col++;
                        }

                        long x = ((long)runStart + quietZone) * moduleSize;
                        long y = ((long)row + quietZone) * moduleSize;
                        long width = ((long)col - runStart) * moduleSize;

                        stringBuilder.Append('M');
                        stringBuilder.Append(x.ToString(CultureInfo.InvariantCulture));
                        stringBuilder.Append(' ');
                        stringBuilder.Append(y.ToString(CultureInfo.InvariantCulture));
                        stringBuilder.Append('h');
                        stringBuilder.Append(width.ToString(CultureInfo.InvariantCulture));
                        stringBuilder.Append('v');
                        stringBuilder.Append(moduleSizeStr);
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

            stringBuilder.Append("\"/>");

            if (!string.IsNullOrEmpty(options.LogoImageHref))
            {
                if (options.LogoSizePercent is < 1 or > 100)
                    throw new ArgumentOutOfRangeException("options.LogoSizePercent", options.LogoSizePercent, "LogoSizePercent must be between 1 and 100.");

                long logoSize = Math.Max(1L, (Math.Min(totalWidth, totalHeight) * options.LogoSizePercent) / 100L);
                long logoX = (totalWidth - logoSize) / 2L;
                long logoY = (totalHeight - logoSize) / 2L;

                stringBuilder.Append("<image href=\"");
                AppendXmlAttributeEscaped(stringBuilder, options.LogoImageHref);
                stringBuilder.Append("\" x=\"");
                stringBuilder.Append(logoX.ToString(CultureInfo.InvariantCulture));
                stringBuilder.Append("\" y=\"");
                stringBuilder.Append(logoY.ToString(CultureInfo.InvariantCulture));
                stringBuilder.Append("\" width=\"");
                stringBuilder.Append(logoSize.ToString(CultureInfo.InvariantCulture));
                stringBuilder.Append("\" height=\"");
                stringBuilder.Append(logoSize.ToString(CultureInfo.InvariantCulture));
                stringBuilder.Append("\" preserveAspectRatio=\"xMidYMid meet\"/>");
            }

            stringBuilder.Append("</svg>");
            return stringBuilder.ToString();
        }

        private static void AppendXmlAttributeEscaped(StringBuilder stringBuilder, string value)
        {
            foreach (char ch in value)
            {
                switch (ch)
                {
                    case '<':
                        stringBuilder.Append("&lt;");
                        break;

                    case '>':
                        stringBuilder.Append("&gt;");
                        break;

                    case '&':
                        stringBuilder.Append("&amp;");
                        break;

                    case '"':
                        stringBuilder.Append("&quot;");
                        break;

                    case '\'':
                        stringBuilder.Append("&apos;");
                        break;

                    default:
                        stringBuilder.Append(ch);
                        break;
                }
            }
        }
    }
}
