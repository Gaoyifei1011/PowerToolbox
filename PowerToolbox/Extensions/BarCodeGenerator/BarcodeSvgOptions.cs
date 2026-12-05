using System.Drawing;

namespace PowerToolbox.Extensions.BarCodeGenerator
{
    /// <summary>
    /// Options for rendering a barcode as SVG
    /// </summary>
    internal sealed class BarcodeSvgOptions
    {
        /// <summary>
        /// Gets or sets the width of each module in SVG units. Default is 2
        /// </summary>
        internal int ModuleWidth { get; set; } = 2;

        /// <summary>
        /// Gets or sets the height of each module in SVG units. Default is 80
        /// </summary>
        internal int ModuleHeight { get; set; } = 80;

        /// <summary>
        /// Gets or sets the number of quiet zone modules on the left and right sides of the barcode. Default is 10
        /// </summary>
        internal int QuietZoneModules { get; set; } = 10;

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
