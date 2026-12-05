using System;
using System.Collections.Generic;

namespace PowerToolbox.Extensions.BarCodeGenerator
{
    internal static class BarcodeEncoderHelper
    {
        internal static Barcode CreateBarcode(BarcodeType type, List<bool> modules)
        {
            bool[,] matrix = new bool[1, modules.Count];
            for (int col = 0; col < modules.Count; col++)
            {
                matrix[0, col] = modules[col];
            }

            return new(matrix, type);
        }

        internal static void AppendModules(List<bool> modules, bool isDark, int width)
        {
            if (width < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(width), "width must be greater than or equal to 1.");
            }

            for (int i = 0; i < width; i++)
            {
                modules.Add(isDark);
            }
        }
    }
}
