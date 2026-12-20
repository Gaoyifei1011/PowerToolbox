using Microsoft.UI.Input;
using PowerToolbox.Services.Root;
using PowerToolbox.WindowsAPI.ComTypes;
using PowerToolbox.WindowsAPI.PInvoke.User32;
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;

namespace PowerToolbox.Helpers.Root
{
    /// <summary>
    /// 动态创建透明 InputCursor。
    /// </summary>
    public static class TransparentCursorHelper
    {
        /// <summary>
        /// 返回独立的透明光标。调用方应先解除所有控件对它的引用，再 Dispose。
        /// </summary>
        public static InputCursor Create()
        {
            Size cursorSize = System.Windows.Forms.SystemInformation.CursorSize;
            int width = cursorSize.Width;
            int height = cursorSize.Height;
            if (width <= 0 || height <= 0)
            {
                throw new InvalidOperationException("无法获取系统光标尺寸。");
            }

            // 单色光标每行按 16 位对齐。AND 全 1、XOR 全 0，保留原始屏幕像素。
            int stride = checked(((width + 15) / 16) * 2);
            byte[] andMask = new byte[checked(stride * height)];
            byte[] xorMask = new byte[andMask.Length];
            for (int i = 0; i < andMask.Length; i++)
            {
                andMask[i] = 0xFF;
            }

            nint handle = User32Library.CreateCursor(0, 0, 0, width, height, andMask, xorMask);
            if (handle is 0)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error());
            }

            try
            {
                return FromNativeCursor(handle);
            }
            catch (Exception e)
            {
                LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(TransparentCursorHelper), nameof(Create), 1, e);
                return null;
            }
            finally
            {
                // CreateFromHCursor 对自定义 HCURSOR 创建副本。
                User32Library.DestroyCursor(handle);
            }
        }

        private static InputCursor FromNativeCursor(nint handle)
        {
            // CLR 向 InputCursor 的激活工厂查询自定义接口，工厂包装对象由 CLR 管理。
            IInputCursorStaticsInterop inputCursorStaticsInterop = (IInputCursorStaticsInterop)WindowsRuntimeMarshal.GetActivationFactory(typeof(InputCursor));

            try
            {
                int hr = inputCursorStaticsInterop.CreateFromHCursor(handle, out InputCursor result);
                Marshal.ThrowExceptionForHR(hr);
                return result;
            }
            catch (Exception e)
            {
                LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(TransparentCursorHelper), nameof(FromNativeCursor), 1, e);
                return null;
            }
        }
    }
}
