using System;

namespace PowerToolbox.Extensions.BarCodeGenerator
{
    /// <summary>
    /// Represents a generated QR code as a boolean matrix of modules.
    /// </summary>
    internal sealed class QRCode
    {
        private readonly bool[,] _modules;

        internal QRCode(bool[,] modules, int version, QRCodeType type)
        {
            _modules = modules;
            Version = version;
            Type = type;
            Height = modules.GetLength(0);
            Width = modules.GetLength(1);
        }

        /// <summary>
        /// Gets the type of QR code
        /// </summary>
        internal QRCodeType Type { get; }

        /// <summary>
        /// Gets the QR code version
        /// </summary>
        internal int Version { get; }

        /// <summary>
        /// Gets the width (number of columns)
        /// </summary>
        internal int Width { get; }

        /// <summary>
        /// Gets the height (number of rows)
        /// </summary>
        internal int Height { get; }

        /// <summary>
        /// Gets the side length for square QR codes (same as Width)
        /// </summary>
        internal int Size => Width;

        /// <summary>
        /// Gets whether the module at the specified position is dark
        /// </summary>
        /// <param name="row">The row index (0-based)</param>
        /// <param name="column">The column index (0-based)</param>
        /// <returns>true if the module is dark; otherwise, false</returns>
        internal bool this[int row, int column] => _modules[row, column];

        /// <summary>
        /// Creates a standard QR code from the specified text data
        /// </summary>
        /// <param name="data">The text data to encode</param>
        /// <param name="errorCorrectionLevel">The error correction level</param>
        /// <returns>A new QRCode instance</returns>
        internal static QRCode Create(string data, ErrorCorrectionLevel errorCorrectionLevel = ErrorCorrectionLevel.Medium)
        {
            if (data is null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            if (data.Length is 0)
            {
                throw new ArgumentException("The data cannot be empty.", nameof(data));
            }

            EncodingMode mode = DataAnalyzer.DetermineMode(data);
            int version = DataAnalyzer.DetermineVersion(data, errorCorrectionLevel, mode);
            byte[] dataCodewords = DataEncoder.Encode(data, version, errorCorrectionLevel, mode);
            byte[] allCodewords = ErrorCorrectionEncoder.AddErrorCorrection(dataCodewords, version, errorCorrectionLevel);

            return BuildStandardMatrix(allCodewords, version, errorCorrectionLevel);
        }

        /// <summary>
        /// Creates a Micro QR code from the specified text data
        /// Micro QR codes are smaller (versions M1-M4, 11x11 to 17x17 modules) and have a single finder pattern
        /// </summary>
        /// <param name="data">The text data to encode</param>
        /// <param name="errorCorrectionLevel">The error correction level. M1 only supports detection; M2/M3 support L/M; M4 supports L/M/Q</param>
        /// <returns>A new QRCode instance</returns>
        internal static QRCode CreateMicroQR(string data, ErrorCorrectionLevel errorCorrectionLevel = ErrorCorrectionLevel.Low)
        {
            if (data is null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            if (data.Length is 0)
            {
                throw new ArgumentException("The data cannot be empty.", nameof(data));
            }

            return MicroQREncoder.Encode(data, errorCorrectionLevel);
        }

        /// <summary>
        /// Creates a Rectangular Micro QR code (rMQR) from the specified text data
        /// rMQR codes are rectangular and optimized for narrow spaces
        /// </summary>
        /// <param name="data">The text data to encode</param>
        /// <param name="errorCorrectionLevel">The error correction level. Only M and H are supported</param>
        /// <returns>A new <see cref="QRCode"/> instance</returns>
        internal static QRCode CreateRMQR(string data, ErrorCorrectionLevel errorCorrectionLevel = ErrorCorrectionLevel.Medium)
        {
            if (data is null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            if (data.Length is 0)
            {
                throw new ArgumentException("The data cannot be empty.", nameof(data));
            }

            return RMQREncoder.Encode(data, errorCorrectionLevel);
        }

        private static QRCode BuildStandardMatrix(byte[] allCodewords, int version, ErrorCorrectionLevel errorCorrectionLevel)
        {
            int bestMask = MaskEvaluator.FindBestMask(allCodewords, version, errorCorrectionLevel);
            MatrixBuilder builder = new MatrixBuilder(version);
            builder.Build(allCodewords, errorCorrectionLevel, bestMask);
            return new(builder.Modules, version, QRCodeType.Standard);
        }
    }
}
