using System;
using System.Security.Cryptography;

namespace PowerToolbox.Extensions.Hashing
{
    /// <summary>
    /// GOST R 34.11-2012 (Streebog-256) | .NET Framework 4.0+
    /// 参数及算法见 https://www.rfc-editor.org/rfc/rfc6986#section-6
    ///
    /// GOST12-256 文件校验。返回 32 字节，顺序与 NanaZip / RHash 一致。
    /// 同一实例支持顺序复用，并发计算请为每个任务单独创建实例。
    /// </summary>
    internal sealed class GOST12_256 : HashAlgorithm
    {
        private const int BlockSize = 64;
        private const int Words = 8;

        // 所有 512 位向量均按小端顺序存放，索引 0 表示最低 64 位。
        private static readonly ulong[] Zero = new ulong[Words];

        private static readonly ulong[] Table = BuildTable();

        // RFC 6986 §6.5。每个常量占 8 个 ulong，低位在前。
        private static readonly ulong[] RoundConstants =
        [
            0xDD806559F2A64507UL, 0x05767436CC744D23UL, 0xA2422A08A460D315UL, 0x4B7CE09192676901UL,
            0x714EB88D7585C4FCUL, 0x2F6A76432E45D016UL, 0xEBCB2F81C0657C1FUL, 0xB1085BDA1ECADAE9UL,

            0xE679047021B19BB7UL, 0x55DDA21BD7CBCD56UL, 0x5CB561C2DB0AA7CAUL, 0x9AB5176B12D69958UL,
            0x61D55E0F16B50131UL, 0xF3FEEA720A232B98UL, 0x4FE39D460F70B5D7UL, 0x6FA3B58AA99D2F1AUL,

            0x991E96F50ABA0AB2UL, 0xC2B6F443867ADB31UL, 0xC1C93A376062DB09UL, 0xD3E20FE490359EB1UL,
            0xF2EA7514B1297B7BUL, 0x06F15E5F529C1F8BUL, 0x0A39FC286A3D8435UL, 0xF574DCAC2BCE2FC7UL,

            0x220CBEBC84E3D12EUL, 0x3453EAA193E837F1UL, 0xD8B71333935203BEUL, 0xA9D72C82ED03D675UL,
            0x9D721CAD685E353FUL, 0x488E857E335C3C7DUL, 0xF948E1A05D71E4DDUL, 0xEF1FDFB3E81566D2UL,

            0x601758FD7C6CFE57UL, 0x7A56A27EA9EA63F5UL, 0xDFFF00B723271A16UL, 0xBFCD1747253AF5A3UL,
            0x359E35D7800FFFBDUL, 0x7F151C1F1686104AUL, 0x9A3F410C6CA92363UL, 0x4BEA6BACAD474799UL,

            0xFA68407A46647D6EUL, 0xBF71C57236904F35UL, 0x0AF21F66C2BEC6B6UL, 0xCFFAA6B71C9AB7B4UL,
            0x187F9AB49AF08EC6UL, 0x2D66C4F95142A46CUL, 0x6FA4C33B7A3039C0UL, 0xAE4FAEAE1D3AD3D9UL,

            0x8886564D3A14D493UL, 0x3517454CA23C4AF3UL, 0x06476983284A0504UL, 0x0992ABC52D822C37UL,
            0xD3473E33197A93C9UL, 0x399EC6C7E6BF87C9UL, 0x51AC86FEBF240954UL, 0xF4C70E16EEAAC5ECUL,

            0xA47F0DD4BF02E71EUL, 0x36ACC2355951A8D9UL, 0x69D18D2BD1A5C42FUL, 0xF4892BCB929B0690UL,
            0x89B4443B4DDBC49AUL, 0x4EB7F8719C36DE1EUL, 0x03E7AA020C6E4141UL, 0x9B1F5B424D93C9A7UL,

            0x7261445183235ADBUL, 0x0E38DC92CB1F2A60UL, 0x7B2B8A9AA6079C54UL, 0x800A440BDBB2CEB1UL,
            0x3CD955B7E00D0984UL, 0x3A7D3A1B25894224UL, 0x944C9AD8EC165FDEUL, 0x378F5A541631229BUL,

            0x74B4C7FB98459CEDUL, 0x3698FAD1153BB6C3UL, 0x7A1E6C303B7652F4UL, 0x9FE76702AF69334BUL,
            0x1FFFE18A1B336103UL, 0x8941E71CFF8A78DBUL, 0x382AE548B2E4F3F3UL, 0xABBEDEA680056F52UL,

            0x6BCAA4CD81F32D1BUL, 0xDEA2594AC06FD85DUL, 0xEFBACD1D7D476E98UL, 0x8A1D71EFEA48B9CAUL,
            0x2001802114846679UL, 0xD8FA6BBBEBAB0761UL, 0x3002C6CD635AFE94UL, 0x7BCD9ED0EFC889FBUL,

            0x48BC924AF11BD720UL, 0xFAF417D5D9B21B99UL, 0xE71DA4AA88E12852UL, 0x5D80EF9D1891CC86UL,
            0xF82012D430219F9BUL, 0xCDA43C32BCDF1D77UL, 0xD21380B00449B17AUL, 0x378EE767F11631BAUL
        ];

