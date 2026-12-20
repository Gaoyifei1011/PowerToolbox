using Microsoft.UI.Input;
using System;
using System.Runtime.InteropServices;

namespace PowerToolbox.WindowsAPI.ComTypes
{
    /// <summary>
    /// 静态互作接口，可实现 XAML 与系统输入游标之间的互作性。 此接口由 InputCursor实现。
    /// </summary>
    [ComImport, Guid("AC6F5065-90C4-46CE-BEB7-05E138E54117"), InterfaceType(ComInterfaceType.InterfaceIsIInspectable)]
    internal interface IInputCursorStaticsInterop
    {
        /// <summary>
        /// 从提供的游标句柄创建 InputCursor。
        /// </summary>
        /// <param name="hCursor">游标的句柄。</param>
        /// <param name="result">如果 游标 指定系统游标，则会创建 InputSystemCursor。 否则，复制游标将创建 InputCustomCursor。</param>
        /// <returns>如果函数成功，则返回 ERROR_SUCCESS。 否则，该函数将返回错误代码。</returns>
        [PreserveSig]
        int CreateFromHCursor(nint hCursor, out InputCursor result);
    }
}
