namespace PowerToolbox.Extensions.Hashing
{
    // 分片处在左分支或右分支时，内部的块树可能不同。
    internal readonly struct PartRoots
    {
        internal readonly byte[] Left;
        internal readonly byte[] Right;

        internal PartRoots(byte[] left, byte[] right)
        {
            Left = left;
            Right = right;
        }
    }
}
