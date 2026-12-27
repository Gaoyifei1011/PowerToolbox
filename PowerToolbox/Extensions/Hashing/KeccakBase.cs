using System;
using System.Security.Cryptography;

namespace PowerToolbox.Extensions.Hashing
{
    internal abstract class KeccakBase : HashAlgorithm
    {
        public const int KeccakB = 1600;
        public const int KeccakNumberOfRounds = 24;
        public const int KeccakLaneSizeInBits = 8 * 8;
        public readonly ulong[] RoundConstants;
        protected ulong[] state = new ulong[5 * 5];  //1600 bits
        protected byte[] buffer;
        protected int buffLength;
        protected int keccakR;

        public int KeccakR
        {
            get
            {
                return keccakR;
            }
            protected set
            {
                keccakR = value;
            }
        }

        public int SizeInBytes
        {
            get
            {
                return KeccakR / 8;
            }
        }

        public int HashByteLength
        {
            get
            {
                return HashSizeValue / 8;
            }
        }

        public override bool CanReuseTransform
        {
            get
            {
                return true;
            }
        }

        // 由 HashAlgorithm.Hash 返回摘要副本，避免调用方直接修改内部缓存。
        public override int HashSize
        {
            get
            {
                return HashSizeValue;
            }
        }

        public override void Initialize()
        {
            // 同一实例再次 ComputeHash 时必须清空上一条消息的内部状态。
            // HashValue 由基类保存，不能在此清空，否则 TransformFinalBlock 后无法读取结果。
            Array.Clear(state, 0, state.Length);
            buffLength = 0;
            State = 0;
        }

        protected KeccakBase(int hashBitLength)
        {
            if (hashBitLength is not 224 && hashBitLength is not 256 && hashBitLength is not 384 && hashBitLength is not 512)
            {
                throw new ArgumentException("hashBitLength must be 224, 256, 384, or 512", "hashBitLength");
            }

            Initialize();
            HashSizeValue = hashBitLength;
            switch (hashBitLength)
            {
                case 224:
                    {
                        KeccakR = 1152;
                        break;
                    }
                case 256:
                    {
                        KeccakR = 1088;
                        break;
                    }
                case 384:
                    {
                        KeccakR = 832;
                        break;
                    }
                case 512:
                    {
                        KeccakR = 576;
                        break;
                    }
            }

            RoundConstants =
            [
                0x0000000000000001UL,
                0x0000000000008082UL,
                0x800000000000808aUL,
                0x8000000080008000UL,
                0x000000000000808bUL,
                0x0000000080000001UL,
                0x8000000080008081UL,
                0x8000000000008009UL,
                0x000000000000008aUL,
                0x0000000000000088UL,
                0x0000000080008009UL,
                0x000000008000000aUL,
                0x000000008000808bUL,
                0x800000000000008bUL,
                0x8000000000008089UL,
                0x8000000000008003UL,
                0x8000000000008002UL,
                0x8000000000000080UL,
                0x000000000000800aUL,
                0x800000008000000aUL,
                0x8000000080008081UL,
                0x8000000000008080UL,
                0x0000000080000001UL,
                0x8000000080008008UL
            ];
        }

        protected ulong ROL(ulong a, int offset)
        {
            return (((a) << ((offset) % KeccakLaneSizeInBits)) ^ ((a) >> (KeccakLaneSizeInBits - ((offset) % KeccakLaneSizeInBits))));
        }

        protected void AddToBuffer(byte[] array, ref int offset, ref int count)
        {
            if (array is null)
            {
                return;
            }

            int amount = Math.Min(count, buffer!.Length - buffLength);
            Buffer.BlockCopy(array, offset, buffer, buffLength, amount);
            offset += amount;
            buffLength += amount;
            count -= amount;
        }

        protected override void HashCore(byte[] array, int ibStart, int cbSize)
        {
            if (ibStart < 0)
            {
                throw new ArgumentOutOfRangeException("ibStart");
            }

            if (cbSize > array.Length)
            {
                throw new ArgumentOutOfRangeException("cbSize");
            }

            if (ibStart + cbSize > array.Length)
            {
                throw new ArgumentOutOfRangeException("ibStart or cbSize");
            }
        }
    }
}
