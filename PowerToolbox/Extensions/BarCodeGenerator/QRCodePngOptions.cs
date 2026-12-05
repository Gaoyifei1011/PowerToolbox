using System.Drawing;

namespace PowerToolbox.Extensions.BarCodeGenerator
{
    /// <summary>
    /// Options for rendering a QR code as PNG
    /// </summary>
    internal sealed class QRCodePngOptions
    {
        /// <summary>
        /// Gets or sets the size of each module in pixels. Default is 10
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
    }
}
