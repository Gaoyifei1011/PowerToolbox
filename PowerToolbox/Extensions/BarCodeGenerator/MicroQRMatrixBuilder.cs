using System;

namespace PowerToolbox.Extensions.BarCodeGenerator
{
    internal sealed partial class MicroQRMatrixBuilder
    {
        private readonly int _version;
        private readonly int _size;
        private readonly bool[,] _modules;
        private readonly bool[,] _isReserved;

        internal MicroQRMatrixBuilder(int version)
        {
            _version = version;
            _size = MicroQRVersion.GetSideLength(version);
            _modules = new bool[_size, _size];
            _isReserved = new bool[_size, _size];
        }

        internal int Size => _size;
        internal bool[,] Modules => _modules;
        internal bool[,] IsReserved => _isReserved;

        internal void Build(byte[] codewords, ErrorCorrectionLevel ecLevel, int maskPattern)
        {
            PlaceFinderPattern();
            PlaceSeparators();
            PlaceTimingPatterns();
            ReserveFormatInfoArea();
            PlaceDataBits(codewords, ecLevel);
            ApplyMask(maskPattern);
            PlaceFormatInfo(ecLevel, maskPattern);
        }

        private void PlaceFinderPattern()
        {
            // Single finder pattern at top-left (0,0), 7x7
            for (int r = 0; r < 7; r++)
            {
                for (int c = 0; c < 7; c++)
                {
                    bool isDark = r is 0 || r == 6 || c is 0 || c is 6 || (r >= 2 && r <= 4 && c >= 2 && c <= 4);
                    SetModule(r, c, isDark, reserved: true);
                }
            }
        }

        private void PlaceSeparators()
        {
            // Horizontal separator: row 7, cols 0-7
            for (int c = 0; c <= 7; c++)
            {
                SetModule(7, c, false, reserved: true);
            }

            // Vertical separator: col 7, rows 0-7 (row 7 already set above)
            for (int r = 0; r < 7; r++)
            {
                SetModule(r, 7, false, reserved: true);
            }
        }

        private void PlaceTimingPatterns()
        {
            // Horizontal timing pattern: row 0, cols 8 to size-1
            for (int c = 8; c < _size; c++)
            {
                bool isDark = c % 2 is 0;
                SetModule(0, c, isDark, reserved: true);
            }

            // Vertical timing pattern: col 0, rows 8 to size-1
            for (int r = 8; r < _size; r++)
            {
                bool isDark = r % 2 is 0;
                SetModule(r, 0, isDark, reserved: true);
            }
        }

        private void ReserveFormatInfoArea()
        {
            // Format info is placed along row 8 (cols 1-8) and col 8 (rows 1-8)
            // Reserve these positions
            for (int i = 1; i <= 8; i++)
            {
                SetReserved(8, i);  // Row 8, cols 1-8
                SetReserved(i, 8);  // Col 8, rows 1-8
            }
        }

        internal void PlaceDataBits(byte[] codewords, ErrorCorrectionLevel ecLevel)
        {
            bool hasD4mBlock = _version % 2 is 1;
            int d4mBlockIndex = _version is 1 ? 3 : (ecLevel is ErrorCorrectionLevel.Low ? 11 : 9);
            int codewordIndex = 0;
            int bitPosition = GetBitsInCodeword(codewordIndex + 1, hasD4mBlock, d4mBlockIndex) - 1;

            // Zigzag pattern from bottom-right, moving upward in column pairs.
            // Column 0 is skipped (timing pattern), analogous to column 6 in regular QR
            int col = _size - 1;
            while (col >= 0)
            {
                // Skip column 0 (timing pattern column)
                if (col is 0)
                {
                    col--;
                    continue;
                }

                for (int row = 0; row < _size; row++)
                {
                    // Determine direction: columns are processed in pairs from right edge
                    // The pair index from the right determines upward/downward direction
                    // We need to account for the skipped column 0
                    // Column pairs (right to left, skipping col 0):
                    //   col size-1, size-2 (pair 0) -> upward
                    //   col size-3, size-4 (pair 1) -> downward
                    //   ...etc
                    // For Micro QR with col 0 skipped, the pair index is:
                    //   pairIndex = (size - 1 - col) / 2
                    // Even pairs go upward, odd pairs go downward
                    int pairIndex = (_size - 1 - col) / 2;
                    bool isUpward = pairIndex % 2 is 0;
                    int actualRow = isUpward ? _size - 1 - row : row;

                    // Right column of the pair
                    if (!_isReserved[actualRow, col])
                    {
                        _modules[actualRow, col] = TryReadBit(codewords, ref codewordIndex, ref bitPosition, hasD4mBlock, d4mBlockIndex);
                    }

                    // Left column of the pair
                    if (col - 1 >= 1 && !_isReserved[actualRow, col - 1])
                    {
                        _modules[actualRow, col - 1] = TryReadBit(codewords, ref codewordIndex, ref bitPosition, hasD4mBlock, d4mBlockIndex);
                    }
                }

                col -= 2;
            }
        }

