using System;
using System.Text;

namespace PowerToolbox.Extensions.BarCodeGenerator
{
    internal static class MicroQREncoder
    {
        internal static QRCode Encode(string data, ErrorCorrectionLevel ecLevel)
        {
            EncodingMode mode = DataAnalyzer.DetermineMode(data);
            int version = MicroQRVersion.DetermineVersion(data, ecLevel, mode);
            ErrorCorrectionLevel effectiveECLevel = MicroQRVersion.ResolveECLevel(version, ecLevel);

            byte[] dataCodewords = EncodeData(data, version, effectiveECLevel, mode);
            byte[] allCodewords = AddErrorCorrection(dataCodewords, version, effectiveECLevel);

            int bestMask = FindBestMask(allCodewords, version, effectiveECLevel);

            MicroQRMatrixBuilder builder = new(version);
            builder.Build(allCodewords, effectiveECLevel, bestMask);

            return new(builder.Modules, version, QRCodeType.MicroQR);
        }

        private static byte[] EncodeData(string data, int version, ErrorCorrectionLevel ecLevel, EncodingMode mode)
        {
            BitBuffer buffer = new();

            // Mode indicator
            int modeIndicatorBits = MicroQRVersion.GetModeIndicatorBits(version);
            if (modeIndicatorBits > 0)
            {
                int modeValue = MicroQRVersion.GetModeIndicatorValue(version, mode);
                buffer.Append(modeValue, modeIndicatorBits);
            }

            // Character count indicator
            int cciBits = MicroQRVersion.GetCharacterCountBits(version, mode);
            int charCount = mode switch
            {
                EncodingMode.Byte => Encoding.UTF8.GetByteCount(data),
                EncodingMode.Kanji => data.Length,
                _ => data.Length,
            };
            buffer.Append(charCount, cciBits);

            // Data encoding using shared helper
            DataEncoderHelper.EncodeData(buffer, data, mode);

            // Add terminator and padding
            int totalDataBits = MicroQRVersion.GetDataCodewords(version, ecLevel) * 8;
            int terminatorMaxBits = MicroQRVersion.GetTerminatorBits(version);
            DataEncoderHelper.AddTerminatorAndPadding(buffer, totalDataBits, terminatorMaxBits);

            return buffer.ToByteArray();
        }

        private static byte[] AddErrorCorrection(byte[] dataCodewords, int version, ErrorCorrectionLevel ecLevel)
        {
            int dataCWCount = MicroQRVersion.GetDataCodewords(version, ecLevel);
            int ecCWCount = MicroQRVersion.GetECCodewords(version, ecLevel);
            int totalCWCount = MicroQRVersion.GetTotalCodewords(version);

            // Micro QR uses a single block (no interleaving needed)
            byte[] dataBlock = new byte[dataCWCount];
            Array.Copy(dataCodewords, dataBlock, dataCWCount);

            byte[] generator = GaloisField.GenerateGeneratorPolynomial(ecCWCount);
            byte[] ecBlock = GaloisField.ComputeRemainder(dataBlock, generator);

            // Combine: data codewords followed by EC codewords
            byte[] result = new byte[totalCWCount];
            Array.Copy(dataBlock, 0, result, 0, dataCWCount);
            Array.Copy(ecBlock, 0, result, dataCWCount, ecCWCount);

            return result;
        }

        private static int FindBestMask(byte[] codewords, int version, ErrorCorrectionLevel ecLevel)
        {
            int bestMask = 0;
            int bestScore = -1;

            for (int mask = 0; mask < 4; mask++)
            {
                MicroQRMatrixBuilder builder = new(version);
                builder.Build(codewords, ecLevel, mask);
                int score = MicroQRMatrixBuilder.EvaluateMaskPenalty(builder.Modules, builder.Size);

                if (score > bestScore)
                {
                    bestScore = score;
                    bestMask = mask;
                }
            }

            return bestMask;
        }
    }
}
