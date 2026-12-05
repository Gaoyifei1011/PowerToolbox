namespace PowerToolbox.Extensions.BarCodeGenerator
{
    internal static class MicroQRFormatInfo
    {
        // BCH(15,5) generator polynomial: x^10 + x^8 + x^5 + x^4 + x^2 + x + 1 = 0x537
        private const int GeneratorPolynomial = 0x537;

        // Final XOR mask for Micro QR format information
        private const int FormatMask = 0x4445;

        // Encode 15-bit format information from symbol number (3 bits) and mask pattern (2 bits)
        // The 5 data bits are: symbol_number[2:0] << 2 | mask_pattern[1:0]
        internal static int GetFormatInfo(int symbolNumber, int maskPattern)
        {
            int dataBits = (symbolNumber << 2) | maskPattern;
            int encoded = ComputeBCH15_5(dataBits);
            return encoded ^ FormatMask;
        }

        private static int ComputeBCH15_5(int data)
        {
            // Place 5 data bits at positions 14..10
            int bits = data << 10;
            int remainder = bits;

            // Polynomial long division
            for (int i = 4; i >= 0; i--)
            {
                if ((remainder & (1 << (i + 10))) is not 0)
                {
                    remainder ^= GeneratorPolynomial << i;
                }
            }

            return bits | remainder;
        }
    }
}
