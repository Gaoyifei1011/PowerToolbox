using Microsoft.Win32;
using System;
using System.Diagnostics;
using ThemeSwitch.Services.Root;

namespace ThemeSwitch.Helpers.Root
{
    /// <summary>
    /// 注册表读取辅助类
    /// </summary>
    internal static class RegistryHelper
    {
        // 保留原有根键限制。根键由调用方持有，辅助类只负责释放自己打开或创建的子键。
        private static bool IsSupportedRoot(RegistryKey rootRegistryKey)
        {
            return rootRegistryKey is not null &&
                (Equals(rootRegistryKey, Registry.ClassesRoot) || Equals(rootRegistryKey, Registry.CurrentConfig) ||
                 Equals(rootRegistryKey, Registry.CurrentUser) || Equals(rootRegistryKey, Registry.LocalMachine) ||
                 Equals(rootRegistryKey, Registry.PerformanceData) || Equals(rootRegistryKey, Registry.Users));
        }

        /// <summary>
        /// 读取注册表指定项的内容
        /// </summary>
        internal static T ReadRegistryKey<T>(RegistryKey rootRegistryKey, string rootKey, string key)
        {
            T value = default;
            try
            {
                // 子键存在但键值缺失、类型转换抛出异常时，也必须及时释放句柄。
                using RegistryKey registryKey = IsSupportedRoot(rootRegistryKey) ? rootRegistryKey.OpenSubKey(rootKey, false) : null;
                if (registryKey?.GetValue(key) is object getValue)
                {
                    // 读取布尔值
                    if (Equals(typeof(T), typeof(bool)) || Equals(typeof(T), typeof(bool?)))
                    {
                        value = (T)(object)Convert.ToBoolean(getValue);
                    }
                    else if (Equals(typeof(T), typeof(int)) || Equals(typeof(T), typeof(int?)))
                    {
                        value = (T)(object)Convert.ToInt32(getValue);
                    }
                    else if (Equals(typeof(T), typeof(uint)) || Equals(typeof(T), typeof(uint?)))
                    {
                        // 注册表通过有符号整数返回原始位模式，最高位为 1 时不能直接做数值转换。
                        value = (T)(object)(getValue is int bits ? unchecked((uint)bits) : Convert.ToUInt32(getValue));
                    }
                    else if (Equals(typeof(T), typeof(long)) || Equals(typeof(T), typeof(long?)))
                    {
                        value = (T)(object)Convert.ToInt64(getValue);
                    }
                    else if (Equals(typeof(T), typeof(ulong)) || Equals(typeof(T), typeof(ulong?)))
                    {
                        // 注册表通过有符号整数返回原始位模式，最高位为 1 时不能直接做数值转换。
                        value = (T)(object)(getValue is long bits ? unchecked((ulong)bits) : Convert.ToUInt64(getValue));
                    }
                    else if (Equals(typeof(T), typeof(string)))
                    {
                        value = (T)(object)Convert.ToString(getValue);
                    }
                    else
                    {
                        value = (T)getValue;
                    }
                }
            }
            catch (Exception e)
            {
                LogService.WriteLog(TraceEventType.Error, nameof(ThemeSwitch), nameof(RegistryHelper), nameof(ReadRegistryKey), 1, e);
            }
            return value;
        }

        /// <summary>
        /// 保存注册表指定项的内容
        /// </summary>
        internal static bool SaveRegistryKey<T>(RegistryKey rootRegistryKey, string rootKey, string key, T value, bool isExpandString = false)
        {
            try
            {
                using RegistryKey registryKey = IsSupportedRoot(rootRegistryKey) ? rootRegistryKey.CreateSubKey(rootKey, true) : null;
                if (registryKey is null)
                {
                    // 没有取得可写子键时不能报告保存成功。
                    return false;
                }
                else
                {
                    // 存储 32 位整数类型或者布尔值
                    if (Equals(typeof(T), typeof(bool)) || Equals(typeof(T), typeof(int)) || Equals(typeof(T), typeof(uint)))
                    {
                        // 使用与注册表类型等宽的整数。无符号值只重解释位模式，保留全部 32 位。
                        int bits = value is uint unsigned ? unchecked((int)unsigned) : Convert.ToInt32(value);
                        registryKey.SetValue(key, bits, RegistryValueKind.DWord);
                    }
                    // 存储 64 位整数类型
                    else if (Equals(typeof(T), typeof(long)) || Equals(typeof(T), typeof(ulong)))
                    {
                        // 使用与注册表类型等宽的整数。无符号值只重解释位模式，保留全部 64 位。
                        long bits = value is ulong unsigned ? unchecked((long)unsigned) : Convert.ToInt64(value);
                        registryKey.SetValue(key, bits, RegistryValueKind.QWord);
                    }
                    // 存储字符串类型
                    else if (Equals(typeof(T), typeof(string)))
                    {
                        registryKey.SetValue(key, value, isExpandString ? RegistryValueKind.ExpandString : RegistryValueKind.String);
                    }
                    // 存储二进制数据
                    else if (Equals(typeof(T), typeof(byte[])))
                    {
                        registryKey.SetValue(key, value, RegistryValueKind.Binary);
                    }
                    // 存储字符串数组
                    else if (Equals(typeof(T), typeof(string[])))
                    {
                        registryKey.SetValue(key, value, RegistryValueKind.MultiString);
                    }
                    // 其他类型
                    else
                    {
                        registryKey.SetValue(key, value);
                    }
                }
                return true;
            }
            catch (Exception e)
            {
                LogService.WriteLog(TraceEventType.Error, nameof(ThemeSwitch), nameof(RegistryHelper), nameof(SaveRegistryKey), 1, e);
                return false;
            }
        }

        /// <summary>
        /// 移除注册表指定项
        /// </summary>

        internal static bool RemoveRegistryKey(RegistryKey rootRegistryKey, string rootKey, string key = null)
        {
            try
            {
                if (!IsSupportedRoot(rootRegistryKey))
                {
                    return false;
                }

                // 删除操作不应创建不存在的子键。删除整棵树时也不需要先持有该子键的句柄。
                if (key is null)
                {
                    rootRegistryKey.DeleteSubKeyTree(rootKey, false);
                }
                else
                {
                    using RegistryKey registryKey = rootRegistryKey.OpenSubKey(rootKey, true);
                    if (registryKey is null)
                    {
                        return false;
                    }
                    registryKey.DeleteValue(key);
                }
                return true;
            }
            catch (Exception e)
            {
                LogService.WriteLog(TraceEventType.Error, nameof(ThemeSwitch), nameof(RegistryHelper), nameof(RemoveRegistryKey), 1, e);
                return false;
            }
        }
    }
}
