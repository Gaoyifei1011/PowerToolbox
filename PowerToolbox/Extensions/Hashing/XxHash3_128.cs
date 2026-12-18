using System;
using System.Security.Cryptography;

namespace PowerToolbox.Extensions.Hashing
{
    /// <summary>
    /// XXH3-128, default secret, seed = 0. Managed implementation for .NET Framework.
    /// Algorithm and constants: https://github.com/Cyan4973/xxHash/blob/dev/doc/xxhash_spec.md
    ///
    /// 与 NanaZip 的 XxHash3_128 相同，使用默认常量表和零种子。
    /// 摘要按大端序输出，高 64 位在前。仅用于非加密校验。
    /// </summary>
    internal sealed class XxHash3_128 : HashAlgorithm
    {
        private const uint Prime32_1 = 0x9E3779B1U;
        private const uint Prime32_2 = 0x85EBCA77U;
        private const uint Prime32_3 = 0xC2B2AE3DU;
        private const ulong Prime64_1 = 0x9E3779B185EBCA87UL;
        private const ulong Prime64_2 = 0xC2B2AE3D27D4EB4FUL;
        private const ulong Prime64_3 = 0x165667B19E3779F9UL;
        private const ulong Prime64_4 = 0x85EBCA77C2B2AE63UL;
        private const ulong Prime64_5 = 0x27D4EB2F165667C5UL;
        private const ulong PrimeMix1 = 0x165667919E3779F9UL;
        private const ulong PrimeMix2 = 0x9FB21C651E98DF25UL;

        private const int StripeSize = 64;
        private const int BlockSize = 16 * StripeSize;

        private static readonly byte[] Secret =
        [
            0xB8, 0xFE, 0x6C, 0x39, 0x23, 0xA4, 0x4B, 0xBE, 0x7C, 0x01, 0x81, 0x2C,
            0xF7, 0x21, 0xAD, 0x1C, 0xDE, 0xD4, 0x6D, 0xE9, 0x83, 0x90, 0x97, 0xDB,
            0x72, 0x40, 0xA4, 0xA4, 0xB7, 0xB3, 0x67, 0x1F, 0xCB, 0x79, 0xE6, 0x4E,
            0xCC, 0xC0, 0xE5, 0x78, 0x82, 0x5A, 0xD0, 0x7D, 0xCC, 0xFF, 0x72, 0x21,
            0xB8, 0x08, 0x46, 0x74, 0xF7, 0x43, 0x24, 0x8E, 0xE0, 0x35, 0x90, 0xE6,
            0x81, 0x3A, 0x26, 0x4C, 0x3C, 0x28, 0x52, 0xBB, 0x91, 0xC3, 0x00, 0xCB,
            0x88, 0xD0, 0x65, 0x8B, 0x1B, 0x53, 0x2E, 0xA3, 0x71, 0x64, 0x48, 0x97,
            0xA2, 0x0D, 0xF9, 0x4E, 0x38, 0x19, 0xEF, 0x46, 0xA9, 0xDE, 0xAC, 0xD8,
            0xA8, 0xFA, 0x76, 0x3F, 0xE3, 0x9C, 0x34, 0x3F, 0xF9, 0xDC, 0xBB, 0xC7,
            0xC7, 0x0B, 0x4F, 0x1D, 0x8A, 0x51, 0xE0, 0x4B, 0xCD, 0xB4, 0x59, 0x31,
            0xC8, 0x9F, 0x7E, 0xC9, 0xD9, 0x78, 0x73, 0x64, 0xEA, 0xC5, 0xAC, 0x83,
            0x34, 0xD3, 0xEB, 0xC3, 0xC5, 0x81, 0xA0, 0xFF, 0xFA, 0x13, 0x63, 0xEB,
            0x17, 0x0D, 0xDD, 0x51, 0xB7, 0xF0, 0xDA, 0x49, 0xD3, 0x16, 0x55, 0x26,
            0x29, 0xD4, 0x68, 0x9E, 0x2B, 0x16, 0xBE, 0x58, 0x7D, 0x47, 0xA1, 0xFC,
            0x8F, 0xF8, 0xB8, 0xD1, 0x7A, 0xD0, 0x31, 0xCE, 0x45, 0xCB, 0x3A, 0x8F,
            0x95, 0x16, 0x04, 0x28, 0xAF, 0xD7, 0xFB, 0xCA, 0xBB, 0x4B, 0x40, 0x7E,
        ];

        // 预先按小端序读取对齐的常量，避免在长输入的循环中重复解码。
        private static readonly ulong[] SecretWords = LoadSecretWords();

        private readonly ulong[] lanes = new ulong[8];

        // 前 64 字节保留上一个完整块的末尾，以供跨块读取最后一条带。
        private readonly byte[] buffer = new byte[StripeSize + BlockSize];

        private int buffered;
        private ulong totalLength;

        internal XxHash3_128()
        {
            HashSizeValue = 128;
            Initialize();
        }

