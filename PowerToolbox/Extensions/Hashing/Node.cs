namespace PowerToolbox.Extensions.Hashing
{
    internal struct Node
    {
        internal ulong A, B, C;

        internal readonly void WriteTo(byte[] target, int offset)
        {
            WriteUInt64(target, offset, A);
            WriteUInt64(target, offset + 8, B);
            WriteUInt64(target, offset + 16, C);
        }

        private static void WriteUInt64(byte[] data, int offset, ulong value)
        {
            for (int i = 0; i < 8; i++)
            {
                data[offset + i] = unchecked((byte)value);
                value >>= 8;
            }
        }
    }
}
