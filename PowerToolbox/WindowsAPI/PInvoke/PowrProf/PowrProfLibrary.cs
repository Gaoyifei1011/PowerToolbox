using System;
using System.Runtime.InteropServices;

// 抑制 CA1401 警告
#pragma warning disable CA1401

namespace PowerToolbox.WindowsAPI.PInvoke.PowrProf
{
    /// <summary>
    /// PowrProf.dll 函数库
    /// </summary>
    internal static class PowrProfLibrary
    {
        private const string PowrProf = "powrProf.dll";

        /// <summary>
        /// 检索有关系统电源功能的信息。
        /// </summary>
        /// <param name="systemPowerCapabilities">指向接收信息的 SYSTEM_POWER_CAPABILITIES 结构的指针。</param>
        /// <returns>如果该函数成功，则返回值为非零值。如果函数失败，则返回值为零。</returns>
        [DllImport(PowrProf, CharSet = CharSet.Unicode, EntryPoint = "GetPwrCapabilities", PreserveSig = true, SetLastError = false)]
        [return: MarshalAs(UnmanagedType.U1)]
        internal static extern bool GetPwrCapabilities(out SYSTEM_POWER_CAPABILITIES systemPowerCapabilities);

        /// <summary>
        /// 为当前用户设置活动电源方案。
        /// </summary>
        /// <param name="UserRootPowerKey">此参数保留供将来使用，必须设置为 NULL。</param>
        /// <param name="SchemeGuid">电源方案的标识符。</param>
        /// <returns>如果调用成功，则返回 ERROR_SUCCESS (零) ;如果调用失败，则返回非零值。</returns>
        [DllImport(PowrProf, CharSet = CharSet.Unicode, EntryPoint = "PowerSetActiveScheme", PreserveSig = true, SetLastError = false)]
        internal static extern uint PowerSetActiveScheme(nint UserRootPowerKey, Guid SchemeGuid);
    }
}
