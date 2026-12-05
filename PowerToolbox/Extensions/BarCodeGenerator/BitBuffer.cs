using System;

namespace PowerToolbox.Extensions.BarCodeGenerator
{
    internal sealed class BitBuffer
    {
        private byte[] _bytes;

        internal int BitCount { get; private set; }

        internal void Append(int value, int bitCount)
        {
            if (bitCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(bitCount));
            }

            if (bitCount > sizeof(int) * 8)
            {
                throw new ArgumentOutOfRangeException(nameof(bitCount));
            }

            if (bitCount is 0)
            {
                return;
            }

            EnsureCapacity(BitCount + bitCount);
            byte[] bytes = _bytes;

            int remainingBits = bitCount;
            if ((BitCount & 7) is 0)
            {
                while (remainingBits >= 8)
                {
                    remainingBits -= 8;
                    bytes[BitCount >> 3] = (byte)(value >> remainingBits);
                    BitCount += 8;
                }
            }

            while (remainingBits > 0)
            {
                remainingBits--;
                int byteIndex = BitCount >> 3;
                int bitIndex = 7 - (BitCount & 7);

                if (((value >> remainingBits) & 1) is 1)
                {
                    bytes[byteIndex] |= (byte)(1u << bitIndex);
                }

                BitCount++;
            }
        }

        private void EnsureCapacity(int bitCount)
        {
            int requiredByteCount = (bitCount + 7) >> 3;
            if (_bytes is null)
            {
                _bytes = new byte[Math.Max(requiredByteCount, 8)];
                return;
            }

            if (requiredByteCount <= _bytes.Length)
            {
                return;
            }

            int newLength = _bytes.Length;
            while (newLength < requiredByteCount)
            {
                newLength *= 2;
            }

            Array.Resize(ref _bytes, newLength);
        }

        internal byte[] ToByteArray()
        {
            int byteCount = (BitCount + 7) >> 3;
            if (byteCount is 0 || _bytes is null)
            {
                return [];
            }

            byte[] result = new byte[byteCount];
            Array.Copy(_bytes, 0, result, 0, byteCount);
            return result;
        }
    }
}
