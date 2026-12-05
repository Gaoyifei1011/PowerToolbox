using System;
using System.IO;
using System.IO.Compression;
using System.Threading;
using System.Threading.Tasks;

namespace PowerToolbox.Extensions.BarCodeGenerator
{
    public sealed class ZLibStream : Stream
    {
        private const int BufferSize = 8192;
        private const uint AdlerBase = 65521;

        private DeflateStream _deflateStream;
        private readonly Stream _baseStream;
        private readonly CompressionMode _mode;
        private readonly bool _leaveOpen;

        private bool _disposed;
        private bool _checksumVerified;

        private uint _adlerA = 1;
        private uint _adlerB;

        private uint _expectedAdler;

        /// <summary>
        /// 使用指定的流和压缩模式初始化 ZLibStream。
        /// </summary>
        public ZLibStream(Stream stream, CompressionMode mode) : this(stream, mode, false)
        {
        }

        /// <summary>
        /// 使用指定的流、压缩模式和流释放选项初始化 ZLibStream。
        /// </summary>
        public ZLibStream(Stream stream, CompressionMode mode, bool leaveOpen)
        {
            if (stream is null)
            {
                throw new ArgumentNullException(nameof(stream));
            }

            if (mode is not CompressionMode.Compress && mode is not CompressionMode.Decompress)
            {
                throw new ArgumentOutOfRangeException(nameof(mode));
            }

            if (mode is CompressionMode.Compress && !stream.CanWrite)
            {
                throw new ArgumentException("Stream does not support writing.", nameof(stream));
            }

            if (mode is CompressionMode.Decompress && !stream.CanRead)
            {
                throw new ArgumentException("Stream does not support reading.", nameof(stream));
            }

            _baseStream = stream;
            _mode = mode;
            _leaveOpen = leaveOpen;

            if (mode is CompressionMode.Compress)
            {
                InitializeCompression();
            }
            else
            {
                InitializeDecompression();
            }
        }

        /// <summary>
        /// 使用指定的流和压缩级别初始化 ZLibStream。
        /// </summary>
        public ZLibStream(Stream stream, CompressionLevel compressionLevel) : this(stream, compressionLevel, false)
        {
        }

        /// <summary>
        /// 使用指定的流、压缩级别和流释放选项初始化 ZLibStream。
        /// </summary>
        public ZLibStream(Stream stream, CompressionLevel compressionLevel, bool leaveOpen)
        {
            if (stream is null)
            {
                throw new ArgumentNullException(nameof(stream));
            }

            if (!stream.CanWrite)
            {
                throw new ArgumentException("Stream does not support writing.", nameof(stream));
            }

            _baseStream = stream;
            _mode = CompressionMode.Compress;
            _leaveOpen = leaveOpen;

            InitializeCompression(compressionLevel);
        }

        /// <summary>
        /// 获取底层流。
        /// </summary>
        public Stream BaseStream
        {
            get
            {
                ThrowIfClosed();
                return _baseStream;
            }
        }

        /// <summary>
        /// 获取是否支持读取。
        /// </summary>
        public override bool CanRead
        {
            get
            {
                return !_disposed && _deflateStream is not null && _deflateStream.CanRead;
            }
        }

        /// <summary>
        /// 获取是否支持写入。
        /// </summary>
        public override bool CanWrite
        {
            get
            {
                return !_disposed && _deflateStream is not null && _deflateStream.CanWrite;
            }
        }

        /// <summary>
        /// 获取是否支持查找。
        /// </summary>
        public override bool CanSeek
        {
            get { return false; }
        }

        public override long Length
        {
            get { throw new NotSupportedException(); }
        }

        public override long Position
        {
            get { throw new NotSupportedException(); }
            set { throw new NotSupportedException(); }
        }

        private void InitializeCompression()
        {
            InitializeCompression(CompressionLevel.Optimal);
        }

        private void InitializeCompression(CompressionLevel compressionLevel)
        {
            // ZLIB Header。
            // CMF = 0x78：DEFLATE，32KB 窗口。
            // FLG = 0x9C：默认压缩级别。
            _baseStream.WriteByte(0x78);
            _baseStream.WriteByte(0x9C);

            // Framework DeflateStream 生成原始 DEFLATE 数据。
            // leaveOpen 必须为 true，ZLIB 尾部校验值还需要写入底层流。
            _deflateStream = new DeflateStream(_baseStream, compressionLevel, true);
        }

