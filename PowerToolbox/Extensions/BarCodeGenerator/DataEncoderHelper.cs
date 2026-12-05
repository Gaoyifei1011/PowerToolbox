using System;
using System.Text;

namespace PowerToolbox.Extensions.BarCodeGenerator
{
    /// <summary>
    /// Shared data encoding methods used by all QR code types
    /// </summary>
    internal static class DataEncoderHelper
    {
        internal static void EncodeNumeric(BitBuffer buffer, string data)
        {
            int i = 0;
            while (i + 2 < data.Length)
            {
                int value = ((data[i] - '0') * 100) + ((data[i + 1] - '0') * 10) + (data[i + 2] - '0');
                buffer.Append(value, 10);
                i += 3;
            }

            if (i + 1 < data.Length)
            {
                int value = ((data[i] - '0') * 10) + (data[i + 1] - '0');
                buffer.Append(value, 7);
            }
            else if (i < data.Length)
            {
                int value = data[i] - '0';
                buffer.Append(value, 4);
            }
        }

        internal static void EncodeAlphanumeric(BitBuffer buffer, string data)
        {
            int i = 0;
            while (i + 1 < data.Length)
            {
                int value = (DataAnalyzer.GetAlphanumericValue(data[i]) * 45) + DataAnalyzer.GetAlphanumericValue(data[i + 1]);
                buffer.Append(value, 11);
                i += 2;
            }

            if (i < data.Length)
            {
                buffer.Append(DataAnalyzer.GetAlphanumericValue(data[i]), 6);
            }
        }

        internal static void EncodeByte(BitBuffer buffer, string data)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(data);
            foreach (byte b in bytes)
            {
                buffer.Append(b, 8);
            }
        }

        internal static void EncodeKanji(BitBuffer buffer, string data)
        {
            byte[] sjisBytes = DataAnalyzer.GetShiftJisBytes(data);
            for (int i = 0; i < sjisBytes.Length; i += 2)
            {
                int value = (sjisBytes[i] << 8) | sjisBytes[i + 1];

                if (value is >= 0x8140 and <= 0x9FFC)
                {
                    value -= 0x8140;
                }
                else
                {
                    value -= 0xC140;
                }

                value = ((value >> 8) * 0xC0) + (value & 0xFF);
                buffer.Append(value, 13);
            }
        }

        internal static void EncodeData(BitBuffer buffer, string data, EncodingMode mode)
        {
            switch (mode)
            {
                case EncodingMode.Numeric:
                    EncodeNumeric(buffer, data);
                    break;

                case EncodingMode.Alphanumeric:
                    EncodeAlphanumeric(buffer, data);
                    break;

                case EncodingMode.Byte:
                    EncodeByte(buffer, data);
                    break;

                case EncodingMode.Kanji:
                    EncodeKanji(buffer, data);
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(mode));
            }
        }

        internal static void AddTerminatorAndPadding(BitBuffer buffer, int totalDataBits, int terminatorMaxBits)
        {
            if (buffer.BitCount > totalDataBits)
            {
                throw new InvalidOperationException("The data is too long to be encoded in a QR code.");
            }

            int terminatorLength = Math.Min(terminatorMaxBits, totalDataBits - buffer.BitCount);
            if (terminatorLength > 0)
            {
                buffer.Append(0, terminatorLength);
            }

            // Pad to byte boundary
            int padBits = (8 - (buffer.BitCount % 8)) % 8;
            if (padBits > 0)
            {
                buffer.Append(0, padBits);
            }

            // Add pad bytes to fill capacity
            int padIndex = 0;
            while (buffer.BitCount < totalDataBits)
            {
                buffer.Append(padIndex % 2 is 0 ? 0xEC : 0x11, 8);
                padIndex++;
            }
        }
    }
}
