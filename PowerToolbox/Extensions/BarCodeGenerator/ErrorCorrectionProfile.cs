using System.Runtime.InteropServices;

namespace PowerToolbox.Extensions.BarCodeGenerator
{
    [StructLayout(LayoutKind.Auto)]
    internal readonly record struct ErrorCorrectionProfile
    {
        internal readonly byte EcCodewordsPerBlock;
        internal readonly byte Group1BlockCount;
        internal readonly byte Group1DataCodewords;
        internal readonly byte Group2BlockCount;
        internal readonly byte Group2DataCodewords;

        internal ErrorCorrectionProfile(
            byte ecCodewordsPerBlock,
            byte group1BlockCount,
            byte group1DataCodewords,
            byte group2BlockCount,
            byte group2DataCodewords)
        {
            EcCodewordsPerBlock = ecCodewordsPerBlock;
            Group1BlockCount = group1BlockCount;
            Group1DataCodewords = group1DataCodewords;
            Group2BlockCount = group2BlockCount;
            Group2DataCodewords = group2DataCodewords;
        }

        internal int DataCodewords => (Group1BlockCount * Group1DataCodewords) + (Group2BlockCount * Group2DataCodewords);
        internal int BlockCount => Group1BlockCount + Group2BlockCount;
        internal int TotalCodewords => (DataCodewords + EcCodewordsPerBlock * BlockCount);
    }
}
