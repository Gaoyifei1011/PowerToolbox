using System;
using System.IO;
using System.Security.Cryptography;

namespace PowerToolbox.Extensions.Hashing
{
    /// <summary>
    /// GOST R 34.11-94 for .NET Framework 4.0+ | RFC 5831, RFC 4357 §11.2
    /// 下列 S 盒参数来自 RHash。
    ///
    /// GOST R 34.11-94，默认对应 NanaZip 的 GOST94。
    /// 每个并行计算任务应使用独立的实例。
    /// </summary>
    internal sealed class GOST94 : HashAlgorithm
    {
        internal const int BlockSize = 32;
        internal const int DigestSize = 32;

        private static readonly uint[] DefaultTable = BuildTable(
        [
            4, 10,  9,  2, 13,  8,  0, 14,  6, 11,  1, 12,  7, 15,  5,  3,
            14, 11,  4, 12,  6, 13, 15, 10,  2,  3,  8,  1,  0,  7,  5,  9,
            5,  8,  1, 13, 10,  3,  4,  2, 14, 15, 12,  7,  6,  0,  9, 11,
            7, 13, 10,  1,  0,  8,  9, 15, 14,  4,  6, 12, 11,  2,  5,  3,
            6, 12,  7,  1,  5, 15, 13,  8,  4, 10,  9, 14,  0,  3, 11,  2,
            4, 11, 10,  0,  7,  2,  1, 13,  3,  6,  8,  5,  9, 12, 15, 14,
            13, 11,  4,  1,  3, 15,  5,  9,  0, 10, 14,  7,  6,  8,  2, 12,
            1, 15, 13,  0,  5,  7, 10,  4,  9,  2,  3, 14,  6, 11,  8, 12
        ]);

        private static readonly uint[] CryptoProTable = BuildTable(
        [
            10,  4,  5,  6,  8,  1,  3,  7, 13, 12, 14,  0,  9,  2, 11, 15,
            5, 15,  4,  0,  2, 13, 11,  9,  1,  7,  6,  3, 12, 14, 10,  8,
            7, 15, 12, 14,  9,  4,  1,  0,  3, 11,  5,  2,  6, 10,  8, 13,
            4, 10,  7, 12,  0, 15,  2,  8, 14,  1,  6,  5, 13, 11,  9,  3,
            7,  6,  4, 11,  9, 12,  2, 10,  1,  8,  0, 14, 15, 13,  3,  5,
            7,  6,  2,  4, 13,  9, 15,  0, 10,  1,  5, 11,  8, 14, 12,  3,
            13, 14,  4,  1,  7,  0,  5, 10,  3, 12,  8, 15,  6,  2,  9, 11,
            1,  3, 10,  9,  5, 11,  4, 15,  8,  6,  7, 14, 13,  0,  2, 12
        ]);

        // RFC 5831 的 C3 常量，按小端字排列。
        private static readonly uint[] C3 =
        [
            0xFF00FF00U, 0xFF00FF00U, 0x00FF00FFU, 0x00FF00FFU,
            0x00FFFF00U, 0xFF0000FFU, 0x000000FFU, 0xFF00FFFFU
        ];

        private readonly uint[] table;
        private readonly uint[] hash = new uint[8];
        private readonly uint[] sum = new uint[8];
        private readonly byte[] buffer = new byte[BlockSize];
        private int buffered;
        private ulong byteCount;

        // 每个实例复用以下工作区，处理数据块时无需分配临时数组。
        private readonly uint[] message = new uint[8];

        private readonly uint[] u = new uint[8];
        private readonly uint[] v = new uint[8];
        private readonly uint[] key = new uint[8];
        private readonly ushort[] register = new ushort[16 + 12 + 1 + 61];

        /// <summary>
        /// 使用普通 GOST94 的参数集。
        /// </summary>
        internal GOST94() : this(DefaultTable)
        { }

        private GOST94(uint[] substitutionTable)
        {
            table = substitutionTable;
            HashSizeValue = DigestSize * 8;
            Initialize();
        }

