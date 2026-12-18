using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace PowerToolbox.Extensions.Hashing
{
    /// <summary>
    /// NanaZip 的 BTIH 文件校验值。仅处理输入数据，不解析 .torrent 元数据。
    /// </summary>
    internal sealed class BTIH : HashAlgorithm
    {
        internal const int PieceLength = 16 * 1024;
        private const int DigestSize = 20;
        private const int BlockSize = 1024 * DigestSize;
        private static readonly byte[] EndMarker = [(byte)'e'];

        private readonly SHA1 pieceHasher;
        private readonly SHA1 infoHasher;
        private readonly byte[] piece = new byte[PieceLength];
        private readonly List<byte[]> blocks = [];
        private readonly long? expectedLength;
        private long bytesRead;
        private int buffered;
        private int blockUsed;

        /// <summary>
        /// 适用于 byte[] 或任意流。每个分片暂存 20 字节摘要。
        /// </summary>
        internal BTIH() : this(null) { }

        /// <summary>
        /// 已知本次输入的字节数时使用。可直接写入各分片摘要，内存占用固定。
        /// 从流的当前位置开始计算时，应传入剩余字节数。复用时长度也必须相同。
        /// </summary>
        internal BTIH(long inputLength) : this((long?)inputLength) { }

        private BTIH(long? inputLength)
        {
            if (inputLength < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(inputLength));
            }

            HashSizeValue = DigestSize * 8;
            expectedLength = inputLength;
            pieceHasher = SHA1.Create();
            infoHasher = SHA1.Create();
            if (inputLength.HasValue)
            {
                WriteHeader(inputLength.Value);
            }
        }

        public override void Initialize()
        {
            State = 0;
            bytesRead = 0;
            buffered = 0;
            blockUsed = 0;
            blocks.Clear();
            pieceHasher.Initialize();
            infoHasher.Initialize();

            if (expectedLength.HasValue)
            {
                WriteHeader(expectedLength.Value);
            }
        }

        protected override void HashCore(byte[] array, int ibStart, int cbSize)
        {
            if (expectedLength.HasValue && cbSize > expectedLength.Value - bytesRead)
            {
                throw new CryptographicException("输入数据超过指定的字节数。");
            }

            bytesRead = checked(bytesRead + cbSize);
            while (cbSize > 0)
            {
                // 输入包含完整分片时直接计算，避免复制。
                if (buffered is 0 && cbSize >= PieceLength)
                {
                    AddPiece(array, ibStart, PieceLength);
                    ibStart += PieceLength;
                    cbSize -= PieceLength;
                    continue;
                }

                int take = Math.Min(PieceLength - buffered, cbSize);
                Buffer.BlockCopy(array, ibStart, piece, buffered, take);
                buffered += take;
                ibStart += take;
                cbSize -= take;

                if (buffered is PieceLength)
                {
                    AddPiece(piece, 0, buffered);
                    buffered = 0;
                }
            }
        }

        private void AddPiece(byte[] data, int offset, int count)
        {
            byte[] digest = pieceHasher.ComputeHash(data, offset, count);
            if (expectedLength.HasValue)
            {
                WriteInfo(digest, DigestSize);
                return;
            }

            // 未知长度时，等到 HashFinal 才能确定 pieces 的字节数。
            if (blocks.Count is 0 || blockUsed is BlockSize)
            {
                blocks.Add(new byte[BlockSize]);
                blockUsed = 0;
            }

            Buffer.BlockCopy(digest, 0, blocks[blocks.Count - 1], blockUsed, DigestSize);
            blockUsed += DigestSize;
        }

        private void WriteHeader(long length)
        {
            long count = length / PieceLength;
            if (length % PieceLength is not 0)
            {
                count++;
            }

            // Bencode 字符串长度是所有原始摘要的总字节数。
            string header = "d12:piece lengthi" + PieceLength.ToString(CultureInfo.InvariantCulture) + "e6:pieces" + (count * DigestSize).ToString(CultureInfo.InvariantCulture) + ":";
            byte[] bytes = Encoding.ASCII.GetBytes(header);
            WriteInfo(bytes, bytes.Length);
        }

        private void WriteInfo(byte[] data, int count)
        {
            infoHasher.TransformBlock(data, 0, count, data, 0);
        }

        protected override byte[] HashFinal()
        {
            if (expectedLength.HasValue && bytesRead != expectedLength.Value)
            {
                throw new CryptographicException("输入数据少于指定的字节数。");
            }

            // 空输入和整分片结尾均不追加空分片，尾片按实际长度计算。
            if (buffered > 0)
            {
                AddPiece(piece, 0, buffered);
            }

            if (!expectedLength.HasValue)
            {
                WriteHeader(bytesRead);
                for (int i = 0; i < blocks.Count; i++)
                {
                    WriteInfo(blocks[i], i == blocks.Count - 1 ? blockUsed : BlockSize);
                }
            }

            infoHasher.TransformFinalBlock(EndMarker, 0, EndMarker.Length);
            return infoHasher.Hash;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                pieceHasher.Dispose();
                infoHasher.Dispose();
                Array.Clear(piece, 0, piece.Length);
                blocks.Clear();
            }
            base.Dispose(disposing);
        }
    }
}