        internal void ApplyMask(int maskPattern)
        {
            for (int row = 0; row < _size; row++)
            {
                for (int col = 0; col < _size; col++)
                {
                    if (_isReserved[row, col])
                    {
                        continue;
                    }

                    if (ShouldApplyMask(maskPattern, row, col))
                    {
                        _modules[row, col] = !_modules[row, col];
                    }
                }
            }
        }

        private static bool ShouldApplyMask(int maskPattern, int row, int col)
        {
            return maskPattern switch
            {
                0 => row % 2 is 0,
                1 => ((row / 2) + (col / 3)) % 2 is 0,
                2 => (row * col) % 6 < 3,
                3 => (row + col + ((row * col) % 3)) % 2 is 0,
                _ => throw new ArgumentOutOfRangeException(nameof(maskPattern), $"Micro QR mask pattern must be 0-3, got {maskPattern}."),
            };
        }

        internal void PlaceFormatInfo(ErrorCorrectionLevel ecLevel, int maskPattern)
        {
            int symbolNumber = MicroQRVersion.GetSymbolNumber(_version, ecLevel);
            int formatInfo = MicroQRFormatInfo.GetFormatInfo(symbolNumber, maskPattern);

            // 15 bits of format information
            // Placed along row 8 (cols 1 to 8) = 8 bits (MSB to LSB: bits 14..7)
            // and col 8 (rows 1 to 8) = 7 bits (remaining: bits 6..0) -- wait, that's only 15 total
            // Actually: row 8, cols 1-8 = 8 modules, col 8, rows 1-8 = 8 modules = 16 total
            // But format info is 15 bits, so the layout is:
            // Row 8: cols 1..8 -> bits 14..7 (8 bits)
            // Col 8: rows 1..7 -> bits 6..0 (7 bits)
            // Total = 15 bits

            // Row 8, cols 1 to 8 (bits 14 down to 7)
            for (int i = 0; i < 8; i++)
            {
                int bit = (formatInfo >> (14 - i)) & 1;
                _modules[8, 1 + i] = bit is 1;
            }

            // Col 8, rows 1 to 7 (bits 6 down to 0)
            for (int i = 0; i < 7; i++)
            {
                int bit = (formatInfo >> (6 - i)) & 1;
                _modules[1 + i, 8] = bit is 1;
            }
        }

        // Evaluate mask penalty for Micro QR
        // Count dark modules in last row and last column (outside finder/timing area)
        // Score = min(darkLastRow, darkLastCol) * 16 + max(darkLastRow, darkLastCol)
        // Best mask = highest score
        internal static int EvaluateMaskPenalty(bool[,] modules, int size)
        {
            int darkInLastRow = 0;
            int darkInLastCol = 0;

            // Last row (row size-1), columns 1 to size-1 (skip col 0 = timing)
            for (int c = 1; c < size; c++)
            {
                if (modules[size - 1, c])
                {
                    darkInLastRow++;
                }
            }

            // Last column (col size-1), rows 1 to size-1 (skip row 0 = timing)
            for (int r = 1; r < size; r++)
            {
                if (modules[r, size - 1])
                {
                    darkInLastCol++;
                }
            }

            int min = Math.Min(darkInLastRow, darkInLastCol);
            int max = Math.Max(darkInLastRow, darkInLastCol);
            return (min * 16) + max;
        }

        private void SetModule(int row, int col, bool isDark, bool reserved)
        {
            _modules[row, col] = isDark;
            _isReserved[row, col] = reserved;
        }

        private void SetReserved(int row, int col)
        {
            _isReserved[row, col] = true;
        }

        private static int GetBitsInCodeword(int codewordIndex1Based, bool hasD4mBlock, int d4mBlockIndex)
        {
            return hasD4mBlock && codewordIndex1Based == d4mBlockIndex ? 4 : 8;
        }

        private static bool TryReadBit(byte[] codewords, ref int codewordIndex, ref int bitPosition, bool hasD4mBlock, int d4mBlockIndex)
        {
            if ((uint)codewordIndex >= (uint)codewords.Length)
            {
                return false;
            }

            bool bit = ((codewords[codewordIndex] >> bitPosition) & 1) is not 0;
            bitPosition--;
            if (bitPosition < 0)
            {
                codewordIndex++;
                if ((uint)codewordIndex < (uint)codewords.Length)
                {
                    int bitsInCodeword = GetBitsInCodeword(codewordIndex + 1, hasD4mBlock, d4mBlockIndex);
                    bitPosition = bitsInCodeword - 1;
                }
            }

            return bit;
        }
    }
}
