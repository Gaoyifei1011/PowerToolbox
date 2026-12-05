using System;
using System.Collections.Generic;

namespace PowerToolbox.Extensions.BarCodeGenerator
{
    internal static class ItfEncoder
    {
        private const int NarrowWidth = 1;
        private const int WideWidth = 3;

        private static readonly int[] StartPattern = [NarrowWidth, NarrowWidth, NarrowWidth, NarrowWidth];
        private static readonly int[] EndPattern = [WideWidth, NarrowWidth, NarrowWidth];

        private static readonly int[][] Patterns =
        [
            [NarrowWidth, NarrowWidth, WideWidth, WideWidth, NarrowWidth], // 0
            [WideWidth, NarrowWidth, NarrowWidth, NarrowWidth, WideWidth], // 1
            [NarrowWidth, WideWidth, NarrowWidth, NarrowWidth, WideWidth], // 2
            [WideWidth, WideWidth, NarrowWidth, NarrowWidth, NarrowWidth], // 3
            [NarrowWidth, NarrowWidth, WideWidth, NarrowWidth, WideWidth], // 4
            [WideWidth, NarrowWidth, WideWidth, NarrowWidth, NarrowWidth], // 5
            [NarrowWidth, WideWidth, WideWidth, NarrowWidth, NarrowWidth], // 6
            [NarrowWidth, NarrowWidth, NarrowWidth, WideWidth, WideWidth], // 7
            [WideWidth, NarrowWidth, NarrowWidth, WideWidth, NarrowWidth], // 8
            [NarrowWidth, WideWidth, NarrowWidth, WideWidth, NarrowWidth], // 9
        ];

        internal static Barcode Encode(string data)
        {
            ValidateData(data);

            List<bool> modules = [with(9 + (data.Length * 9))];
            AppendPattern(modules, StartPattern, startDark: true);

            for (int i = 0; i < data.Length; i += 2)
            {
                int firstDigit = data[i] - '0';
                int secondDigit = data[i + 1] - '0';

                for (int j = 0; j < 5; j++)
                {
                    BarcodeEncoderHelper.AppendModules(modules, isDark: true, Patterns[firstDigit][j]);
                    BarcodeEncoderHelper.AppendModules(modules, isDark: false, Patterns[secondDigit][j]);
                }
            }

            AppendPattern(modules, EndPattern, startDark: true);
            return BarcodeEncoderHelper.CreateBarcode(BarcodeType.Itf, modules);
        }

        private static void ValidateData(string data)
        {
            if ((data.Length & 1) is 1)
            {
                throw new ArgumentException("The data length must be even for ITF.", nameof(data));
            }

            foreach (char character in data)
            {
                if (!IsAsciiDigit(character))
                {
                    throw new ArgumentException($"The character '{character}' is not supported by ITF.", nameof(data));
                }
            }
        }

        private static void AppendPattern(List<bool> modules, int[] pattern, bool startDark)
        {
            bool isDark = startDark;
            foreach (int width in pattern)
            {
                BarcodeEncoderHelper.AppendModules(modules, isDark, width);
                isDark = !isDark;
            }
        }

        private static bool IsAsciiDigit(char c)
        {
            return c >= '0' && c <= '9';
        }
    }
}
