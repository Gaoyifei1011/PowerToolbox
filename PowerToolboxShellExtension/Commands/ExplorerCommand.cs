using PowerToolboxShellExtension.Extensions.ShellMenu;
using PowerToolboxShellExtension.Helpers.Root;
using PowerToolboxShellExtension.Services.Controls.Settings;
using PowerToolboxShellExtension.Services.Shell;
using PowerToolboxShellExtension.WindowsAPI.ComTypes;
using PowerToolboxShellExtension.WindowsAPI.PInvoke.Shell32;
using PowerToolboxShellExtension.WindowsAPI.PInvoke.Shlwapi;
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Text.RegularExpressions;

// 抑制 CA1822 警告
#pragma warning disable CA1822

namespace PowerToolboxShellExtension.Commands
{
    /// <summary>
    /// 菜单项
    /// </summary>
    [GeneratedComClass, Guid("C169E7D7-21E1-A102-602E-3F3936BEBB58")]
    internal partial class ExplorerCommand(ShellMenuItem shellMenuItem) : IExplorerCommand, IObjectWithSite
    {
        private readonly Guid SID_SFolderView = new("CDE725B0-CCC9-4519-917E-325D72FAB4CE");
        private readonly Guid IID_IUnknown = new("00000000-0000-0000-C000-000000000046");
        private nint site = nint.Zero;

