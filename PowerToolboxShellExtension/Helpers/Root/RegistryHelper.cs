using PowerToolboxShellExtension.Extensions.Registry;
using PowerToolboxShellExtension.WindowsAPI.PInvoke.Advapi32;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices.Marshalling;
using System.Text;

// 抑制 CA1806 警告
#pragma warning disable CA1806

namespace PowerToolboxShellExtension.Helpers.Root
{
    /// <summary>
    /// 注册表读取辅助类
    /// </summary>
    internal static class RegistryHelper
    {
        private const int ErrorMoreData = 234;
        private const int ErrorNoMoreItems = 259;

        // Win32 把预定义的 HKEY 定义为先转为有符号 LONG，再扩展到指针宽度。
        // 保留原项目的 nuint 声明，在调用处还原该转换，兼顾 x86、x64 和 ARM64。
        private static readonly nuint CurrentUser = unchecked((nuint)(int)ReservedKeyHandles.HKEY_CURRENT_USER);

        /// <summary>
        /// 读取当前用户注册表中的一个值。缺失、类型不匹配或读取失败时返回 default。
        /// </summary>
        internal static T ReadRegistryKey<T>(string rootKey, string key)
        {
            try
            {
                // 空子键会使 RegOpenKeyEx 返回预定义根句柄。这里只接受实际的子键，
                // 这样 finally 释放的一定是当前调用成功打开且由本方法负责的句柄。
                if (string.IsNullOrEmpty(rootKey) || Advapi32Library.RegOpenKeyEx(CurrentUser, rootKey, 0, REGSAM.KEY_QUERY_VALUE, out nuint hKey) is not 0)
                {
                    return default;
                }

                try
                {
                    int length = 0;
                    if (Advapi32Library.RegQueryValueEx(hKey, key, 0, out _, null, ref length) is not 0)
                    {
                        return default;
                    }

                    // 菜单配置可能恰好在查询大小和读取内容之间被主程序更新。
                    // ERROR_MORE_DATA 会返回所需字节数，最多再试两次，避免阻塞资源管理器。
                    for (int attempt = 0; attempt < 3 && length >= 0; attempt++)
                    {
                        // 即使值为空也传入有效缓冲区，避免再次进入只查询长度的模式。
                        byte[] data = new byte[length is 0 ? 1 : length];
                        length = data.Length;
                        int result = Advapi32Library.RegQueryValueEx(hKey, key, 0, out REG_VALUE_TYPE kind, data, ref length);
                        if (result is ErrorMoreData && length > data.Length)
                        {
                            continue;
                        }

                        if (result is not 0 || length < 0 || length > data.Length)
                        {
                            return default;
                        }

                        // 以第二次查询实际返回的类型和长度为准。值缩短时不能把缓冲区尾部一起返回。
                        return DecodeValue<T>(kind, data, length);
                    }
                }
                finally
                {
                    Advapi32Library.RegCloseKey(hKey);
                }
            }
            catch (Exception e)
            {
                ExceptionAsVoidMarshaller.ConvertToUnmanaged(e);
            }

            return default;
        }

