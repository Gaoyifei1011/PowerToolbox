using System;
using System.Collections.Generic;
using System.Text;

namespace PowerToolbox.Extensions.BarCodeGenerator
{
    internal static class Code93Encoder
    {
        private const string Alphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ-. $/+%abcd*";

        private static readonly int[] CharacterEncodings =
        [
            0x114, 0x148, 0x144, 0x142, 0x128, 0x124, 0x122, 0x150, 0x112, 0x10A, // 0-9
            0x1A8, 0x1A4, 0x1A2, 0x194, 0x192, 0x18A, 0x168, 0x164, 0x162, 0x134, // A-J
            0x11A, 0x158, 0x14C, 0x146, 0x12C, 0x116, 0x1B4, 0x1B2, 0x1AC, 0x1A6, // K-T
            0x196, 0x19A, 0x16C, 0x166, 0x136, 0x13A, // U-Z
            0x12E, 0x1D4, 0x1D2, 0x1CA, 0x16E, 0x176, 0x1AE, // - - %
            0x126, 0x1DA, 0x1D6, 0x132, 0x15E, // a-d, *
        ];

        private const int AsteriskEncoding = 0x15E;

        internal static Barcode Encode(string data)
        {
            string encodedData = ConvertToExtended(data);
            List<bool> modules = [with((encodedData.Length + 4) * 9 + 1)];

            AppendCharacter(modules, AsteriskEncoding);
            foreach (char character in encodedData)
            {
                int indexInAlphabet = Alphabet.IndexOf(Convert.ToString(character), StringComparison.Ordinal);
                if (indexInAlphabet < 0)
                {
                    throw new ArgumentException($"The character '{character}' is not supported by Code 93.", nameof(data));
                }

                AppendCharacter(modules, CharacterEncodings[indexInAlphabet]);
            }

            int firstChecksumIndex = ComputeChecksumIndex(encodedData, 20);
            char firstChecksumCharacter = Alphabet[firstChecksumIndex];
            AppendCharacter(modules, CharacterEncodings[firstChecksumIndex]);

            int secondChecksumIndex = ComputeChecksumIndex(string.Concat(encodedData, firstChecksumCharacter), 15);
            AppendCharacter(modules, CharacterEncodings[secondChecksumIndex]);

            AppendCharacter(modules, AsteriskEncoding);
            modules.Add(true);

            return BarcodeEncoderHelper.CreateBarcode(BarcodeType.Code93, modules);
        }

        private static int ComputeChecksumIndex(string data, int maxWeight)
        {
            int weight = 1;
            int total = 0;
            for (int i = data.Length - 1; i >= 0; i--)
            {
                int indexInAlphabet = Alphabet.IndexOf(Convert.ToString(data[i]), StringComparison.Ordinal);
                total += indexInAlphabet * weight;
                if (++weight > maxWeight)
                {
                    weight = 1;
                }
            }

            return total % 47;
        }

        private static void AppendCharacter(List<bool> modules, int encoding)
        {
            for (int i = 8; i >= 0; i--)
            {
                modules.Add(((encoding >> i) & 1) is not 0);
            }
        }

        // Uses the standard Code 93 extended encoding with shift symbols a-d.
        private static string ConvertToExtended(string data)
        {
            StringBuilder stringBuilder = new(data.Length * 2);
            foreach (char character in data)
            {
                if (character == 0)
                {
                    stringBuilder.Append("bU");
                }
                else if (character <= 26)
                {
                    stringBuilder.Append('a');
                    stringBuilder.Append((char)('A' + character - 1));
                }
                else if (character <= 31)
                {
                    stringBuilder.Append('b');
                    stringBuilder.Append((char)('A' + character - 27));
                }
                else if (character is ' ' or '$' or '%' or '+')
                {
                    stringBuilder.Append(character);
                }
                else if (character <= ',')
                {
                    stringBuilder.Append('c');
                    stringBuilder.Append((char)('A' + character - '!'));
                }
                else if (character <= '9')
                {
                    stringBuilder.Append(character);
                }
                else if (character is ':')
                {
                    stringBuilder.Append("cZ");
                }
                else if (character <= '?')
                {
                    stringBuilder.Append('b');
                    stringBuilder.Append((char)('F' + character - ';'));
                }
                else if (character is '@')
                {
                    stringBuilder.Append("bV");
                }
                else if (character <= 'Z')
                {
                    stringBuilder.Append(character);
                }
                else if (character <= '_')
                {
                    stringBuilder.Append('b');
                    stringBuilder.Append((char)('K' + character - '['));
                }
                else if (character is '`')
                {
                    stringBuilder.Append("bW");
                }
                else if (character <= 'z')
                {
                    stringBuilder.Append('d');
                    stringBuilder.Append((char)('A' + character - 'a'));
                }
                else if (character <= 127)
                {
                    stringBuilder.Append('b');
                    stringBuilder.Append((char)('P' + character - '{'));
                }
                else
                {
                    throw new ArgumentException($"The character '{character}' is not supported by Code 93.", nameof(data));
                }
            }

            return stringBuilder.ToString();
        }
    }
}