        private void InitializeDecompression()
        {
            // 先读取完整 ZLIB 数据。
            // 避免 DeflateStream 预读 Adler-32 尾部校验数据。
            byte[] compressedData;

            using (MemoryStream memoryStream = new())
            {
                byte[] buffer = new byte[BufferSize];
                int bytesRead;

                while ((bytesRead = _baseStream.Read(buffer, 0, buffer.Length)) > 0)
                {
                    memoryStream.Write(buffer, 0, bytesRead);
                }

                compressedData = memoryStream.ToArray();
            }

            if (compressedData.Length < 6)
            {
                throw new InvalidDataException("Invalid ZLIB data.");
            }

            byte cmf = compressedData[0];
            byte flg = compressedData[1];

            // 检查压缩算法。
            if ((cmf & 0x0F) is not 8)
            {
                throw new InvalidDataException("Unsupported ZLIB compression method.");
            }

            // 检查窗口大小。
            if ((cmf >> 4) > 7)
            {
                throw new InvalidDataException("Invalid ZLIB window size.");
            }

            // 检查 ZLIB Header 校验值。
            if (((cmf << 8) | flg) % 31 is not 0)
            {
                throw new InvalidDataException("Invalid ZLIB header checksum.");
            }

            // 不支持预设字典。
            if ((flg & 0x20) is not 0)
            {
                throw new InvalidDataException("Preset dictionary is not supported.");
            }

            // 获取 Adler-32。
            int checksumOffset = compressedData.Length - 4;

            _expectedAdler =
                ((uint)compressedData[checksumOffset] << 24) |
                ((uint)compressedData[checksumOffset + 1] << 16) |
                ((uint)compressedData[checksumOffset + 2] << 8) |
                compressedData[checksumOffset + 3];

            // ZLIB Header 为 2 字节，Adler-32 为 4 字节。
            int deflateLength = compressedData.Length - 6;

            MemoryStream deflateInput = new(compressedData, 2, deflateLength, false);
            _deflateStream = new DeflateStream(deflateInput, CompressionMode.Decompress);
        }

        public override void Flush()
        {
            ThrowIfClosed();
            _deflateStream.Flush();
        }

        public override Task FlushAsync(CancellationToken cancellationToken)
        {
            ThrowIfClosed();
            return _deflateStream.FlushAsync(cancellationToken);
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            ThrowIfClosed();

            if (_mode is not CompressionMode.Decompress)
            {
                throw new NotSupportedException();
            }

            int bytesRead = _deflateStream.Read(buffer, offset, count);

            if (bytesRead > 0)
            {
                UpdateAdler32(buffer, offset, bytesRead);
            }
            else
            {
                VerifyAdler32();
            }

            return bytesRead;
        }

        public override async Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            ThrowIfClosed();

            if (_mode is not CompressionMode.Decompress)
            {
                throw new NotSupportedException();
            }

            int bytesRead = await _deflateStream.ReadAsync(buffer, offset, count, cancellationToken).ConfigureAwait(false);

            if (bytesRead > 0)
            {
                UpdateAdler32(buffer, offset, bytesRead);
            }
            else
            {
                VerifyAdler32();
            }

            return bytesRead;
        }

        public override void Write(byte[] buffer, int offset, int count)
        {
            ThrowIfClosed();

            if (_mode is not CompressionMode.Compress)
            {
                throw new NotSupportedException();
            }

            _deflateStream.Write(buffer, offset, count);
            UpdateAdler32(buffer, offset, count);
        }

        public override async Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            ThrowIfClosed();

            if (_mode is not CompressionMode.Compress)
            {
                throw new NotSupportedException();
            }

            await _deflateStream.WriteAsync(buffer, offset, count, cancellationToken).ConfigureAwait(false);
            UpdateAdler32(buffer, offset, count);
        }

        public override void WriteByte(byte value)
        {
            byte[] buffer = [value];
            Write(buffer, 0, 1);
        }

        private void UpdateAdler32(byte[] buffer, int offset, int count)
        {
            uint a = _adlerA;
            uint b = _adlerB;

            while (count > 0)
            {
                int blockSize = Math.Min(count, 5552);
                int end = offset + blockSize;

                while (offset < end)
                {
                    a += buffer[offset++];
                    b += a;
                }

                a %= AdlerBase;
                b %= AdlerBase;

                count -= blockSize;
            }

            _adlerA = a;
            _adlerB = b;
        }

        private uint GetAdler32()
        {
            return (_adlerB << 16) | _adlerA;
        }

        private void VerifyAdler32()
        {
            if (_checksumVerified)
            {
                return;
            }

            _checksumVerified = true;

            if (GetAdler32() != _expectedAdler)
            {
                throw new InvalidDataException("ZLIB Adler-32 checksum mismatch.");
            }
        }

        private static void WriteUInt32BigEndian(Stream stream, uint value)
        {
            stream.WriteByte((byte)(value >> 24));
            stream.WriteByte((byte)(value >> 16));
            stream.WriteByte((byte)(value >> 8));
            stream.WriteByte((byte)value);
        }

        public override long Seek(long offset, SeekOrigin origin)
        {
            throw new NotSupportedException();
        }

        public override void SetLength(long value)
        {
            throw new NotSupportedException();
        }

        private void ThrowIfClosed()
        {
            if (_disposed || _deflateStream is null)
            {
                throw new ObjectDisposedException(nameof(ZLibStream));
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (!_disposed)
            {
                try
                {
                    if (disposing && _deflateStream is not null)
                    {
                        // 先释放 DeflateStream，确保压缩数据完整写入。
                        _deflateStream.Dispose();
                        _deflateStream = null;

                        if (_mode is CompressionMode.Compress)
                        {
                            // 最后写入 ZLIB Adler-32。
                            WriteUInt32BigEndian(_baseStream, GetAdler32());
                        }
                    }
                }
                finally
                {
                    _disposed = true;

                    if (disposing && !_leaveOpen)
                    {
                        _baseStream.Dispose();
                    }
                }
            }

            base.Dispose(disposing);
        }
    }
}
