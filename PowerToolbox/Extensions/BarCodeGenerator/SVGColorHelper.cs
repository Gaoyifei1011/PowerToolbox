using System.Globalization;
using System.Drawing;

namespace PowerToolbox.Extensions.BarCodeGenerator
{
    internal static class SVGColorHelper
    {
        internal static string ToCssString(this Color color)
        {
            if (color.A is byte.MaxValue)
            {
                return $"#{color.R:x2}{color.G:x2}{color.B:x2}";
            }

            string alpha = (color.A / 255d).ToString("0.###", CultureInfo.InvariantCulture);
            return $"rgba({color.R},{color.G},{color.B},{alpha})";
        }
    }
}