        /// <summary>
        /// 按 RegQueryValueExW 返回的有效字节数解码。保留原有的注册表类型和泛型调用方式。
        /// </summary>
        private static T DecodeValue<T>(REG_VALUE_TYPE kind, byte[] data, int length)
        {
            object value;
            switch (kind)
            {
                case REG_VALUE_TYPE.REG_SZ:
                case REG_VALUE_TYPE.REG_EXPAND_SZ:
                case REG_VALUE_TYPE.REG_MULTI_SZ:
                    // W 版 API 的数据长度按字节计，字符串内容按 UTF-16 编码。
                    // 遇到不完整的代码单元直接放弃，避免把错误文本用作菜单命令路径。
                    if ((length & 1) is not 0)
                    {
                        return default;
                    }

                    string text = Encoding.Unicode.GetString(data, 0, length);
                    if (kind is REG_VALUE_TYPE.REG_MULTI_SZ)
                    {
                        List<string> items = [];
                        int start = 0;
                        while (start < text.Length)
                        {
                            int end = text.IndexOf('\0', start);
                            if (end == start)
                            {
                                break; // 空项标记整个序列结束，忽略后面的填充内容。
                            }
                            if (end < 0)
                            {
                                items.Add(text[start..]); // 缺少终止符时仍保留最后一项。
                                break;
                            }

                            items.Add(text[start..end]);
                            start = end + 1;
                        }
                        value = items.ToArray();
                    }
                    else
                    {
                        // RegQueryValueExW 不保证末尾有空字符。只有找到终止符才截断，
                        // 否则空字符串会越界，不带终止符的程序路径也会丢掉最后一个字符。
                        int end = text.IndexOf('\0');
                        if (end >= 0)
                        {
                            text = text[..end];
                        }
                        value = kind is REG_VALUE_TYPE.REG_EXPAND_SZ ? Environment.ExpandEnvironmentVariables(text) : text;
                    }
                    break;

                case REG_VALUE_TYPE.REG_BINARY:
                    if (length != data.Length)
                    {
                        Array.Resize(ref data, length);
                    }
                    value = data;
                    break;

                case REG_VALUE_TYPE.REG_DWORD:
                case REG_VALUE_TYPE.REG_DWORD_BIG_ENDIAN:
                    if (length is not 4)
                    {
                        return default;
                    }

                    // 两种字节序都返回解码后的整数。菜单开关允许 bool?，缺失和值为零需要区分。
                    int number = kind is REG_VALUE_TYPE.REG_DWORD ? data[0] | (data[1] << 8) | (data[2] << 16) | (data[3] << 24) : data[3] | (data[2] << 8) | (data[1] << 16) | (data[0] << 24);
                    value = typeof(T) == typeof(bool) || typeof(T) == typeof(bool?) ? number is not 0 : number;
                    break;

                case REG_VALUE_TYPE.REG_QWORD:
                    if (length is not 8)
                    {
                        return default;
                    }

                    // 从高字节向低字节组合，整个移位过程使用 64 位整数，以保留最高位。
                    long number64 = 0;
                    for (int index = 7; index >= 0; index--)
                    {
                        number64 = (number64 << 8) | data[index];
                    }
                    value = number64;
                    break;

                default:
                    return default;
            }

            // 旧配置的类型可能与新菜单定义不同，单个不匹配的值按缺失处理。
            return value is T typedValue ? typedValue : default;
        }

        /// <summary>
        /// 枚举当前注册表项的直接子项，关闭父句柄后再递归读取各子项。
        /// </summary>
        internal static RegistryEnumKeyItem EnumSubKey(string rootKey)
        {
            RegistryEnumKeyItem item = new();

            try
            {
                List<string> subKeys = [];
                if (string.IsNullOrEmpty(rootKey) ||
                    Advapi32Library.RegOpenKeyEx(CurrentUser, rootKey, 0, REGSAM.KEY_ENUMERATE_SUB_KEYS, out nuint hKey) is not 0)
                {
                    return item;
                }

                try
                {
                    // 单个注册表子键名最长 255 个字符，另外留出一个终止符的位置。
                    char[] name = new char[256];
                    for (int index = 0; ; index++)
                    {
                        // 输入是字符容量，输出是本次返回的字符数。每次枚举前必须重置容量，
                        // 否则短名称后面的长名称可能因缓冲区不足而读取失败。
                        int length = name.Length;
                        int result = Advapi32Library.RegEnumKeyEx(hKey, index, name, ref length, null, null, null, null);
                        if (result is ErrorNoMoreItems)
                        {
                            item.RootKey = rootKey;
                            break;
                        }

                        // 访问被拒绝、键已删除等错误无法靠重复读取同一索引消除。
                        // 放弃本层不完整的快照，避免把部分菜单误判为完整的唯一根菜单。
                        if (result is not 0 || length <= 0 || length >= name.Length)
                        {
                            return item;
                        }

                        subKeys.Add(new string(name, 0, length));
                    }
                }
                finally
                {
                    // 包括枚举失败和提前返回，每次成功打开都只关闭一次。
                    Advapi32Library.RegCloseKey(hKey);
                }

                foreach (string subKey in subKeys)
                {
                    // 注册表层级只用反斜杠连接，不把子键名当作磁盘根路径解析。
                    RegistryEnumKeyItem child = EnumSubKey(rootKey + "\\" + subKey);
                    if (child.RootKey is not null)
                    {
                        item.SubRegistryKeyList.Add(child);
                    }
                }
            }
            catch (Exception e)
            {
                ExceptionAsVoidMarshaller.ConvertToUnmanaged(e);
            }

            return item;
        }
    }
}