        /// <summary>
        /// 对应 NanaZip 单独列出的 GOST94 CryptoPro。
        /// </summary>
        internal static GOST94 CreateCryptoPro()
        {
            return new(CryptoProTable);
        }

        /// <summary>
        /// 显式创建普通版，避免调用基类的默认工厂。
        /// </summary>
        internal new static GOST94 Create()
        {
            return new();
        }

        /// <summary>
        /// 以流方式读取文件，返回 由 64 个小写十六进制字符组成的字符串。
        /// </summary>
        internal static string ComputeFileHex(string filePath)
        {
            using FileStream input = File.OpenRead(filePath);
            using GOST94 algorithm = new();
            return ToHex(algorithm.ComputeHash(input));
        }

        /// <summary>
        /// 按原始摘要的字节顺序输出，无分隔符。
        /// </summary>
        internal static string ToHex(byte[] digest)
        {
            return digest is null ? throw new ArgumentNullException(nameof(digest)) : BitConverter.ToString(digest).Replace("-", "").ToLowerInvariant();
        }

        public override void Initialize()
        {
            State = 0;
            byteCount = 0;
            buffered = 0;
            Array.Clear(hash, 0, hash.Length);
            Array.Clear(sum, 0, sum.Length);
            Array.Clear(buffer, 0, buffer.Length);
        }

        protected override void HashCore(byte[] array, int ibStart, int cbSize)
        {
            byteCount = unchecked(byteCount + (ulong)cbSize);
            if (buffered is not 0)
            {
                int take = Math.Min(BlockSize - buffered, cbSize);
                Buffer.BlockCopy(array, ibStart, buffer, buffered, take);
                buffered += take;
                if (buffered < BlockSize)
                {
                    return;
                }

                ProcessBlock(buffer, 0);
                buffered = 0;
                ibStart += take;
                cbSize -= take;
            }

            while (cbSize >= BlockSize)
            {
                ProcessBlock(array, ibStart);
                ibStart += BlockSize;
                cbSize -= BlockSize;
            }

            if (cbSize is not 0)
            {
                Buffer.BlockCopy(array, ibStart, buffer, 0, cbSize);
                buffered = cbSize;
            }
        }

        protected override byte[] HashFinal()
        {
            // RHash 只填充非空尾块。整块输入和空输入均不追加零块。
            if (buffered is not 0)
            {
                Array.Clear(buffer, buffered, BlockSize - buffered);
                ProcessBlock(buffer, 0);
            }

            // 依次压缩原始位数和模 2^256 的校验和。这两块不参与求和。
            Array.Clear(message, 0, message.Length);
            message[0] = unchecked((uint)(byteCount << 3));
            message[1] = unchecked((uint)(byteCount >> 29));
            Compress(message);
            Compress(sum);

            byte[] result = new byte[DigestSize];
            for (int i = 0; i < 8; i++)
            {
                uint word = hash[i];
                for (int j = 0; j < 4; j++)
                {
                    result[4 * i + j] = unchecked((byte)(word >> (8 * j)));
                }
            }
            return result;
        }

        private void ProcessBlock(byte[] data, int offset)
        {
            ulong carry = 0;
            for (int i = 0; i < 8; i++, offset += 4)
            {
                uint word = (uint)data[offset] | ((uint)data[offset + 1] << 8) | ((uint)data[offset + 2] << 16) | ((uint)data[offset + 3] << 24);
                message[i] = word;
                carry += (ulong)sum[i] + word;
                sum[i] = unchecked((uint)carry);
                carry >>= 32;
            }
            Compress(message);
        }

