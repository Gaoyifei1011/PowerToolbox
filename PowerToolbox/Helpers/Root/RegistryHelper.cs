using Microsoft.Win32;
using PowerToolbox.Extensions.DataType.Classes;
using PowerToolbox.Services.Root;
using PowerToolbox.WindowsAPI.PInvoke.Advapi32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace PowerToolbox.Helpers.Root
{
    /// <summary>
    /// 注册表读取辅助类
    /// </summary>
    internal static class RegistryHelper
    {
        internal static event EventHandler<string> NotifyKeyValueChanged;

        /// <summary>
        /// 检测注册表项是否存在
        /// </summary>
        internal static bool IsRegistryKeyExisted(RegistryKey rootRegistryKey, string rootKey)
        {
            bool isRegistryKeyExisted = false;
            try
            {
                using RegistryKey subKey = IsSupportedRoot(rootRegistryKey) ? rootRegistryKey.OpenSubKey(rootKey, false) : null;
                isRegistryKeyExisted = subKey is not null;
            }
            catch (Exception e)
            {
                LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(RegistryHelper), nameof(IsRegistryKeyExisted), 1, e);
            }
            return isRegistryKeyExisted;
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
                LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(RegistryHelper), nameof(ReadRegistryKey), 1, e);
            }

            return value;
        }

        /// <summary>
        /// 删除注册表项
        /// </summary>
        internal static void DeleteRegistryKey(RegistryKey rootRegistryKey, string rootKey, bool isCrusive)
        {
            try
            {
                if (IsSupportedRoot(rootRegistryKey))
                {
                    if (isCrusive)
                    {
                        rootRegistryKey.DeleteSubKeyTree(rootKey);
                    }
                    else
                    {
                        rootRegistryKey.DeleteSubKey(rootKey);
                    }
                }
            }
            catch (Exception e)
            {
                LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(RegistryHelper), nameof(DeleteRegistryKey), 1, e);
            }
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
                LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(RegistryHelper), nameof(SaveRegistryKey), 1, e);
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
                LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(RegistryHelper), nameof(RemoveRegistryKey), 1, e);
                return false;
            }
        }

        /// <summary>
        /// 枚举并递归当前注册表项的所有子项
        /// </summary>
        internal static RegistryEnumKeyItem EnumSubKey(RegistryKey rootRegistryKey, string rootKey)
        {
            RegistryEnumKeyItem registryEnumKeyItem = new();

            try
            {
                using RegistryKey registryKey = IsSupportedRoot(rootRegistryKey) ? rootRegistryKey.OpenSubKey(rootKey) : null;
                if (registryKey is not null)
                {
                    // 添加当前项信息
                    registryEnumKeyItem.RootKey = rootKey;

                    // 获取当前项的所有子项列表
                    string[] subKeyArray = registryKey.GetSubKeyNames();

                    // 递归遍历所有子项列表
                    foreach (string subKey in subKeyArray)
                    {
                        registryEnumKeyItem.SubRegistryKeyList.Add(EnumSubKey(rootRegistryKey, Path.Combine(rootKey, subKey)));
                    }
                }
            }
            catch (Exception e)
            {
                LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(RegistryHelper), nameof(EnumSubKey), 1, e);
            }

            return registryEnumKeyItem;
        }

        /// <summary>
        /// 获取当前注册表项的所有值
        /// </summary>
        internal static ReadOnlyCollection<string> GetValueNameCollection(RegistryKey rootRegistryKey, string rootKey)
        {
            List<string> valueNameList = [];

            try
            {
                using RegistryKey registryKey = IsSupportedRoot(rootRegistryKey) ? rootRegistryKey.OpenSubKey(rootKey) : null;
                if (registryKey is not null)
                {
                    string[] valueNameArray = registryKey.GetValueNames();
                    valueNameList.AddRange(valueNameArray);
                }
            }
            catch (Exception e)
            {
                LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(RegistryHelper), nameof(GetValueNameCollection), 1, e);
            }

            return valueNameList.AsReadOnly();
        }

        /// <summary>
        /// 获取当前注册表项的所有子项
        /// </summary>
        internal static ReadOnlyCollection<string> GetSubKeyCollection(RegistryKey rootRegistryKey, string rootKey)
        {
            List<string> valueNameList = [];

            try
            {
                using RegistryKey registryKey = IsSupportedRoot(rootRegistryKey) ? rootRegistryKey.OpenSubKey(rootKey) : null;
                if (registryKey is not null)
                {
                    string[] valueNameArray = registryKey.GetSubKeyNames();
                    valueNameList.AddRange(valueNameArray);
                }
            }
            catch (Exception e)
            {
                LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(RegistryHelper), nameof(GetSubKeyCollection), 1, e);
            }

            return valueNameList.AsReadOnly();
        }

        /// <summary>
        /// 添加注册表监控
        /// </summary>
        internal static bool MonitorRegistryValueChange(RegistryKey rootRegistryKey, string rootKey)
        {
            RegistryKey registryKey = null;
            ManualResetEvent changed = null;
            try
            {
                registryKey = IsSupportedRoot(rootRegistryKey) ? rootRegistryKey.OpenSubKey(rootKey, false) : null;
                if (registryKey is null)
                {
                    return false;
                }

                changed = new(false);
                int result = Advapi32Library.RegNotifyChangeKeyValue(registryKey.Handle.DangerousGetHandle(), true,
                    REG_NOTIFY_FILTER.REG_NOTIFY_CHANGE_LAST_SET | REG_NOTIFY_FILTER.REG_NOTIFY_THREAD_AGNOSTIC,
                    changed.SafeWaitHandle.DangerousGetHandle(), true);
                if (result is not 0)
                {
                    // 原生注册失败时事件不会被置位，不能再注册一个无限期等待。
                    throw new System.ComponentModel.Win32Exception(result);
                }

                // 仅触发一次。注册成功后由回调持有并释放两个句柄，不把被监听事件再用作注销完成事件。
                ThreadPool.RegisterWaitForSingleObject(changed, (state, timeout) =>
                {
                    registryKey.Dispose();
                    changed.Dispose();
                    NotifyKeyValueChanged?.Invoke(null, rootKey);
                }, null, Timeout.Infinite, true);
                return true;
            }
            catch (Exception e)
            {
                registryKey?.Dispose();
                changed?.Dispose();
                LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(RegistryHelper), nameof(MonitorRegistryValueChange), 1, e);
                return false;
            }
        }

        /// <summary>
        /// 保留原有根键限制。根键由调用方持有，辅助类只负责释放自己打开或创建的子键
        /// </summary>
        private static bool IsSupportedRoot(RegistryKey rootRegistryKey)
        {
            return rootRegistryKey is not null &&
                (Equals(rootRegistryKey, Registry.ClassesRoot) || Equals(rootRegistryKey, Registry.CurrentConfig) ||
                 Equals(rootRegistryKey, Registry.CurrentUser) || Equals(rootRegistryKey, Registry.LocalMachine) ||
                 Equals(rootRegistryKey, Registry.PerformanceData) || Equals(rootRegistryKey, Registry.Users));
        }
    }
}
