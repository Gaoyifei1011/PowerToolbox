using System.Drawing;

namespace PowerToolbox.Extensions.BarCodeGenerator
{
    /// <summary>
    /// Options for rendering a QR code as SVG
    /// </summary>
    internal sealed class QRCodeSvgOptions
    {
        /// <summary>
        /// Gets or sets the size of each module in SVG units. Default is 10
        /// </summary>
        internal int ModuleSize { get; set; } = 10;

        /// <summary>
        /// Gets or sets the number of quiet zone modules around the QR code. Default is 4
        /// </summary>
        internal int QuietZoneModules { get; set; } = 4;

        /// <summary>
        /// Gets or sets the color for dark modules. Default is Color.Black
        /// </summary>
        internal Color DarkColor { get; set; } = Color.Black;

        /// <summary>
        /// Gets or sets the color for light modules. Default is Color.White
        /// </summary>
        internal Color LightColor { get; set; } = Color.White;

        /// <summary>
        /// Gets or sets the image source for a centered logo in the SVG output (for example, a URL or a data URI)
        /// </summary>
        /// <remarks>Logo rendering is only supported by the SVG renderer</remarks>
        internal string LogoImageHref { get; set; }

        /// <summary>
        /// Gets or sets the logo size as a percentage of the smallest SVG side. Default is 20
        /// </summary>
        /// <remarks>Used only when LogoImageHref is set. Valid values are between 1 and 100</remarks>
        internal int LogoSizePercent { get; set; } = 20;
    }
}