        private void Compress(uint[] block)
        {
            Array.Copy(hash, u, 8);
            Array.Copy(block, v, 8);

            // 分别生成 4 把密钥，各加密原始 H 中的一个 64 位字。
            for (int part = 0; part < 4; part++)
            {
                if (part is not 0)
                {
                    TransformA(u);
                    if (part is 2)
                    {
                        for (int j = 0; j < 8; j++)
                        {
                            u[j] ^= C3[j];
                        }
                    }
                    TransformA(v);
                    TransformA(v);
                }
                PermuteKey();
                EncryptPair(part * 2);
            }

            // RFC 5831 §5.3，PSI^61(H XOR PSI(M XOR PSI^12(S)))。
            // 以滑动窗口代替每次移动 16 个元素。
            AdvancePsi(0, 12);
            XorWindow(12, block);
            AdvancePsi(12, 1);
            XorWindow(13, hash);
            AdvancePsi(13, 61);
            for (int i = 0; i < 8; i++)
            {
                int p = 74 + 2 * i;
                hash[i] = register[p] | ((uint)register[p + 1] << 16);
            }
        }

        private static void TransformA(uint[] words)
        {
            uint lo = words[0] ^ words[2];
            uint hi = words[1] ^ words[3];
            for (int i = 0; i < 6; i++)
            {
                words[i] = words[i + 2];
            }

            words[6] = lo;
            words[7] = hi;
        }

        /// <summary>
        /// P(U XOR V)，把四个 64 位字中同一位置的字节组成一个 32 位轮密钥。
        /// </summary>
        private void PermuteKey()
        {
            for (int i = 0; i < 2; i++)
            {
                uint a = u[i] ^ v[i];
                uint b = u[i + 2] ^ v[i + 2];
                uint c = u[i + 4] ^ v[i + 4];
                uint d = u[i + 6] ^ v[i + 6];
                for (int j = 0; j < 4; j++)
                {
                    int shift = j * 8;
                    key[i * 4 + j] = ((a >> shift) & 255U)
                        | (((b >> shift) & 255U) << 8)
                        | (((c >> shift) & 255U) << 16)
                        | ((d >> shift) << 24);
                }
            }
        }

        /// <summary>
        /// GOST 28147-89 共 32 轮，前三组正序，最后一组逆序。
        /// </summary>
        private void EncryptPair(int index)
        {
            unchecked
            {
                uint right = hash[index];
                uint left = hash[index + 1];
                for (int pass = 0; pass < 3; pass++)
                {
                    for (int j = 0; j < 8; j += 2)
                    {
                        left ^= Round(right + key[j]);
                        right ^= Round(left + key[j + 1]);
                    }
                }
                for (int j = 7; j > 0; j -= 2)
                {
                    left ^= Round(right + key[j]);
                    right ^= Round(left + key[j - 1]);
                }

                int p = 2 * index;
                register[p] = (ushort)left;
                register[p + 1] = (ushort)(left >> 16);
                register[p + 2] = (ushort)right;
                register[p + 3] = (ushort)(right >> 16);
            }
        }

        private uint Round(uint x)
        {
            return table[x & 255U] | table[256 + ((x >> 8) & 255U)]
                | table[512 + ((x >> 16) & 255U)] | table[768 + (x >> 24)];
        }

        /// <summary>
        /// 每两个 4 位 S 盒合为一个字节查表，同时预计算循环左移 11 位。
        /// </summary>
        private static uint[] BuildTable(byte[] boxes)
        {
            uint[] result = new uint[4 * 256];
            for (int group = 0; group < 4; group++)
            {
                int row = group * 32;
                for (int i = 0; i < 256; i++)
                {
                    uint value = (uint)(boxes[row + (i & 15)] | (boxes[row + 16 + (i >> 4)] << 4));
                    value <<= 8 * group;
                    result[group * 256 + i] = (value << 11) | (value >> 21);
                }
            }
            return result;
        }

        private void AdvancePsi(int start, int count)
        {
            for (int i = start; i < start + count; i++)
            {
                register[i + 16] = (ushort)(register[i] ^ register[i + 1] ^ register[i + 2]
                    ^ register[i + 3] ^ register[i + 12] ^ register[i + 15]);
            }
        }

        private void XorWindow(int start, uint[] words)
        {
            for (int i = 0; i < 8; i++)
            {
                register[start + 2 * i] ^= unchecked((ushort)words[i]);
                register[start + 2 * i + 1] ^= (ushort)(words[i] >> 16);
            }
        }
    }
}
