using System.Runtime.InteropServices;

namespace PowerToolbox.WindowsAPI.PInvoke.KernelAppCore
{
    /// <summary>
    /// 表示包版本信息。
    /// </summary>
    [StructLayout(LayoutKind.Explicit, CharSet = CharSet.Unicode)]
    internal struct PACKAGE_VERSION
    {
        /// <summary>
        /// 以单个整型值表示的包的完整版本号。
        /// </summary>
        [FieldOffset(0)]
        internal ulong Version;

        [FieldOffset(0)]
        internal DUMMYSTRUCTNAME Parts;
    }
}
