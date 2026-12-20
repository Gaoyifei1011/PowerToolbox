using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Navigation;
using PowerToolbox.Extensions.DataType.Classes;
using PowerToolbox.Extensions.DataType.Enums;
using PowerToolbox.Models;
using PowerToolbox.Services.Root;
using PowerToolbox.Views.Windows;
using PowerToolbox.WindowsAPI.PInvoke.Advapi32;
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
            if (LoopbackResultKind is not LoopbackResultKind.Loading)
            {
                IsSaved = false;
                List<LoopbackModel> selectedLoopbackList = [];
                foreach (LoopbackModel loopbackItem in LoopbackCollection)
                {
                    loopbackItem.IsOldChecked = false;
                }
                foreach (object loopbackItemObj in LoopbackManagerListView.SelectedItems)
                {
                    if (loopbackItemObj is LoopbackModel loopbackItem)
                    {
                        loopbackItem.IsOldChecked = true;
                        selectedLoopbackList.Add(loopbackItem);
                    }
                }
                SelectedItemsCount = LoopbackManagerListView.SelectedItems.Count;
                bool result = await SaveLoopbackStateAsync(selectedLoopbackList.AsReadOnly());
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
                ReadOnlyCollection<LoopbackModel> loopbackCollection = await GetLoopbackInfoCollectionAsync();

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
                ReadOnlyCollection<INET_FIREWALL_APP_CONTAINER> inetLoopbackCollection = GetLoopbackCollection();
                ReadOnlyCollection<SID_AND_ATTRIBUTES> inetLoopbackEnabledCollection = GetLoopbackEnabledCollection();

                foreach (INET_FIREWALL_APP_CONTAINER inetContainerItem in inetLoopbackCollection)
                {
                    try
                    {
                        bool isLoopbackEnabled = GetLoopbackEnabled(inetContainerItem.appContainerSid, inetLoopbackEnabledCollection);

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

                        SecurityIdentifier appContainerSid = null;

                        try
                        {
                            byte revision = Marshal.ReadByte(inetContainerItem.appContainerSid, 0);
                            if (revision is 1 && inetContainerItem.appContainerSid is not 0)
                            {
                                appContainerSid = GetSecurityIdentifier(inetContainerItem.appContainerSid);
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(LoopbackManagerPage), nameof(GetLoopbackInfoCollectionAsync), 1, e);
                        }

                        string userName = string.Empty;

                        try
                        {
                            byte revision = Marshal.ReadByte(inetContainerItem.appContainerSid, 0);
                            if (revision is 1 && inetContainerItem.userSid is not 0 && GetSecurityIdentifier(inetContainerItem.userSid) is SecurityIdentifier userSid)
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
                        if (inetContainerItem.appContainerSid != IntPtr.Zero)
                        {
                            SecurityIdentifier appContainerSidIdentifier = GetSecurityIdentifier(inetContainerItem.appContainerSid);

                            if (appContainerSidIdentifier is not null)
                            {
                                loopbackList.Add(new()
                                {
                                    AppContainerName = string.IsNullOrEmpty(inetContainerItem.appContainerName) ? NotAvailableString : inetContainerItem.appContainerName,
                                    AppContainerSID = appContainerSidIdentifier is not null ? appContainerSidIdentifier.Value : NotAvailableString,
                                    DisplayName = string.IsNullOrEmpty(Convert.ToString(displayNameBuilder)) ? NotAvailableString : Convert.ToString(displayNameBuilder),
                                    Description = string.IsNullOrEmpty(Convert.ToString(descriptionBuilder)) ? NotAvailableString : Convert.ToString(descriptionBuilder),
                                    WorkingDirectory = string.IsNullOrEmpty(inetContainerItem.workingDirectory) ? NotAvailableString : inetContainerItem.workingDirectory,
                                    PackageFullName = string.IsNullOrEmpty(inetContainerItem.packageFullName) ? NotAvailableString : inetContainerItem.packageFullName,
                                    PackageIconUri = Uri.TryCreate(logoFullPath, UriKind.Absolute, out Uri uri) ? uri : null,
                                    AppBinariesPath = stringBinaries is not null ? string.Concat(stringBinaries) : NotAvailableString,
                                    AppContainerUserName = userName,
                                    IsOldChecked = isLoopbackEnabled
                                });
                            }
                        }
                    }
                    catch (Exception e)
                    {
                        LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(LoopbackManagerPage), nameof(GetLoopbackInfoCollectionAsync), 3, e);
                        continue;
                    }
                }
                loopbackList.Sort((item1, item2) => item1.DisplayName.CompareTo(item2.DisplayName));
                return loopbackList.AsReadOnly();
            });
        }

        /// <summary>
        /// 获取网络回环列表数据
        /// </summary>
        private ReadOnlyCollection<INET_FIREWALL_APP_CONTAINER> GetLoopbackCollection()
        {
            nint arrayValue = 0;
            uint size = 0;
            List<INET_FIREWALL_APP_CONTAINER> inetContainerList = [];

            GCHandle handle_pdwCntPublicACs = GCHandle.Alloc(size, GCHandleType.Pinned);
            GCHandle handle_ppACs = GCHandle.Alloc(arrayValue, GCHandleType.Pinned);
            FirewallAPILibrary.NetworkIsolationEnumAppContainers(NETISO_FLAG.NETISO_FLAG_MAX, out size, out arrayValue);

            nint pACs = arrayValue;

            int structSize = Marshal.SizeOf<INET_FIREWALL_APP_CONTAINER>();

            for (int index = 0; index < size; index++)
            {
                INET_FIREWALL_APP_CONTAINER container = Marshal.PtrToStructure<INET_FIREWALL_APP_CONTAINER>(arrayValue);

                inetContainerList.Add(container);
                arrayValue = new IntPtr((long)arrayValue + structSize);
            }

            handle_pdwCntPublicACs.Free();
            handle_ppACs.Free();

            FirewallAPILibrary.NetworkIsolationFreeAppContainers(pACs);
            return inetContainerList.AsReadOnly();
        }

        /// <summary>
        /// 获取已开启网络回环的信息列表数据
        /// </summary>
        private ReadOnlyCollection<SID_AND_ATTRIBUTES> GetLoopbackEnabledCollection()
        {
            nint arrayValue = 0;
            uint size = 0;
            List<SID_AND_ATTRIBUTES> inetContainerConfigList = [];

            GCHandle handle_pdwCntPublicACs = GCHandle.Alloc(size, GCHandleType.Pinned);
            GCHandle handle_ppACs = GCHandle.Alloc(arrayValue, GCHandleType.Pinned);
            FirewallAPILibrary.NetworkIsolationGetAppContainerConfig(out size, out arrayValue);

            int structSize = Marshal.SizeOf<SID_AND_ATTRIBUTES>();
            for (int index = 0; index < size; index++)
            {
                SID_AND_ATTRIBUTES cur = Marshal.PtrToStructure<SID_AND_ATTRIBUTES>(arrayValue);
                inetContainerConfigList.Add(cur);
                arrayValue = new IntPtr((long)arrayValue + structSize);
            }

            handle_pdwCntPublicACs.Free();
            handle_ppACs.Free();
            return inetContainerConfigList.AsReadOnly();
        }

        /// <summary>
        /// 检查应用网络回环是否已开启
        /// </summary>
        private bool GetLoopbackEnabled(nint appContainerSid, ReadOnlyCollection<SID_AND_ATTRIBUTES> loopbackEnabledCollection)
        {
            if (loopbackEnabledCollection is null || loopbackEnabledCollection.Count is 0)
            {
                return default;
            }

            foreach (SID_AND_ATTRIBUTES sidItem in loopbackEnabledCollection)
            {
                try
                {
                    byte revision = Marshal.ReadByte(sidItem.Sid, 0);
                    if (revision is not 1)
                    {
                        return false;
                    }

                    revision = Marshal.ReadByte(appContainerSid, 0);
                    if (revision is not 1)
                    {
                        return false;
                    }

                    if (Equals(GetSecurityIdentifier(sidItem.Sid), GetSecurityIdentifier(appContainerSid)))
                    {
                        return true;
                    }
                }
                catch (Exception e)
                {
                    LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(LoopbackManagerPage), nameof(GetLoopbackEnabled), 1, e);
                    return false;
                }
            }

            return false;
        }

        /// <summary>
        /// 保存网络回环状态
        /// </summary>
        private async Task<bool> SaveLoopbackStateAsync(ReadOnlyCollection<LoopbackModel> loopbackCollection)
        {
            if (loopbackCollection is null)
            {
                return default;
            }

            return await Task.Run(() =>
            {
                SID_AND_ATTRIBUTES[] sidAndAttributesArray = new SID_AND_ATTRIBUTES[loopbackCollection.Count];
                for (int index = 0; index < loopbackCollection.Count; index++)
                {
                    LoopbackModel loopbackItem = loopbackCollection[index];
                    Advapi32Library.ConvertStringSidToSid(loopbackItem.AppContainerSID, out nint psid);
                    sidAndAttributesArray[index] = new()
                    {
                        Attributes = 0,
                        Sid = psid
                    };
                }
                return FirewallAPILibrary.NetworkIsolationSetAppContainerConfig((uint)loopbackCollection.Count, sidAndAttributesArray) is 0;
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
            return loopbackResultKind is not LoopbackResultKind.Loading && isSaved;
        }

        #endregion 第七部分：数据操作与业务逻辑
    }
}
