using System;
using System.Drawing;
using System.IO;
using System.IO.Compression;

namespace PowerToolbox.Extensions.BarCodeGenerator
{
    /// <summary>
    /// Provides methods to render a barcode as a PNG image.
    /// </summary>
    internal static class BarcodePngRenderer
    {
        private static readonly byte[] PngSignature = [137, 80, 78, 71, 13, 10, 26, 10];
        private static readonly byte[] IhdrChunkType = [73, 72, 68, 82];
        private static readonly byte[] IdatChunkType = [73, 68, 65, 84];
        private static readonly byte[] IendChunkType = [73, 69, 78, 68];
        private static readonly uint[] Crc32Table = InitializeCrc32Table();

        /// <summary>
        /// Renders the barcode as PNG bytes with default options
        /// </summary>
        internal static byte[] ToPng(this Barcode barcode)
        {
            return ToPng(barcode, new());
        }

        /// <summary>
        /// Renders the barcode as PNG bytes with the specified options
        /// </summary>
        internal static byte[] ToPng(this Barcode barcode, BarcodePngOptions options)
        {
            using MemoryStream stream = new();
            WriteToPng(barcode, stream, options);
            return stream.ToArray();
        }

        /// <summary>
        /// Writes the barcode as PNG to the specified stream with default options
        /// </summary>
        internal static void WriteToPng(this Barcode barcode, Stream stream)
        {
            WriteToPng(barcode, stream, new());
        }

        /// <summary>
        /// Writes the barcode as PNG to the specified stream with the specified options
        /// </summary>
        internal static void WriteToPng(this Barcode barcode, Stream stream, BarcodePngOptions options)
        {
            if (barcode is null)
            {
                throw new ArgumentNullException(nameof(barcode));
            }

            if (stream is null)
            {
                throw new ArgumentNullException(nameof(stream));
            }

            if (options is null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            if (options.ModuleWidth < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(options), "ModuleWidth must be greater than or equal to 1.");
            }

            if (options.ModuleHeight < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(options), "ModuleHeight must be greater than or equal to 1.");
            }

            if (options.QuietZoneModules < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(options), "QuietZoneModules must be non-negative.");
            }

            int width = GetTotalDimensionWithQuietZone(barcode.Width, options.QuietZoneModules, options.ModuleWidth, nameof(options.ModuleWidth));
            int height = GetTotalDimension(barcode.Height, options.ModuleHeight, nameof(options.ModuleHeight));
            byte[] imageData = CreateImageData(barcode, width, height, options);
            byte[] compressedImageData = CompressImageData(imageData);

            WritePng(stream, width, height, compressedImageData);
        }

        private static int GetTotalDimensionWithQuietZone(int size, int quietZoneModules, int moduleSize, string parameterName)
        {
            long value = (size + (2L * quietZoneModules)) * moduleSize;
            if (value > int.MaxValue)
            {
                throw new ArgumentOutOfRangeException(parameterName, "The output image dimensions are too large.");
            }

            return (int)value;
        }

        private static int GetTotalDimension(int size, int moduleSize, string parameterName)
        {
            long value = (long)size * moduleSize;
            if (value > int.MaxValue)
            {
                throw new ArgumentOutOfRangeException(parameterName, "The output image dimensions are too large.");
            }

            return (int)value;
        }

        private static byte[] CreateImageData(Barcode barcode, int width, int height, BarcodePngOptions options)
        {
            int stride = (width * 4) + 1;
            long dataLength = (long)stride * height;
            if (dataLength > int.MaxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(options), "The output image is too large.");
            }

            byte[] result = new byte[(int)dataLength];
            for (int row = 0; row < height; row++)
            {
                int rowOffset = row * stride;
                int sourceRow = row / options.ModuleHeight;
                for (int col = 0; col < width; col++)
                {
                    int sourceCol = (col / options.ModuleWidth) - options.QuietZoneModules;
                    bool isDark = sourceRow >= 0
                        && sourceRow < barcode.Height
                        && sourceCol >= 0
                        && sourceCol < barcode.Width
                        && barcode[sourceRow, sourceCol];

                    Color color = isDark ? options.DarkColor : options.LightColor;
                    int pixelOffset = rowOffset + 1 + (col * 4);
                    result[pixelOffset] = color.R;
                    result[pixelOffset + 1] = color.G;
                    result[pixelOffset + 2] = color.B;
                    result[pixelOffset + 3] = color.A;
                }
            }

            return result;
        }

        private static byte[] CompressImageData(byte[] imageData)
        {
            using MemoryStream output = new();
            using (ZLibStream compressionStream = new(output, CompressionLevel.Optimal, leaveOpen: true))
            {
                compressionStream.Write(imageData, 0, imageData.Length);
            }

            return output.ToArray();
        }

        private static void WritePng(Stream stream, int width, int height, byte[] compressedImageData)
        {
            stream.Write(PngSignature, 0, PngSignature.Length);

            byte[] ihdrData = new byte[13];
            WriteUInt32BigEndian(ihdrData, 0, (uint)width);
            WriteUInt32BigEndian(ihdrData, 4, (uint)height);
            ihdrData[8] = 8;
            ihdrData[9] = 6;
            ihdrData[10] = 0;
            ihdrData[11] = 0;
            ihdrData[12] = 0;

            WriteChunk(stream, IhdrChunkType, ihdrData);
            WriteChunk(stream, IdatChunkType, compressedImageData);
            WriteChunk(stream, IendChunkType, []);
        }

        private static void WriteChunk(Stream stream, byte[] chunkType, byte[] data)
        {
            byte[] uintBuffer = new byte[4];
            WriteUInt32BigEndian(uintBuffer, 0, (uint)data.Length);
            stream.Write(uintBuffer, 0, uintBuffer.Length);
            stream.Write(chunkType, 0, chunkType.Length);
            stream.Write(data, 0, data.Length);

            uint crc = ComputeCrc32(chunkType, data);
            WriteUInt32BigEndian(uintBuffer, 0, crc);
            stream.Write(uintBuffer, 0, uintBuffer.Length);
        }

        private static uint ComputeCrc32(byte[] chunkType, byte[] data)
        {
            uint crc = uint.MaxValue;
            crc = UpdateCrc32(crc, chunkType);
            crc = UpdateCrc32(crc, data);

            return ~crc;
        }

        private static uint UpdateCrc32(uint crc, byte[] data)
        {
            foreach (byte value in data)
            {
                crc = Crc32Table[(int)((crc ^ value) & 0xFF)] ^ (crc >> 8);
            }

            return crc;
        }

        private static uint[] InitializeCrc32Table()
        {
            uint[] table = new uint[256];
            for (uint index = 0; index < table.Length; index++)
            {
                uint crc = index;
                for (int bit = 0; bit < 8; bit++)
                {
                    crc = (crc & 1) is 0 ? (crc >> 1) : (0xEDB88320u ^ (crc >> 1));
                }

                table[index] = crc;
            }

            return table;
        }

        public static void WriteUInt32BigEndian(byte[] destination, int offset, uint value)
        {
            if (destination is null)
            {
                throw new ArgumentNullException(nameof(destination));
            }

            if (offset < 0 || offset > destination.Length - 4)
            {
                throw new ArgumentOutOfRangeException(nameof(offset));
            }

            destination[offset] = (byte)(value >> 24);
            destination[offset + 1] = (byte)(value >> 16);
            destination[offset + 2] = (byte)(value >> 8);
            destination[offset + 3] = (byte)value;
        }
    }
}
