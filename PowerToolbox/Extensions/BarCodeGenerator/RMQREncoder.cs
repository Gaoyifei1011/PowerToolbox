using System;
using System.Text;

namespace PowerToolbox.Extensions.BarCodeGenerator
{
    internal static class RMQREncoder
    {
        internal static QRCode Encode(string data, ErrorCorrectionLevel ecLevel)
        {
            if (ecLevel is not (ErrorCorrectionLevel.Medium or ErrorCorrectionLevel.High))
            {
                throw new ArgumentOutOfRangeException(nameof(ecLevel), $"rMQR only supports EC levels M and H, got {ecLevel}.");
            }

            EncodingMode mode = DataAnalyzer.DetermineMode(data);
            int version = RMQRVersion.DetermineVersion(data, ecLevel, mode);

            byte[] dataCodewords = EncodeData(data, version, ecLevel, mode);
            byte[] allCodewords = AddErrorCorrection(dataCodewords, version, ecLevel);

            RMQRMatrixBuilder builder = new(version);
            builder.Build(allCodewords, ecLevel);

            return new(builder.Modules, version, QRCodeType.RMQR);
        }

        private static byte[] EncodeData(string data, int version, ErrorCorrectionLevel ecLevel, EncodingMode mode)
        {
            BitBuffer buffer = new();

            // Mode indicator (3 bits)
            int modeValue = RMQRVersion.GetModeIndicatorValue(mode);
            buffer.Append(modeValue, RMQRVersion.GetModeIndicatorBits());

            // Character count indicator
            int cciBits = RMQRVersion.GetCharacterCountBits(version, mode);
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
            int totalDataBits = RMQRVersion.GetDataCodewords(version, ecLevel) * 8;
            int terminatorMaxBits = RMQRVersion.GetTerminatorBits();
            DataEncoderHelper.AddTerminatorAndPadding(buffer, totalDataBits, terminatorMaxBits);

            return buffer.ToByteArray();
        }

        private static byte[] AddErrorCorrection(byte[] dataCodewords, int version, ErrorCorrectionLevel ecLevel)
        {
            (int group1BlockCount, int group1DataCodewords, int group2BlockCount, int group2DataCodewords, int ecCodewordsPerBlock) = RMQRVersion.GetErrorCorrectionBlocks(version, ecLevel);
            int totalBlockCount = group1BlockCount + group2BlockCount;
            int totalDataCodewords = RMQRVersion.GetDataCodewords(version, ecLevel);
            int totalCodewords = RMQRVersion.GetTotalCodewords(version);
            byte[] generatorPolynomial = GaloisField.GenerateGeneratorPolynomial(ecCodewordsPerBlock);

            byte[][] dataBlocks = new byte[totalBlockCount][];
            byte[][] ecBlocks = new byte[totalBlockCount][];

            int dataOffset = 0;
            int blockIndex = 0;
            for (int i = 0; i < group1BlockCount; i++)
            {
                byte[] blockData = new byte[group1DataCodewords];
                Array.Copy(dataCodewords, dataOffset, blockData, 0, group1DataCodewords);
                dataBlocks[blockIndex] = blockData;
                ecBlocks[blockIndex] = GaloisField.ComputeRemainder(blockData, generatorPolynomial);
                dataOffset += group1DataCodewords;
                blockIndex++;
            }

            for (int i = 0; i < group2BlockCount; i++)
            {
                byte[] blockData = new byte[group2DataCodewords];
                Array.Copy(dataCodewords, dataOffset, blockData, 0, group2DataCodewords);
                dataBlocks[blockIndex] = blockData;
                ecBlocks[blockIndex] = GaloisField.ComputeRemainder(blockData, generatorPolynomial);
                dataOffset += group2DataCodewords;
                blockIndex++;
            }

            if (dataOffset != totalDataCodewords)
            {
                throw new InvalidOperationException("rMQR data codeword distribution mismatch.");
            }

            byte[] result = new byte[totalCodewords];
            int resultOffset = 0;

            int maxDataCodewordsPerBlock = Math.Max(group1DataCodewords, group2DataCodewords);
            for (int i = 0; i < maxDataCodewordsPerBlock; i++)
            {
                for (int j = 0; j < totalBlockCount; j++)
                {
                    byte[] block = dataBlocks[j];
                    if (i < block.Length)
                    {
                        result[resultOffset++] = block[i];
                    }
                }
            }

            for (int i = 0; i < ecCodewordsPerBlock; i++)
            {
                for (int j = 0; j < totalBlockCount; j++)
                {
                    result[resultOffset++] = ecBlocks[j][i];
                }
            }

            if (resultOffset != totalCodewords)
            {
                throw new InvalidOperationException("rMQR interleaving produced an unexpected number of codewords.");
            }

            return result;
        }
    }
}