        // 一次扫描原始模板，避免替换后的实际路径中恰好包含另一种占位符而被再次展开。
        [GeneratedRegex("""\{(file|folder|files-split:'([\s\S]*?)'|folders-split:'([\s\S]*?)')\}""", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
        private static partial Regex ParameterRegex { get; }

        private static string ExpandParameters(string template, List<string> files, List<string> folders)
        {
            return ParameterRegex.Replace(template ?? string.Empty, match =>
            {
                string token = match.Groups[1].Value;
                if (string.Equals(token, "file", StringComparison.OrdinalIgnoreCase))
                {
                    return files.Count is 0 ? string.Empty : files[0];
                }
                if (string.Equals(token, "folder", StringComparison.OrdinalIgnoreCase))
                {
                    return folders.Count is 0 ? string.Empty : folders[0];
                }
                return match.Groups[2].Success
                    ? string.Join(match.Groups[2].Value, files)
                    : string.Join(match.Groups[3].Value, folders);
            });
        }

        /// <summary>
        /// 获取背景菜单的目录。虚拟目录、无站点或接口不可用时没有可传递的文件系统路径。
        /// </summary>
        private unsafe string GetBackgroundPath()
        {
            nint providerPtr = 0;
            nint viewPtr = 0;
            nint itemPtr = 0;
            try
            {
                if (site is 0 || Marshal.QueryInterface(site, typeof(WindowsAPI.ComTypes.IServiceProvider).GUID, out providerPtr) < 0 || providerPtr is 0)
                {
                    return null;
                }
                var provider = ComInterfaceMarshaller<WindowsAPI.ComTypes.IServiceProvider>.ConvertToManaged((void*)providerPtr);
                if (provider.QueryService(SID_SFolderView, typeof(IFolderView).GUID, out viewPtr) < 0 || viewPtr is 0)
                {
                    return null;
                }
                IFolderView view = ComInterfaceMarshaller<IFolderView>.ConvertToManaged((void*)viewPtr);
                if (view.GetFolder(typeof(IShellItem).GUID, out itemPtr) < 0 || itemPtr is 0)
                {
                    return null;
                }
                IShellItem item = ComInterfaceMarshaller<IShellItem>.ConvertToManaged((void*)itemPtr);
                return item.GetDisplayName(SIGDN.SIGDN_FILESYSPATH, out string path) is 0 ? path : null;
            }
            finally
            {
                // 每个原生查询成功时都交付一个独立引用，提前返回也要按相反顺序释放。
                if (itemPtr is not 0) Marshal.Release(itemPtr);
                if (viewPtr is not 0) Marshal.Release(viewPtr);
                if (providerPtr is not 0) Marshal.Release(providerPtr);
            }
        }

        /// <summary>
        /// 根菜单标题
        /// </summary>
        public int GetTitle(IShellItemArray psiItemArray, out string ppszName)
        {
            if (shellMenuItem is not null)
            {
                ppszName = shellMenuItem.MenuTitleText;
                return 0;
            }
            else
            {
                ppszName = string.Empty;
                return unchecked((int)0x80004001);
            }
        }

        /// <summary>
        /// 根菜单图标路径
        /// </summary>
        public int GetIcon(IShellItemArray psiItemArray, out string ppszIcon)
        {
            if (shellMenuItem is not null)
            {
                // 是否使用图标
                if (shellMenuItem.UseIcon)
                {
                    // 是否使用应用程序图标
                    if (shellMenuItem.UseProgramIcon)
                    {
                        if (File.Exists(shellMenuItem.MenuProgramPath))
                        {
                            ppszIcon = shellMenuItem.MenuProgramPath;
                            return 0;
                        }
                        else
                        {
                            ppszIcon = string.Empty;
                            return unchecked((int)0x80004001);
                        }
                    }
                    else
                    {
                        // 是否使用主题图标
                        if (shellMenuItem.UseThemeIcon)
                        {
                            // 浅色主题图标
                            if (ThemeHelper.AppsUseLightTheme)
                            {
                                if (File.Exists(shellMenuItem.LightThemeIconPath))
                                {
                                    ppszIcon = shellMenuItem.LightThemeIconPath;
                                    return 0;
                                }
                                else
                                {
                                    ppszIcon = string.Empty;
                                    return unchecked((int)0x80004001);
                                }
                            }
                            else
                            {
                                // 深色主题图标
                                if (File.Exists(shellMenuItem.DarkThemeIconPath))
                                {
                                    ppszIcon = shellMenuItem.DarkThemeIconPath;
                                    return 0;
                                }
                                else
                                {
                                    ppszIcon = string.Empty;
                                    return unchecked((int)0x80004001);
                                }
                            }
                        }
                        else
                        {
                            // 默认图标
                            if (File.Exists(shellMenuItem.DefaultIconPath))
                            {
                                ppszIcon = shellMenuItem.DefaultIconPath;
                                return 0;
                            }
                            else
                            {
                                ppszIcon = string.Empty;
                                return unchecked((int)0x80004001);
                            }
                        }
                    }
                }
                else
                {
                    ppszIcon = string.Empty;
                    return unchecked((int)0x80004001);
                }
            }
            else
            {
                ppszIcon = string.Empty;
                return unchecked((int)0x80004001);
            }
        }

        /// <summary>
        /// 根菜单工具提示
        /// </summary>
        public int GetToolTip(IShellItemArray psiItemArray, out string ppszInfotip)
        {
            ppszInfotip = string.Empty;
            return unchecked((int)0x80004001);
        }

        /// <summary>
        /// 根菜单命令 ID
        /// </summary>
        public int GetCanonicalName(out Guid pguidCommandName)
        {
            // 以菜单项自身的持久化标识区分不同命令，旧数据缺失时沿用原类标识。
            pguidCommandName = shellMenuItem is not null && shellMenuItem.MenuGuid != Guid.Empty
                ? shellMenuItem.MenuGuid : typeof(ExplorerCommand).GUID;
            return 0;
        }

        /// <summary>
        /// 根菜单命令状态（根据应用设置来决定是否显示菜单）
        /// </summary>
        public unsafe int GetState(IShellItemArray psiItemArray, bool fOkToBeSlow, out EXPCMDSTATE pCmdState)
        {
            if (FileShellMenuService.GetFileShellMenu() && shellMenuItem is not null)
            {
                // Directory\Background
                if (psiItemArray is null)
                {
                    string folderPath = GetBackgroundPath();

                    // 检查点击背景右键菜单是来自桌面的还是普通目录
                    if (!string.IsNullOrEmpty(folderPath))
                    {
                        string standardDesktopPath = Path.GetFullPath(Environment.GetFolderPath(Environment.SpecialFolder.Desktop).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
                        string clickedPath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folderPath));

                        pCmdState = string.Equals(standardDesktopPath, clickedPath, StringComparison.OrdinalIgnoreCase) ? EnumerateMatchFolderDesktop(shellMenuItem) : EnumerateMatchFolderDirectory(shellMenuItem);
                    }
                    else
                    {
                        pCmdState = EXPCMDSTATE.ECS_HIDDEN;
                    }
                }
                // 其他：文件或目录
                else
                {
                    if (psiItemArray.GetCount(out uint count) is 0 && count >= 1 && psiItemArray.GetItemAt(0, out IShellItem shellItem) is 0 &&
                        shellItem is not null && shellItem.GetDisplayName(SIGDN.SIGDN_FILESYSPATH, out string filePath) is 0 && !string.IsNullOrEmpty(filePath))
                    {
                        FileInfo fileInfo = new(filePath);

                        // 选中的第一个是目录
                        if ((fileInfo.Attributes & FileAttributes.Directory) is not 0)
                        {
                            string rootPath = Path.GetPathRoot(filePath);

                            // 相同，为驱动器目录
                            pCmdState = string.Equals(filePath, rootPath, StringComparison.OrdinalIgnoreCase) ? EnumerateMatchFolderDrive(shellMenuItem) : EnumerateMatchFolderDirectory(shellMenuItem);
                        }
                        // 选中的第一个是文件
                        else
                        {
                            pCmdState = EnumerateMatchFile(shellMenuItem, filePath);
                        }
                    }
                    else
                    {
                        pCmdState = EXPCMDSTATE.ECS_HIDDEN;
                    }
                }
            }
            else
            {
                pCmdState = EXPCMDSTATE.ECS_HIDDEN;
            }

            return 0;
        }

        /// <summary>
        /// 根菜单命令响应处理
        /// </summary>
        public unsafe int Invoke(IShellItemArray psiItemArray, nint pbc)
        {
            // 没有子菜单，该菜单可以直接调用命令
            if (shellMenuItem is not null && shellMenuItem.SubShellMenuItemList.Count is 0)
            {
                List<string> fileList = [];
                List<string> folderList = [];
                string workingDirectory = null;
                if (psiItemArray is null)
                {
                    workingDirectory = GetBackgroundPath();
                    if (!string.IsNullOrEmpty(workingDirectory))
                    {
                        folderList.Add(workingDirectory);
                    }
                }
                else if (psiItemArray.GetCount(out uint count) is 0)
                {
                    for (uint index = 0; index < count; index++)
                    {
                        // 虚拟项可能没有 SIGDN_FILESYSPATH，不能把空字符串传给 FileInfo。
                        if (psiItemArray.GetItemAt(index, out IShellItem item) is not 0 || item is null ||
                            item.GetDisplayName(SIGDN.SIGDN_FILESYSPATH, out string path) is not 0 || string.IsNullOrEmpty(path))
                        {
                            continue;
                        }
                        if (Directory.Exists(path))
                        {
                            folderList.Add(path);
                            workingDirectory ??= path;
                        }
                        else if (File.Exists(path))
                        {
                            fileList.Add(path);
                            workingDirectory ??= Path.GetDirectoryName(path);
                        }
                    }
                }

                if (string.IsNullOrEmpty(workingDirectory))
                {
                    return unchecked((int)0x80004005);
                }

                // 混选时分别获取第一个文件和第一个目录。工作目录仍取首个有效项，
                // 整组选择只执行一次，避免两个路径都存在时启动两次。
                string parameter = ExpandParameters(shellMenuItem.MenuParameter, fileList, folderList);
                nint hwnd = 0;
                if (site is not 0)
                {
                    ShlwapiLibrary.IUnknown_GetWindow(site, out hwnd);
                }
                nint result = Shell32Library.ShellExecute(hwnd, shellMenuItem.IsAlwaysRunAsAdministrator ? "runas" : "open",
                    shellMenuItem.MenuProgramPath, parameter, workingDirectory, 1);
                return result > 32 ? 0 : unchecked((int)0x80004005);
            }
            return 0;
        }

        /// <summary>
        /// 根菜单命令关联标志
        /// </summary>
        public int GetFlags(out EXPCMDFLAGS pFlags)
        {
            if (shellMenuItem is not null)
            {
                pFlags = shellMenuItem.SubShellMenuItemList.Count is 0 ? EXPCMDFLAGS.ECF_DEFAULT : EXPCMDFLAGS.ECF_HASSUBCOMMANDS;
                return 0;
            }
            else
            {
                pFlags = EXPCMDFLAGS.ECF_DEFAULT;
                return unchecked((int)0x80004001);
            }
        }

        /// <summary>
        /// 根菜单子命令遍历
        /// </summary>
        public int EnumSubCommands(out IEnumExplorerCommand ppEnum)
        {
            if (shellMenuItem is not null)
            {
                ExplorerCommand[] subExplorerCommandArray = new ExplorerCommand[shellMenuItem.SubShellMenuItemList.Count];
                for (int index = 0; index < shellMenuItem.SubShellMenuItemList.Count; index++)
                {
                    subExplorerCommandArray[index] = new ExplorerCommand(shellMenuItem.SubShellMenuItemList[index]);
                }

                ppEnum = new EnumExplorerCommand(subExplorerCommandArray);
                return 0;
            }
            else
            {
                ppEnum = new EnumExplorerCommand([]);
                return unchecked((int)0x80004001);
            }
        }

        /// <summary>
        /// 允许容器向对象传递指向其站点接口的指针。
        /// </summary>
        public int SetSite(nint pUnkSite)
        {
            // SetSite(null) 表示断开。更新时先取得新引用，查询失败则保留原站点。
            nint next = 0;
            if (pUnkSite is not 0)
            {
                int status = Marshal.QueryInterface(pUnkSite, IID_IUnknown, out next);
                if (status < 0)
                {
                    return status;
                }
            }
            nint previous = site;
            site = next;
            if (previous is not 0)
            {
                Marshal.Release(previous);
            }
            return 0;
        }

        /// <summary>
        /// 检索使用 SetSite 传递的最新站点。
        /// </summary>
        public int GetSite(in Guid riid, out nint ppvSite)
        {
            if (!site.Equals(nint.Zero))
            {
                // 返回调用者请求的接口，不能固定返回 IUnknown 的虚表。
                return Marshal.QueryInterface(site, riid, out ppvSite);
            }
            else
            {
                ppvSite = nint.Zero;
                return unchecked((int)0x80004005);
            }
        }

        /// <summary>
        /// 枚举子菜单项选项，检查是否有符合桌面目录的选项
        /// </summary>
        private EXPCMDSTATE EnumerateMatchFolderDesktop(ShellMenuItem shellMenuItem)
        {
            if (shellMenuItem.SubShellMenuItemList.Count is 0)
            {
                return shellMenuItem.FolderDesktop ? EXPCMDSTATE.ECS_ENABLED : EXPCMDSTATE.ECS_HIDDEN;
            }
            else
            {
                bool isMatched = false;
                foreach (ShellMenuItem subShellMenuItem in shellMenuItem.SubShellMenuItemList)
                {
                    if (EnumerateMatchFolderDesktop(subShellMenuItem) is EXPCMDSTATE.ECS_ENABLED)
                    {
                        isMatched = true;
                        break;
                    }
                }

                return isMatched ? EXPCMDSTATE.ECS_ENABLED : EXPCMDSTATE.ECS_HIDDEN;
            }
        }

        /// <summary>
        /// 枚举子菜单项选项，检查是否有符合普通目录的选项
        /// </summary>
        private EXPCMDSTATE EnumerateMatchFolderDirectory(ShellMenuItem shellMenuItem)
        {
            if (shellMenuItem.SubShellMenuItemList.Count is 0)
            {
                return shellMenuItem.FolderDirectory ? EXPCMDSTATE.ECS_ENABLED : EXPCMDSTATE.ECS_HIDDEN;
            }
            else
            {
                bool isMatched = false;
                foreach (ShellMenuItem subShellMenuItem in shellMenuItem.SubShellMenuItemList)
                {
                    if (EnumerateMatchFolderDirectory(subShellMenuItem) is EXPCMDSTATE.ECS_ENABLED)
                    {
                        isMatched = true;
                        break;
                    }
                }

                return isMatched ? EXPCMDSTATE.ECS_ENABLED : EXPCMDSTATE.ECS_HIDDEN;
            }
        }

        /// <summary>
        /// 枚举子菜单项选项，检查是否有符合驱动器的选项
        /// </summary>
        private EXPCMDSTATE EnumerateMatchFolderDrive(ShellMenuItem shellMenuItem)
        {
            if (shellMenuItem.SubShellMenuItemList.Count is 0)
            {
                return shellMenuItem.FolderDrive ? EXPCMDSTATE.ECS_ENABLED : EXPCMDSTATE.ECS_HIDDEN;
            }
            else
            {
                bool isMatched = false;
                foreach (ShellMenuItem subShellMenuItem in shellMenuItem.SubShellMenuItemList)
                {
                    if (EnumerateMatchFolderDrive(subShellMenuItem) is EXPCMDSTATE.ECS_ENABLED)
                    {
                        isMatched = true;
                        break;
                    }
                }

                return isMatched ? EXPCMDSTATE.ECS_ENABLED : EXPCMDSTATE.ECS_HIDDEN;
            }
        }

        /// <summary>
        /// 枚举子菜单项选项，检查是否有符合文件的选项
        /// </summary>
        private EXPCMDSTATE EnumerateMatchFile(ShellMenuItem shellMenuItem, string filePath)
        {
            if (shellMenuItem.SubShellMenuItemList.Count is 0)
            {
                // 匹配文件格式
                if (string.Equals(shellMenuItem.MenuFileMatchRule, ShellMenuService.FileMatchRuleCollection[0]))
                {
                    return EXPCMDSTATE.ECS_HIDDEN;
                }
                else if (string.Equals(shellMenuItem.MenuFileMatchRule, ShellMenuService.FileMatchRuleCollection[1]))
                {
                    string[] fileMatchFormatArray = shellMenuItem.MenuFileMatchFormatText.Split('|');

                    bool isMatched = false;
                    string fileName = Path.GetFileName(filePath);
                    foreach (string fileMatchFormat in fileMatchFormatArray)
                    {
                        if (string.Equals(fileName, fileMatchFormat.Trim(), StringComparison.OrdinalIgnoreCase))
                        {
                            isMatched = true;
                            break;
                        }
                    }

                    return isMatched ? EXPCMDSTATE.ECS_ENABLED : EXPCMDSTATE.ECS_HIDDEN;
                }
                else if (string.Equals(shellMenuItem.MenuFileMatchRule, ShellMenuService.FileMatchRuleCollection[2]))
                {
                    string[] fileMatchFormatArray = shellMenuItem.MenuFileMatchFormatText.Split('|');
                    bool isMatched = false;

                    foreach (string fileMatchFormat in fileMatchFormatArray)
                    {
                        Regex fileMatchRegex = new(fileMatchFormat.Trim());
                        string fileName = Path.GetFileName(filePath);

                        if (fileMatchRegex.IsMatch(fileName))
                        {
                            isMatched = true;
                            break;
                        }
                    }

                    return isMatched ? EXPCMDSTATE.ECS_ENABLED : EXPCMDSTATE.ECS_HIDDEN;
                }
                else if (string.Equals(shellMenuItem.MenuFileMatchRule, ShellMenuService.FileMatchRuleCollection[3]))
                {
                    string[] fileMatchFormatArray = shellMenuItem.MenuFileMatchFormatText.Split('|');
                    bool isMatched = false;
                    string extensionName = Path.GetExtension(filePath);

                    foreach (string fileMatchFormat in fileMatchFormatArray)
                    {
                        if (string.Equals(extensionName, fileMatchFormat.Trim(), StringComparison.OrdinalIgnoreCase))
                        {
                            isMatched = true;
                            break;
                        }
                    }

                    return isMatched ? EXPCMDSTATE.ECS_ENABLED : EXPCMDSTATE.ECS_HIDDEN;
                }
                else if (string.Equals(shellMenuItem.MenuFileMatchRule, ShellMenuService.FileMatchRuleCollection[4]))
                {
                    return EXPCMDSTATE.ECS_ENABLED;
                }
                else
                {
                    return EXPCMDSTATE.ECS_HIDDEN;
                }
            }
            else
            {
                bool isMatched = false;
                foreach (ShellMenuItem subShellMenuItem in shellMenuItem.SubShellMenuItemList)
                {
                    if (EnumerateMatchFile(subShellMenuItem, filePath) is EXPCMDSTATE.ECS_ENABLED)
                    {
                        isMatched = true;
                        break;
                    }
                }

                return isMatched ? EXPCMDSTATE.ECS_ENABLED : EXPCMDSTATE.ECS_HIDDEN;
            }
        }
    }
}