        public override void Initialize()
        {
            State = 0;
            buffered = 0;
            totalLength = 0;
            lanes[0] = Prime32_3;
            lanes[1] = Prime64_1;
            lanes[2] = Prime64_2;
            lanes[3] = Prime64_3;
            lanes[4] = Prime64_4;
            lanes[5] = Prime32_2;
            lanes[6] = Prime64_5;
            lanes[7] = Prime32_1;
        }

        protected override void HashCore(byte[] array, int ibStart, int cbSize)
        {
            if (cbSize is 0)
            {
                return;
            }

            totalLength = unchecked(totalLength + (ulong)cbSize);

            // 最后一个块即使恰好填满，也必须留到 HashFinal 单独处理。
            if (buffered is not 0 && cbSize > BlockSize - buffered)
            {
                int take = BlockSize - buffered;
                Buffer.BlockCopy(array, ibStart, buffer, StripeSize + buffered, take);
                ProcessBlock(buffer, StripeSize);
                ibStart += take;
                cbSize -= take;
                buffered = 0;
            }

            while (cbSize > BlockSize)
            {
                ProcessBlock(array, ibStart);
                ibStart += BlockSize;
                cbSize -= BlockSize;
            }

            Buffer.BlockCopy(array, ibStart, buffer, StripeSize + buffered, cbSize);
            buffered += cbSize;
        }

        protected override byte[] HashFinal()
        {
            ulong low, high;
            if (totalLength <= 16)
            {
                HashSmall(buffer, StripeSize, buffered, out low, out high);
            }
            else if (totalLength <= 240)
            {
                HashMedium(buffer, StripeSize, buffered, out low, out high);
            }
            else
            {
                FinishLong(out low, out high);
            }

            byte[] result = new byte[16];
            WriteBigEndian(result, 0, high);
            WriteBigEndian(result, 8, low);
            return result;
        }

        private static void HashSmall(byte[] data, int start, int len, out ulong low, out ulong high)
        {
            unchecked
            {
                if (len is 0)
                {
                    low = Avalanche64(SecretWords[8] ^ SecretWords[9]);
                    high = Avalanche64(SecretWords[10] ^ SecretWords[11]);
                    return;
                }

                int end = start + len;
                if (len <= 3)
                {
                    uint packed = (uint)(data[end - 1] | (len << 8) |
                        (data[start] << 16) | (data[start + (len >> 1)] << 24));
                    uint swapped = Swap32(packed);
                    uint rotated = (swapped << 13) | (swapped >> 19);
                    low = Avalanche64(packed ^ Read32(Secret, 0) ^ Read32(Secret, 4));
                    high = Avalanche64(rotated ^ Read32(Secret, 8) ^ Read32(Secret, 12));
                    return;
                }

                if (len <= 8)
                {
                    ulong pair = Read32(data, start) | ((ulong)Read32(data, end - 4) << 32);
                    ulong value = pair ^ SecretWords[2] ^ SecretWords[3];
                    low = Multiply128(value, Prime64_1 + ((ulong)len << 2), out high);
                    high += low << 1;
                    low ^= high >> 3;
                    low = (low ^ (low >> 35)) * PrimeMix2;
                    low ^= low >> 28;
                    high = Avalanche(high);
                    return;
                }

                ulong first = Read64(data, start);
                ulong last = Read64(data, end - 8);
                ulong x = first ^ last ^ SecretWords[4] ^ SecretWords[5];
                ulong y = last ^ SecretWords[6] ^ SecretWords[7];
                low = Multiply128(x, Prime64_1, out high);
                low += (ulong)(len - 1) << 54;
                high += y + (ulong)(uint)y * (Prime32_2 - 1U);
                low ^= Swap64(high);

                low = Multiply128(low, Prime64_2, out ulong carry);
                high = Avalanche(carry + high * Prime64_2);
                low = Avalanche(low);
            }
        }

        private static void HashMedium(byte[] data, int start, int len, out ulong low, out ulong high)
        {
            unchecked
            {
                ulong a = (ulong)len * Prime64_1;
                ulong b = 0;
                int end = start + len;
                if (len <= 128)
                {
                    for (int i = (len - 1) / 32; i >= 0; --i)
                    {
                        Mix32(data, start + i * 16, end - 16 - i * 16, i * 32, ref a, ref b);
                    }
                }
                else
                {
                    for (int i = 0; i < 128; i += 32)
                    {
                        Mix32(data, start + i, start + i + 16, i, ref a, ref b);
                    }

                    a = Avalanche(a);
                    b = Avalanche(b);
                    for (int i = 128; i + 32 <= len; i += 32)
                    {
                        Mix32(data, start + i, start + i + 16, i - 128 + 3, ref a, ref b);
                    }

                    // 最后一组按相反的半块顺序混合，即使它与前一组重叠。
                    Mix32(data, end - 16, end - 32, 103, ref a, ref b);
                }

                low = Avalanche(a + b);
                high = 0UL - Avalanche(a * Prime64_1 + b * Prime64_4 + (ulong)len * Prime64_2);
            }
        }

