using System.Runtime.InteropServices;

namespace PowerToolbox.WindowsAPI.PInvoke.KernelAppCore
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct DUMMYSTRUCTNAME
    {
        /// <summary>
        /// 包的修订版本号。
        /// </summary>
        internal ushort Revision;

        /// <summary>
        /// 包的内部版本号。
        /// </summary>
        internal ushort Build;

        /// <summary>
        /// 包的次要版本号。
        /// </summary>
        internal ushort Minor;

        /// <summary>
        /// 包的主版本号。
        /// </summary>
        internal ushort Major;
    }
}
