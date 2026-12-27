using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Navigation;
using PowerToolbox.Extensions.DataType.Classes;
using PowerToolbox.Extensions.DataType.Enums;
using PowerToolbox.Models;
using PowerToolbox.Services.Root;
using PowerToolbox.Views.Windows;
using PowerToolbox.WindowsAPI.PInvoke.Kernel32;
using PowerToolbox.WindowsAPI.PInvoke.FirewallAPI;
using PowerToolbox.WindowsAPI.PInvoke.Shlwapi;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;

// 抑制 CA1806，CA1822，IDE0060 警告
#pragma warning disable CA1806,CA1822,IDE0060

namespace PowerToolbox.Views.Pages
{
    /// <summary>
    /// 网络回环管理页面
    /// </summary>
    internal sealed partial class LoopbackManagerPage : Page, INotifyPropertyChanged
    {
        #region 第一部分：常量、资源与状态字段

        private readonly string LoopbackCountInfoString = ResourceService.LoopbackManagerResource.GetString("LoopbackCountInfo");
        private readonly string LoopbackEmptyDescriptionString = ResourceService.LoopbackManagerResource.GetString("LoopbackEmptyDescription");
        private readonly string NotAvailableString = ResourceService.LoopbackManagerResource.GetString("NotAvailable");
        private readonly SynchronizationContext synchronizationContext = SynchronizationContext.Current;
        private readonly BitmapImage emptyImage = new();
        private bool isInitialized;

        #endregion 第一部分：常量、资源与状态字段

        #region 第二部分：属性、列表与事件

