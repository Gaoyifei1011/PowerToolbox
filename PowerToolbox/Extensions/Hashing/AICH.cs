// AICH 文件根哈希，适用于 .NET Framework 4.5 及以上版本。
// 仅使用框架内置的 SHA-1。单个实例请勿并发使用。
using System;
using System.Collections.Generic;
using System.Security.Cryptography;

namespace PowerToolbox.Extensions.Hashing
{
    /// <summary>
    /// 计算 eMule AICH 根哈希。支持 ComputeHash 和增量 TransformBlock 接口。
    /// 可处理未知长度的流，不要求流支持 Seek。
    /// </summary>
    internal sealed class AICH : HashAlgorithm
    {
        internal const int BlockSize = 180 * 1024;
        internal const int PartSize = 9728000;
        internal const int DigestSize = 20;

        private const int BlocksPerPart = (PartSize + BlockSize - 1) / BlockSize;
        private const string Base32Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        private static readonly byte[] Empty = [];

        // 分片处在左分支或右分支时，内部的块树可能不同。
        private readonly struct PartRoots
        {
            internal readonly byte[] Left;
            internal readonly byte[] Right;

            internal PartRoots(byte[] left, byte[] right)
            {
                Left = left;
                Right = right;
            }
        }

        private readonly SHA1 sha1 = SHA1.Create();
        private readonly List<PartRoots> parts = [];
        private readonly byte[][] blocks = new byte[BlocksPerPart][];
        private readonly byte[] pair = new byte[DigestSize * 2];

        private int blockCount;
        private int bytesInBlock;
        private int bytesInPart;

        internal AICH()
        {
            HashSizeValue = DigestSize * 8;
        }

        internal new static AICH Create()
        {
            return new();
        }

        /// <summary>
        /// 丢弃尚未完成的计算，开始处理新输入。
        /// </summary>
        public override void Initialize()
        {
            sha1.Initialize();
            ResetTree();
            // 基类在 ComputeHash 之后会调用 Initialize，此处须保留 HashValue。
            State = 0;
        }

        private void ResetTree()
        {
            parts.Clear();
            Array.Clear(blocks, 0, blockCount);
            blockCount = 0;
            bytesInBlock = 0;
            bytesInPart = 0;
        }

        protected override void HashCore(byte[] array, int ibStart, int cbSize)
        {
            while (cbSize > 0)
            {
                // 每个完整分片为 52 个 180 KiB 块和 1 个 140 KiB 块。
                int remaining = Math.Min(BlockSize - bytesInBlock, PartSize - bytesInPart);
                int take = Math.Min(cbSize, remaining);

                // 输入输出指向同一段，SHA-1 无需额外复制文件数据。
                sha1.TransformBlock(array, ibStart, take, array, ibStart);
                ibStart += take;
                cbSize -= take;
                bytesInBlock += take;
                bytesInPart += take;

                if (bytesInBlock is BlockSize || bytesInPart is PartSize)
                {
                    FinishBlock();
                }

                if (bytesInPart is PartSize)
                {
                    FinishPart();
                }
            }
        }

        private void FinishBlock()
        {
            sha1.TransformFinalBlock(Empty, 0, 0);
            blocks[blockCount++] = sha1.Hash;
            sha1.Initialize();
            bytesInBlock = 0;
        }

        private void FinishPart()
        {
            // 输入流长度未知。保存两个候选根，最终再按实际位置选取。
            byte[] left = TreeHash(0, blockCount, isLeft: true, partLevel: false);
            byte[] right = TreeHash(0, blockCount, isLeft: false, partLevel: false);
            parts.Add(new(left, right));
            Array.Clear(blocks, 0, blockCount);
            blockCount = 0;
            bytesInPart = 0;
        }

        protected override byte[] HashFinal()
        {
            if (bytesInBlock is not 0)
            {
                FinishBlock();
            }

            // 恰好在块或分片边界结束时，不得再追加空节点。
            if (blockCount is not 0)
            {
                FinishPart();
            }

            byte[] root = parts.Count is 0 ? sha1.ComputeHash(Empty) : TreeHash(0, parts.Count, isLeft: true, partLevel: true);

            ResetTree();
            return root;
        }

        // 先对分片内的块建树，再对文件的所有分片建树。整棵树的根按左分支处理。
        private byte[] TreeHash(int start, int count, bool isLeft, bool partLevel)
        {
            if (count is 1)
            {
                if (!partLevel)
                {
                    return blocks[start];
                }

                PartRoots part = parts[start];
                return isLeft ? part.Left : part.Right;
            }

            // 奇数节点中多出的一个分给父节点所在的那一侧。
            int leftCount = count / 2 + (isLeft ? count % 2 : 0);
            byte[] left = TreeHash(start, leftCount, true, partLevel);
            byte[] right = TreeHash(start + leftCount, count - leftCount, false, partLevel);

            // 两次递归均结束后，才写入共用缓冲区。拼接的是原始摘要字节。
            Buffer.BlockCopy(left, 0, pair, 0, DigestSize);
            Buffer.BlockCopy(right, 0, pair, DigestSize, DigestSize);
            return sha1.ComputeHash(pair);
        }

        /// <summary>
        /// 将 20 字节的根哈希转换为 40 个小写十六进制字符。
        /// </summary>
        internal static string ToHex(byte[] hash)
        {
            ValidateHash(hash);
            const string digits = "0123456789abcdef";
            char[] text = new char[DigestSize * 2];
            for (int i = 0; i < hash.Length; i++)
            {
                text[2 * i] = digits[hash[i] >> 4];
                text[2 * i + 1] = digits[hash[i] & 15];
            }
            return new(text);
        }

        /// <summary>
        /// 返回适用于 ed2k 链接 h= 字段的 32 个字符的全大写 Base32 字符串。
        /// </summary>
        internal static string ToBase32(byte[] hash)
        {
            ValidateHash(hash);
            char[] text = new char[32];
            int pos = 0;
            int bits = 0;
            int buffer = 0;
            foreach (byte value in hash)
            {
                buffer = (buffer << 8) | value;
                bits += 8;
                while (bits >= 5)
                {
                    bits -= 5;
                    text[pos++] = Base32Alphabet[(buffer >> bits) & 31];
                }
                buffer &= (1 << bits) - 1;
            }
            return new(text);
        }

        private static void ValidateHash(byte[] hash)
        {
            if (hash is null)
            {
                throw new ArgumentNullException(nameof(hash));
            }
            if (hash.Length is not DigestSize)
            {
                throw new ArgumentException("AICH 哈希值必须为 20 字节。", nameof(hash));
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                sha1.Dispose();
                ResetTree();
                Array.Clear(pair, 0, pair.Length);
            }
            base.Dispose(disposing);
        }
    }
}