        private static void Mix32(byte[] data, int first, int second, int key, ref ulong a, ref ulong b)
        {
            unchecked
            {
                ulong x0 = Read64(data, first);
                ulong x1 = Read64(data, first + 8);
                ulong y0 = Read64(data, second);
                ulong y1 = Read64(data, second + 8);
                a += Fold(x0 ^ Read64(Secret, key), x1 ^ Read64(Secret, key + 8));
                b += Fold(y0 ^ Read64(Secret, key + 16), y1 ^ Read64(Secret, key + 24));
                a ^= y0 + y1;
                b ^= x0 + x1;
            }
        }

        private void ProcessBlock(byte[] data, int start)
        {
            for (int i = 0; i < 16; ++i)
            {
                Accumulate(data, start + i * StripeSize, i);
            }

            for (int i = 0; i < 8; ++i)
            {
                ulong x = lanes[i];
                lanes[i] = unchecked((x ^ (x >> 47) ^ SecretWords[16 + i]) * Prime32_1);
            }

            Buffer.BlockCopy(data, start + BlockSize - StripeSize, buffer, 0, StripeSize);
        }

        private void Accumulate(byte[] data, int start, int keyWord)
        {
            unchecked
            {
                for (int i = 0; i < 8; ++i)
                {
                    ulong word = Read64(data, start + i * 8);
                    ulong mixed = word ^ SecretWords[keyWord + i];
                    lanes[i ^ 1] += word;
                    lanes[i] += (uint)mixed * (mixed >> 32);
                }
            }
        }

        private void FinishLong(out ulong low, out ulong high)
        {
            unchecked
            {
                int stripes = (buffered - 1) / StripeSize;
                for (int i = 0; i < stripes; ++i)
                {
                    Accumulate(buffer, StripeSize + i * StripeSize, i);
                }

                // 最后 64 字节从 buffer[buffered] 开始，使用未对齐的专用常量段。
                for (int i = 0; i < 8; ++i)
                {
                    ulong word = Read64(buffer, buffered + i * 8);
                    ulong mixed = word ^ Read64(Secret, Secret.Length - 71 + i * 8);
                    lanes[i ^ 1] += word;
                    lanes[i] += (uint)mixed * (mixed >> 32);
                }

                low = Merge(totalLength * Prime64_1, 11);
                high = Merge(~(totalLength * Prime64_2), Secret.Length - 75);
            }
        }

        private ulong Merge(ulong sum, int key)
        {
            for (int i = 0; i < 8; i += 2)
            {
                ulong left = lanes[i] ^ Read64(Secret, key + i * 8);
                ulong right = lanes[i + 1] ^ Read64(Secret, key + i * 8 + 8);
                sum = unchecked(sum + Fold(left, right));
            }
            return Avalanche(sum);
        }

        // 以四个 32×32 位乘积计算完整的 64×64 位乘积，无需 UInt128。
        private static ulong Multiply128(ulong x, ulong y, out ulong high)
        {
            unchecked
            {
                ulong x0 = (uint)x, x1 = x >> 32;
                ulong y0 = (uint)y, y1 = y >> 32;
                ulong p00 = x0 * y0;
                ulong p01 = x0 * y1;
                ulong p10 = x1 * y0;
                ulong middle = (p00 >> 32) + (uint)p01 + (uint)p10;
                high = x1 * y1 + (p01 >> 32) + (p10 >> 32) + (middle >> 32);
                return (middle << 32) | (uint)p00;
            }
        }

        private static ulong Fold(ulong x, ulong y)
        {
            ulong low = Multiply128(x, y, out ulong high);
            return low ^ high;
        }

        private static ulong Avalanche64(ulong value)
        {
            unchecked
            {
                value = (value ^ (value >> 33)) * Prime64_2;
                value = (value ^ (value >> 29)) * Prime64_3;
                return value ^ (value >> 32);
            }
        }

        private static ulong Avalanche(ulong value)
        {
            value = unchecked((value ^ (value >> 37)) * PrimeMix1);
            return value ^ (value >> 32);
        }

        private static uint Swap32(uint x)
        {
            return (x >> 24) | ((x >> 8) & 0x0000FF00U) |
                   ((x << 8) & 0x00FF0000U) | (x << 24);
        }

        private static ulong Swap64(ulong x)
        {
            return ((ulong)Swap32(unchecked((uint)x)) << 32) | Swap32((uint)(x >> 32));
        }

        private static uint Read32(byte[] data, int i)
        {
            return unchecked((uint)(data[i] | (data[i + 1] << 8) |
                (data[i + 2] << 16) | (data[i + 3] << 24)));
        }

        private static ulong Read64(byte[] data, int i)
        {
            return Read32(data, i) | ((ulong)Read32(data, i + 4) << 32);
        }

        private static ulong[] LoadSecretWords()
        {
            ulong[] words = new ulong[Secret.Length / 8];
            for (int i = 0; i < words.Length; ++i)
            {
                words[i] = Read64(Secret, i * 8);
            }

            return words;
        }

        private static void WriteBigEndian(byte[] output, int offset, ulong value)
        {
            for (int i = 7; i >= 0; --i)
            {
                output[offset + i] = unchecked((byte)value);
                value >>= 8;
            }
        }
    }
}
