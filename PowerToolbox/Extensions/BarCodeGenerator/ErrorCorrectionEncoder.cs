using System;

namespace PowerToolbox.Extensions.BarCodeGenerator
{
    internal static class ErrorCorrectionEncoder
    {
        /// <summary>
        /// Splits data into blocks, computes EC codewords, and interleaves everything
        /// </summary>
        internal static byte[] AddErrorCorrection(byte[] dataCodewords, int version, ErrorCorrectionLevel ecLevel)
        {
            int ecCodewordsPerBlock = QRCodeVersion.GetECCodewordsPerBlock(version, ecLevel);
            (int group1Blocks, int group1DataCW, int group2Blocks, int group2DataCW) = QRCodeVersion.GetBlockInfo(version, ecLevel);

            int totalBlocks = group1Blocks + group2Blocks;
            byte[][] dataBlocks = new byte[totalBlocks][];
            byte[][] ecBlocks = new byte[totalBlocks][];
            byte[] generator = GaloisField.GenerateGeneratorPolynomial(ecCodewordsPerBlock);

            int dataIndex = 0;

            // Split data into blocks
            for (int i = 0; i < group1Blocks; i++)
            {
                dataBlocks[i] = new byte[group1DataCW];
                Array.Copy(dataCodewords, dataIndex, dataBlocks[i], 0, group1DataCW);
                dataIndex += group1DataCW;
            }

            for (int i = 0; i < group2Blocks; i++)
            {
                dataBlocks[group1Blocks + i] = new byte[group2DataCW];
                Array.Copy(dataCodewords, dataIndex, dataBlocks[group1Blocks + i], 0, group2DataCW);
                dataIndex += group2DataCW;
            }

            if (dataIndex != dataCodewords.Length)
            {
                throw new InvalidOperationException("The data is too long to be encoded in a QR code.");
            }

            // Compute EC for each block
            for (int i = 0; i < totalBlocks; i++)
            {
                ecBlocks[i] = GaloisField.ComputeRemainder(dataBlocks[i], generator);
            }

            // Interleave data codewords
            int totalCodewords = QRCodeVersion.GetTotalCodewords(version);
            byte[] result = new byte[totalCodewords];
            int resultIndex = 0;

            int maxDataCW = Math.Max(group1DataCW, group2DataCW);
            for (int col = 0; col < maxDataCW; col++)
            {
                for (int block = 0; block < totalBlocks; block++)
                {
                    if (col < dataBlocks[block].Length)
                    {
                        if (resultIndex >= result.Length)
                        {
                            throw new InvalidOperationException("The data is too long to be encoded in a QR code.");
                        }

                        result[resultIndex++] = dataBlocks[block][col];
                    }
                }
            }

            // Interleave EC codewords
            for (int col = 0; col < ecCodewordsPerBlock; col++)
            {
                for (int block = 0; block < totalBlocks; block++)
                {
                    if (resultIndex >= result.Length)
                    {
                        throw new InvalidOperationException("The data is too long to be encoded in a QR code.");
                    }

                    result[resultIndex++] = ecBlocks[block][col];
                }
            }

            if (resultIndex != result.Length)
            {
                throw new InvalidOperationException("The data is too long to be encoded in a QR code.");
            }

            return result;
        }
    }
}