        private LoopbackResultKind LoopbackResultKind
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(LoopbackResultKind)));
                }
            }
        }

        private int SelectedItemsCount
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(SelectedItemsCount)));
                }
            }
        }

        private string LoopbackFailedContent
        {
            get;

            set
            {
                if (!string.Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(LoopbackFailedContent)));
                }
            }
        }

        private bool IsSaved
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(IsSaved)));
                }
            }
        }

        private WinRTObservableCollection<LoopbackModel> LoopbackCollection { get; } = [];

        public event PropertyChangedEventHandler PropertyChanged;

        #endregion 第二部分：属性、列表与事件

        #region 第三部分：构造函数

        internal LoopbackManagerPage()
        {
            InitializeComponent();
        }

        #endregion 第三部分：构造函数

        #region 第四部分：父类虚方法重写

        /// <summary>
        /// 导航到该页面触发的事件
        /// </summary>
        protected override async void OnNavigatedTo(NavigationEventArgs args)
        {
            base.OnNavigatedTo(args);

            if (!isInitialized)
            {
                isInitialized = true;
                await GetLoopbackDataAsync();
            }
        }

        #endregion 第四部分：父类虚方法重写

        #region 第五部分：命令调用处理

        /// <summary>
        /// 打开应用程序的工作目录
        /// </summary>
        private void OnOpenWorkingDirectoryExecuteRequested(object sender, ExecuteRequestedEventArgs args)
        {
            if (args.Parameter is string parameter && !string.IsNullOrEmpty(parameter))
            {
                OpenWorkingDirectory(parameter);
            }
        }

        #endregion 第五部分：命令调用处理

        #region 第六部分：挂载事件处理

        /// <summary>
        /// 了解网络回环
        /// </summary>
        private void OnLearnLoopbackClicked(object sender, RoutedEventArgs args)
        {
            LearnLoopback();
        }

        /// <summary>
        /// 网络回环管理结果列表控件选中项发生变化后触发的事件
        /// </summary>
        private void OnSelectionChanged(object sender, SelectionChangedEventArgs args)
        {
            if (LoopbackResultKind is not LoopbackResultKind.Loading)
            {
                IsSaved = true;
                SelectedItemsCount = LoopbackManagerListView.SelectedItems.Count;
            }
        }

        /// <summary>
        /// 全选
        /// </summary>
        private void OnSelectAllClicked(object sender, RoutedEventArgs args)
        {
            if (LoopbackResultKind is not LoopbackResultKind.Loading)
            {
                IsSaved = true;
                LoopbackManagerListView.SelectAll();
                SelectedItemsCount = LoopbackManagerListView.SelectedItems.Count;
            }
        }

        /// <summary>
        /// 全部不选
        /// </summary>
        private void OnSelectNoneClicked(object sender, RoutedEventArgs args)
        {
            if (LoopbackResultKind is not LoopbackResultKind.Loading)
            {
                IsSaved = true;
                LoopbackManagerListView.DeselectRange(new(0, (uint)LoopbackManagerListView.Items.Count));
                SelectedItemsCount = LoopbackManagerListView.SelectedItems.Count;
            }
        }

        /// <summary>
        /// 全部反选
        /// </summary>
        private void OnSelectReverseClicked(object sender, RoutedEventArgs args)
        {
            if (LoopbackResultKind is not LoopbackResultKind.Loading)
            {
                IsSaved = true;
                ReadOnlyCollection<Microsoft.UI.Xaml.Data.ItemIndexRange> selectedRangeCollection = new([.. LoopbackManagerListView.SelectedRanges]);
                LoopbackManagerListView.SelectAll();
                foreach (Microsoft.UI.Xaml.Data.ItemIndexRange itemIndexRange in selectedRangeCollection)
                {
                    LoopbackManagerListView.DeselectRange(itemIndexRange);
                }
                SelectedItemsCount = LoopbackManagerListView.SelectedItems.Count;
            }
        }

        /// <summary>
        /// 保存
        /// </summary>
        private async void OnSaveClicked(object sender, RoutedEventArgs args)
        {
            // 配置读取失败时不能按空列表保存。等待后台操作时冻结选择，避免连续保存相互覆盖。
            if (LoopbackResultKind is LoopbackResultKind.HasResult && IsSaved)
            {
                IsSaved = false;
                HashSet<string> selected = new(StringComparer.OrdinalIgnoreCase);
                HashSet<string> visible = new(StringComparer.OrdinalIgnoreCase);
                foreach (LoopbackModel item in LoopbackCollection)
                {
                    visible.Add(item.AppContainerSID);
                }
                foreach (object item in LoopbackManagerListView.SelectedItems)
                {
                    if (item is LoopbackModel model)
                    {
                        selected.Add(model.AppContainerSID);
                    }
                }

                LoopbackResultKind = LoopbackResultKind.Loading;
                UpdateAnimatedVisualState(true);
                bool result = await SaveLoopbackStateAsync(visible, selected);
                // 解除加载保护后重新读取实际结果，不预先把尚未提交的勾选写入重置基准。
                LoopbackResultKind = LoopbackResultKind.HasResult;
                synchronizationContext.Post(async (_) =>
                {
                    await MainWindow.Current.ShowNotificationAsync(new(OperationKind.LoopbackSetResult, result));
                }, null);
                await GetLoopbackDataAsync();
            }
        }

        /// <summary>
        /// 重置
        /// </summary>
        private void OnResetClicked(object sender, RoutedEventArgs args)
        {
            if (LoopbackResultKind is not LoopbackResultKind.Loading)
            {
                IsSaved = false;
                LoopbackResultKind = LoopbackResultKind.Loading;
                UpdateAnimatedVisualState(true);
                LoopbackManagerListView.SelectedItems.Clear();
                for (int index = 0; index < LoopbackCollection.Count; index++)
                {
                    LoopbackModel loopbackItem = LoopbackCollection[index];
                    if (loopbackItem.IsOldChecked)
                    {
                        LoopbackManagerListView.SelectRange(new(index, 1));
                    }
                }
                SelectedItemsCount = LoopbackManagerListView.SelectedItems.Count;
                LoopbackResultKind = LoopbackCollection.Count is 0 ? LoopbackResultKind.Failed : LoopbackResultKind.HasResult;
                UpdateAnimatedVisualState(false);
            }
        }

        /// <summary>
        /// 刷新
        /// </summary>
        private async void OnRefreshClicked(object sender, RoutedEventArgs args)
        {
            await GetLoopbackDataAsync();
        }

        #endregion 第六部分：挂载事件处理

        #region 第七部分：数据操作与业务逻辑

        /// <summary>
        /// 获取应用数据
        /// </summary>
        private async Task GetLoopbackDataAsync()
        {
            if (LoopbackResultKind is not LoopbackResultKind.Loading)
            {
                LoopbackResultKind = LoopbackResultKind.Loading;
                UpdateAnimatedVisualState(true);
                IsSaved = false;
                LoopbackCollection.Clear();
                SelectedItemsCount = LoopbackManagerListView.SelectedItems.Count;
                ReadOnlyCollection<LoopbackModel> loopbackCollection;
                try
                {
                    loopbackCollection = await GetLoopbackInfoCollectionAsync();
                }
                catch (Exception e)
                {
                    // 原生调用失败与设备没有应用是两种不同状态，前者保留系统错误信息。
                    LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(LoopbackManagerPage), nameof(GetLoopbackDataAsync), 2, e);
                    LoopbackFailedContent = e.Message;
                    LoopbackResultKind = LoopbackResultKind.Failed;
                    UpdateAnimatedVisualState(false);
                    return;
                }

                if (loopbackCollection.Count is 0)
                {
                    LoopbackResultKind = LoopbackResultKind.Failed;
                    LoopbackFailedContent = LoopbackEmptyDescriptionString;
                    UpdateAnimatedVisualState(false);
                }
                else
                {
                    foreach (LoopbackModel loopbackItem in loopbackCollection)
                    {
                        try
                        {
                            BitmapImage bitmapImage = new();
                            if (loopbackItem.PackageIconUri is not null)
                            {
                                bitmapImage.UriSource = loopbackItem.PackageIconUri;
                            }
                            loopbackItem.AppIcon = bitmapImage;
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(LoopbackManagerPage), nameof(GetLoopbackDataAsync), 1, e);
                            loopbackItem.AppIcon = emptyImage;
                        }
                        LoopbackCollection.Add(loopbackItem);
                    }
                    for (int index = 0; index < LoopbackCollection.Count; index++)
                    {
                        LoopbackModel loopbackItem = LoopbackCollection[index];
                        if (loopbackItem.IsOldChecked)
                        {
                            LoopbackManagerListView.SelectRange(new(index, 1));
                        }
                    }
                    LoopbackResultKind = LoopbackResultKind.HasResult;
                    LoopbackFailedContent = string.Empty;
                    SelectedItemsCount = LoopbackManagerListView.SelectedItems.Count;
                    UpdateAnimatedVisualState(false);
                }
            }
        }

        /// <summary>
        /// 获取网络回环信息
        /// </summary>
        private async Task<ReadOnlyCollection<LoopbackModel>> GetLoopbackInfoCollectionAsync()
        {
            return await Task.Run(() =>
            {
                List<LoopbackModel> loopbackList = [];
                HashSet<string> enabled = GetLoopbackEnabledCollection();

                // 返回的结构中，字符串会被封送为托管对象，但 SID 和 binaries 仍是借用指针。
                // 必须在释放整块数组之前完成 SID 转换和文件名复制，不能让原生指针随列表返回。
                uint status = FirewallAPILibrary.NetworkIsolationEnumAppContainers(
                    NETISO_FLAG.NETISO_FLAG_FORCE_COMPUTE_BINARIES, out uint count, out nint containers);
                if (status is not 0)
                {
                    throw new Win32Exception((int)status);
                }

                try
                {
                    int stride = Marshal.SizeOf<INET_FIREWALL_APP_CONTAINER>();
                    for (int index = 0; index < count; index++)
                    {
                        try
                        {
                            INET_FIREWALL_APP_CONTAINER inetContainerItem = Marshal.PtrToStructure<INET_FIREWALL_APP_CONTAINER>(
                                IntPtr.Add(containers, checked(index * stride)));
                            SecurityIdentifier appContainerSid = GetSecurityIdentifier(inetContainerItem.appContainerSid);
                            if (appContainerSid is null)
                            {
                                continue;
                            }

                            StringBuilder displayNameBuilder = new(1024);
                            ShlwapiLibrary.SHLoadIndirectString(inetContainerItem.displayName, displayNameBuilder, displayNameBuilder.Capacity, 0);

                            StringBuilder descriptionBuilder = new(1024);
                            ShlwapiLibrary.SHLoadIndirectString(inetContainerItem.description, descriptionBuilder, descriptionBuilder.Capacity, 0);

                            INET_FIREWALL_AC_BINARIES inetBinaries = inetContainerItem.binaries;
                            string[] stringBinaries = null;
                            if (inetBinaries.count is not 0 && inetBinaries.binaries is not 0)
                            {
                                stringBinaries = new string[inetBinaries.count];
                                long num = inetBinaries.binaries;
                                for (int i = 0; i < inetBinaries.count; i++)
                                {
                                    stringBinaries[i] = Marshal.PtrToStringUni(Marshal.ReadIntPtr((nint)num));
                                    num += IntPtr.Size;
                                }
                            }

                            string userName = NotAvailableString;

                            try
                            {
                                // 用户 SID 独立校验。账户已删除或无法翻译时仍展示容器。
                                if (GetSecurityIdentifier(inetContainerItem.userSid) is SecurityIdentifier userSid)
                                {
                                    IdentityReferenceCollection identityReferenceCollection = [userSid];
                                    IdentityReferenceCollection translated = identityReferenceCollection.Translate(typeof(NTAccount), false);
                                    userName = translated[0] is NTAccount account ? account.Value : NotAvailableString;
                                }
                            }
                            catch (Exception e)
                            {
                                LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(LoopbackManagerPage), nameof(GetLoopbackInfoCollectionAsync), 2, e);
                            }

                            string logoFullPath = GetLogoInfo(inetContainerItem.workingDirectory);
                            loopbackList.Add(new()
                            {
                                AppContainerName = string.IsNullOrEmpty(inetContainerItem.appContainerName) ? NotAvailableString : inetContainerItem.appContainerName,
                                AppContainerSID = appContainerSid.Value,
                                DisplayName = string.IsNullOrEmpty(Convert.ToString(displayNameBuilder)) ? NotAvailableString : Convert.ToString(displayNameBuilder),
                                Description = string.IsNullOrEmpty(Convert.ToString(descriptionBuilder)) ? NotAvailableString : Convert.ToString(descriptionBuilder),
                                WorkingDirectory = string.IsNullOrEmpty(inetContainerItem.workingDirectory) ? NotAvailableString : inetContainerItem.workingDirectory,
                                PackageFullName = string.IsNullOrEmpty(inetContainerItem.packageFullName) ? NotAvailableString : inetContainerItem.packageFullName,
                                PackageIconUri = Uri.TryCreate(logoFullPath, UriKind.Absolute, out Uri uri) ? uri : null,
                                AppBinariesPath = stringBinaries is not null ? string.Join(Environment.NewLine, stringBinaries) : NotAvailableString,
                                AppContainerUserName = userName,
                                IsOldChecked = enabled.Contains(appContainerSid.Value)
                            });
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(LoopbackManagerPage), nameof(GetLoopbackInfoCollectionAsync), 3, e);
                        }
                    }
                }
                finally
                {
                    if (containers is not 0)
                    {
                        FirewallAPILibrary.NetworkIsolationFreeAppContainers(containers);
                    }
                }
                loopbackList.Sort((item1, item2) => item1.DisplayName.CompareTo(item2.DisplayName));
                return loopbackList.AsReadOnly();
            });
        }

        /// <summary>
        /// 将系统配置转换为托管 SID 集合，不让任何原生地址离开当前方法。
        /// </summary>
        private static HashSet<string> GetLoopbackEnabledCollection()
        {
            HashSet<string> enabled = [with(StringComparer.OrdinalIgnoreCase)];
            uint status = FirewallAPILibrary.NetworkIsolationGetAppContainerConfig(out uint count, out nint entries);
            if (status is not 0)
            {
                throw new Win32Exception((int)status);
            }

            // 此 API 与枚举容器的释放约定不同，按微软示例分别释放每个 SID 和数组本身。
            // https://learn.microsoft.com/windows/win32/api/netfw/nf-netfw-networkisolationgetappcontainerconfig
            int stride = Marshal.SizeOf<SID_AND_ATTRIBUTES>();
            try
            {
                for (int index = 0; index < count; index++)
                {
                    nint sid = Marshal.ReadIntPtr(entries, checked(index * stride));
                    // 全量提交时忽略损坏的条目会误删原设置，因此本次读取整体失败。
                    SecurityIdentifier identifier = GetSecurityIdentifier(sid) ?? throw new InvalidDataException("应用容器配置中的 SID 无效。");
                    enabled.Add(identifier.Value);
                }
                return enabled;
            }
            finally
            {
                if (entries is not 0)
                {
                    nint heap = Kernel32Library.GetProcessHeap();
                    for (int index = 0; index < count; index++)
                    {
                        nint sid = Marshal.ReadIntPtr(entries, checked(index * stride));
                        if (sid is not 0)
                        {
                            Kernel32Library.HeapFree(heap, 0, sid);
                        }
                    }
                    Kernel32Library.HeapFree(heap, 0, entries);
                }
            }
        }

        /// <summary>
        /// 保存当前列表的选择。系统接口接收完整配置，先合并页面没有展示的条目。
        /// </summary>
        private async Task<bool> SaveLoopbackStateAsync(HashSet<string> visible, HashSet<string> selected)
        {
            return await Task.Run(() =>
            {
                List<GCHandle> handles = [];
                try
                {
                    HashSet<string> updated = GetLoopbackEnabledCollection();
                    updated.ExceptWith(visible);
                    updated.UnionWith(selected);

                    // 用 BCL 生成二进制 SID，只在同步调用期间固定数组。
                    // 旧实现未检查 ConvertStringSidToSid 是否成功，也没有释放其分配的内存。
                    SID_AND_ATTRIBUTES[] entries = new SID_AND_ATTRIBUTES[updated.Count];
                    handles.Capacity = updated.Count;
                    foreach (string value in updated)
                    {
                        SecurityIdentifier sid = new(value);
                        byte[] bytes = new byte[sid.BinaryLength];
                        sid.GetBinaryForm(bytes, 0);
                        GCHandle handle = GCHandle.Alloc(bytes, GCHandleType.Pinned);
                        int index = handles.Count;
                        handles.Add(handle);
                        entries[index].Sid = handle.AddrOfPinnedObject();
                    }
                    return FirewallAPILibrary.NetworkIsolationSetAppContainerConfig((uint)entries.Length, entries) is 0;
                }
                catch (Exception e)
                {
                    LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(LoopbackManagerPage), nameof(SaveLoopbackStateAsync), 1, e);
                    return false;
                }
                finally
                {
                    // 转换途中出现异常时也要解除前面已固定的数组。
                    foreach (GCHandle handle in handles)
                    {
                        handle.Free();
                    }
                }
            });
        }

        /// <summary>
        /// 获取应用图标路径
        /// </summary>
        private string GetLogoInfo(string packageInstalledLocation)
        {
            string logoFullPath = string.Empty;
            try
            {
                if (!string.IsNullOrEmpty(packageInstalledLocation))
                {
                    string manifestFilePath = Path.Combine(packageInstalledLocation, "AppxManifest.xml");

                    if (File.Exists(manifestFilePath))
                    {
                        string contents = File.ReadAllText(manifestFilePath);
                        XmlDocument xmlDocument = new();
                        xmlDocument.LoadXml(contents);

                        XmlNamespaceManager xmlNamespaceManager = new(xmlDocument.NameTable);
                        xmlNamespaceManager.AddNamespace("default", "http://schemas.microsoft.com/appx/manifest/foundation/windows10");
                        xmlNamespaceManager.AddNamespace("desktop4", "http://schemas.microsoft.com/appx/manifest/desktop/windows10/4");
                        xmlNamespaceManager.AddNamespace("desktop5", "http://schemas.microsoft.com/appx/manifest/desktop/windows10/5");
                        xmlNamespaceManager.AddNamespace("uap", "http://schemas.microsoft.com/appx/manifest/uap/windows10");

                        XmlNodeList desktop4VerbNodesList = xmlDocument.SelectNodes("//desktop4:FileExplorerContextMenus//desktop4:Verb", xmlNamespaceManager);
                        XmlNodeList desktop5VerbNodesList = xmlDocument.SelectNodes("//desktop4:FileExplorerContextMenus//desktop5:Verb", xmlNamespaceManager);

                        // 获取应用的显示图片
                        XmlNode logoNode = xmlDocument.SelectSingleNode("//default:Properties/default:Logo", xmlNamespaceManager);
                        string logo = logoNode?.InnerText ?? string.Empty;
                        logoFullPath = Path.Combine(packageInstalledLocation, logo);

                        if (!File.Exists(logoFullPath))
                        {
                            string logoDirectory = Path.GetDirectoryName(logoFullPath);
                            logoFullPath = string.Empty;
                            string logoKey = Path.GetFileNameWithoutExtension(logo);
                            string extension = Path.GetExtension(logo);
                            if (Directory.Exists(logoDirectory))
                            {
                                string[] files = Directory.GetFiles(logoDirectory, $"{logoKey}*{extension}");
                                logoFullPath = files?.FirstOrDefault(c => !c.Contains("contrast"));
                                if (string.IsNullOrEmpty(logoFullPath))
                                {
                                    logoFullPath = files?.FirstOrDefault() ?? string.Empty;
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception e)
            {
                LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(LoopbackManagerPage), nameof(GetLogoInfo), 1, e);
            }

            return logoFullPath;
        }

        /// <summary>
        /// 更新动画播放器状态
        /// </summary>
        private void UpdateAnimatedVisualState(bool isLoading)
        {
            if (isLoading && !LoadingVisualPlayer.IsPlaying)
            {
                synchronizationContext.Post(async (_) =>
                {
                    await LoadingVisualPlayer.PlayAsync(0, 1, true);
                }, null);
            }
            else if (!isLoading && LoadingVisualPlayer.IsPlaying)
            {
                LoadingVisualPlayer.Stop();
            }
        }

        /// <summary>
        /// 打开应用程序的工作目录
        /// </summary>
        private void OpenWorkingDirectory(string folderPath)
        {
            if (string.IsNullOrEmpty(folderPath))
            {
                return;
            }

            Task.Run(() =>
            {
                try
                {
                    Process.Start(folderPath);
                }
                catch (Exception e)
                {
                    LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(LoopbackManagerPage), nameof(OpenWorkingDirectory), 1, e);
                }
            });
        }

        /// <summary>
        /// 了解网络回环
        /// </summary>
        private void LearnLoopback()
        {
            Task.Run(() =>
            {
                try
                {
                    Process.Start("https://learn.microsoft.com/previous-versions/windows/apps/hh780593(v=win.10)");
                }
                catch (Exception e)
                {
                    LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(LoopbackManagerPage), nameof(LearnLoopback), 1, e);
                }
            });
        }

        /// <summary>
        /// 从有效的原生 SID 指针读取安全标识符。
        /// </summary>
        private static SecurityIdentifier GetSecurityIdentifier(nint sid)
        {
            if (sid is 0)
            {
                return null;
            }

            byte revision = Marshal.ReadByte(sid, 0);

            if (revision is not 1)
            {
                return null;
            }

            byte subAuthorityCount = Marshal.ReadByte(sid, 1);

            if (subAuthorityCount > 15)
            {
                return null;
            }

            return new SecurityIdentifier(sid);
        }

        /// <summary>
        /// 获取加载网络回环是否加载完成
        /// </summary>
        private Visibility GetLoopbackHasResultVisibility(LoopbackResultKind loopbackResultKind, bool isReverse)
        {
            return isReverse ? loopbackResultKind is LoopbackResultKind.HasResult ? Visibility.Collapsed : Visibility.Visible : loopbackResultKind is LoopbackResultKind.HasResult ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>
        /// 检查搜索网络回环结果状态
        /// </summary>
        private Visibility CheckLoopbackResultKindVisibility(LoopbackResultKind loopbackResultKind, LoopbackResultKind comparedLoopbackResultKind)
        {
            return Equals(loopbackResultKind, comparedLoopbackResultKind) ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>
        /// 获取是否正在加载中
        /// </summary>
        private bool GetIsLoading(LoopbackResultKind loopbackResultKind)
        {
            return loopbackResultKind is not LoopbackResultKind.Loading;
        }

        /// <summary>
        /// 获取是否已经保存
        /// </summary>
        private bool GetIsSaved(LoopbackResultKind loopbackResultKind, bool isSaved)
        {
            return loopbackResultKind is LoopbackResultKind.HasResult && isSaved;
        }

        #endregion 第七部分：数据操作与业务逻辑
    }
}