        private readonly ulong[] h = new ulong[Words];
        private readonly ulong[] bitCount = new ulong[Words];
        private readonly ulong[] sigma = new ulong[Words];
        private readonly ulong[] message = new ulong[Words];
        private readonly ulong[] key = new ulong[Words];
        private readonly ulong[] state = new ulong[Words];
        private readonly byte[] buffer = new byte[BlockSize];
        private int buffered;

        internal GOST12_256()
        {
            HashSizeValue = 256;
            Initialize();
        }

        internal new static GOST12_256 Create()
        {
            return new();
        }

        public override void Initialize()
        {
            ClearState();
            // 256 位版本的初始向量由 64 个 0x01 字节组成。
            for (int i = 0; i < Words; i++)
            {
                h[i] = 0x0101010101010101UL;
            }

            State = 0;
        }

        protected override void HashCore(byte[] array, int ibStart, int cbSize)
        {
            if (buffered is not 0)
            {
                int take = Math.Min(BlockSize - buffered, cbSize);
                Buffer.BlockCopy(array, ibStart, buffer, buffered, take);
                buffered += take;
                if (buffered < BlockSize)
                {
                    return;
                }

                ProcessBlock(buffer, 0, 512);
                buffered = 0;
                ibStart += take;
                cbSize -= take;
            }

            while (cbSize >= BlockSize)
            {
                ProcessBlock(array, ibStart, 512);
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
            // 即使输入为空或恰好为整块，也要处理一个带 0x01 标记的尾块。
            buffer[buffered] = 1;
            Array.Clear(buffer, buffered + 1, BlockSize - buffered - 1);
            ProcessBlock(buffer, 0, (ulong)buffered * 8UL);

            Compress(Zero, bitCount);
            Compress(Zero, sigma);

            // 取 h 的高 256 位，按文件校验工具使用的字节顺序写出。
            byte[] digest = new byte[32];
            for (int i = 0; i < digest.Length; i++)
            {
                digest[i] = unchecked((byte)(h[4 + i / 8] >> (8 * (i % 8))));
            }

            return digest;
        }

        private void ProcessBlock(byte[] input, int offset, ulong dataBits)
        {
            for (int i = 0; i < Words; i++, offset += 8)
            {
                message[i] = input[offset]
                    | ((ulong)input[offset + 1] << 8)
                    | ((ulong)input[offset + 2] << 16)
                    | ((ulong)input[offset + 3] << 24)
                    | ((ulong)input[offset + 4] << 32)
                    | ((ulong)input[offset + 5] << 40)
                    | ((ulong)input[offset + 6] << 48)
                    | ((ulong)input[offset + 7] << 56);
            }

            Compress(bitCount, message);
            // 长度只计原始消息位数，累加和则包含填充后的完整分组。
            Add512(bitCount, Zero, dataBits);
            Add512(sigma, message, 0);
        }

        /// <summary>
        /// destination = (destination + value + extra) mod 2^512。
        /// </summary>
        private static void Add512(ulong[] destination, ulong[] value, ulong extra)
        {
            unchecked
            {
                ulong carry = extra;
                for (int i = 0; i < Words; i++)
                {
                    ulong a = destination[i];
                    ulong sum = a + value[i];
                    ulong result = sum + carry;
                    carry = (sum < a || result < sum) ? 1UL : 0UL;
                    destination[i] = result;
                }
            }
        }

        /// <summary>
        /// g_N(h, m) = E(LPS(h XOR N), m) XOR h XOR m。
        /// </summary>
        private void Compress(ulong[] n, ulong[] m)
        {
            LpsXor(h, n, 0, key);
            LpsXor(m, key, 0, state);
            for (int round = 0; round < 12; round++)
            {
                LpsXor(key, RoundConstants, round * Words, key);
                if (round < 11)
                    LpsXor(state, key, 0, state);
            }

            for (int i = 0; i < Words; i++)
                h[i] ^= state[i] ^ key[i] ^ m[i];
        }

        /// <summary>
        /// 全部读完再写入，从而允许原地变换。每一列取 8 个字中同一位置的字节。
        /// </summary>
        private static void LpsXor(ulong[] left, ulong[] right, int offset, ulong[] output)
        {
            ulong x0 = left[0] ^ right[offset];
            ulong x1 = left[1] ^ right[offset + 1];
            ulong x2 = left[2] ^ right[offset + 2];
            ulong x3 = left[3] ^ right[offset + 3];
            ulong x4 = left[4] ^ right[offset + 4];
            ulong x5 = left[5] ^ right[offset + 5];
            ulong x6 = left[6] ^ right[offset + 6];
            ulong x7 = left[7] ^ right[offset + 7];
            ulong[] t = Table;
            unchecked
            {
                for (int i = 0; i < Words; i++)
                {
                    int shift = 8 * i;
                    output[i] = t[(byte)(x0 >> shift)]
                        ^ t[256 + (byte)(x1 >> shift)]
                        ^ t[512 + (byte)(x2 >> shift)]
                        ^ t[768 + (byte)(x3 >> shift)]
                        ^ t[1024 + (byte)(x4 >> shift)]
                        ^ t[1280 + (byte)(x5 >> shift)]
                        ^ t[1536 + (byte)(x6 >> shift)]
                        ^ t[1792 + (byte)(x7 >> shift)];
                }
            }
        }

        /// <summary>
        ///  根据 RFC 6986 §6.2、§6.4 一次性生成 16 KiB 的 S 和 L 联合查找表。
        /// </summary>
        private static ulong[] BuildTable()
        {
            byte[] pi =
            [
                252, 238, 221,  17, 207, 110,  49,  22, 251, 196, 250, 218,  35, 197,   4,  77,
                233, 119, 240, 219, 147,  46, 153, 186,  23,  54, 241, 187,  20, 205,  95, 193,
                249,  24, 101,  90, 226,  92, 239,  33, 129,  28,  60,  66, 139,   1, 142,  79,
                  5, 132,   2, 174, 227, 106, 143, 160,   6,  11, 237, 152, 127, 212, 211,  31,
                235,  52,  44,  81, 234, 200,  72, 171, 242,  42, 104, 162, 253,  58, 206, 204,
                181, 112,  14,  86,   8,  12, 118,  18, 191, 114,  19,  71, 156, 183,  93, 135,
                 21, 161, 150,  41,  16, 123, 154, 199, 243, 145, 120, 111, 157, 158, 178, 177,
                 50, 117,  25,  61, 255,  53, 138, 126, 109,  84, 198, 128, 195, 189,  13,  87,
                223, 245,  36, 169,  62, 168,  67, 201, 215, 121, 214, 246, 124,  34, 185,   3,
                224,  15, 236, 222, 122, 148, 176, 188, 220, 232,  40,  80,  78,  51,  10,  74,
                167, 151,  96, 115,  30,   0,  98,  68,  26, 184,  56, 130, 100, 159,  38,  65,
                173,  69,  70, 146,  39,  94,  85,  47, 140, 163, 165, 125, 105, 213, 149,  59,
                  7,  88, 179,  64, 134, 172,  29, 247,  48,  55, 107, 228, 136, 217, 231, 137,
                225,  27, 131,  73,  76,  63, 248, 254, 141,  83, 170, 144, 202, 216, 133,  97,
                 32, 113, 103, 164,  45,  43,   9,  91, 203, 155,  37, 208, 190, 229, 108,  82,
                 89, 166, 116, 210, 230, 244, 180, 192, 209, 102, 175, 194,  57,  75,  99, 182
            ];

            ulong[] matrix =
            [
                0x8E20FAA72BA0B470UL, 0x47107DDD9B505A38UL, 0xAD08B0E0C3282D1CUL, 0xD8045870EF14980EUL,
                0x6C022C38F90A4C07UL, 0x3601161CF205268DUL, 0x1B8E0B0E798C13C8UL, 0x83478B07B2468764UL,
                0xA011D380818E8F40UL, 0x5086E740CE47C920UL, 0x2843FD2067ADEA10UL, 0x14AFF010BDD87508UL,
                0x0AD97808D06CB404UL, 0x05E23C0468365A02UL, 0x8C711E02341B2D01UL, 0x46B60F011A83988EUL,
                0x90DAB52A387AE76FUL, 0x486DD4151C3DFDB9UL, 0x24B86A840E90F0D2UL, 0x125C354207487869UL,
                0x092E94218D243CBAUL, 0x8A174A9EC8121E5DUL, 0x4585254F64090FA0UL, 0xACCC9CA9328A8950UL,
                0x9D4DF05D5F661451UL, 0xC0A878A0A1330AA6UL, 0x60543C50DE970553UL, 0x302A1E286FC58CA7UL,
                0x18150F14B9EC46DDUL, 0x0C84890AD27623E0UL, 0x0642CA05693B9F70UL, 0x0321658CBA93C138UL,
                0x86275DF09CE8AAA8UL, 0x439DA0784E745554UL, 0xAFC0503C273AA42AUL, 0xD960281E9D1D5215UL,
                0xE230140FC0802984UL, 0x71180A8960409A42UL, 0xB60C05CA30204D21UL, 0x5B068C651810A89EUL,
                0x456C34887A3805B9UL, 0xAC361A443D1C8CD2UL, 0x561B0D22900E4669UL, 0x2B838811480723BAUL,
                0x9BCF4486248D9F5DUL, 0xC3E9224312C8C1A0UL, 0xEFFA11AF0964EE50UL, 0xF97D86D98A327728UL,
                0xE4FA2054A80B329CUL, 0x727D102A548B194EUL, 0x39B008152ACB8227UL, 0x9258048415EB419DUL,
                0x492C024284FBAEC0UL, 0xAA16012142F35760UL, 0x550B8E9E21F7A530UL, 0xA48B474F9EF5DC18UL,
                0x70A6A56E2440598EUL, 0x3853DC371220A247UL, 0x1CA76E95091051ADUL, 0x0EDD37C48A08A6D8UL,
                0x07E095624504536CUL, 0x8D70C431AC02A736UL, 0xC83862965601DD1BUL, 0x641C314B2B8EE083UL
            ];

            ulong[] table = new ulong[8 * 256];
            for (int row = 0; row < 8; row++)
            {
                for (int value = 0; value < 256; value++)
                {
                    ulong word = 0;
                    for (int bit = 0; bit < 8; bit++)
                    {
                        if ((pi[value] & (1 << bit)) is not 0)
                            word ^= matrix[63 - 8 * row - bit];
                    }
                    table[row * 256 + value] = word;
                }
            }
            return table;
        }

        private void ClearState()
        {
            buffered = 0;
            Array.Clear(buffer, 0, buffer.Length);
            Array.Clear(h, 0, Words);
            Array.Clear(bitCount, 0, Words);
            Array.Clear(sigma, 0, Words);
            Array.Clear(message, 0, Words);
            Array.Clear(key, 0, Words);
            Array.Clear(state, 0, Words);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ClearState();
            }

            base.Dispose(disposing);
        }
    }
}
