using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.Win32;
using PowerToolbox.Extensions.DataType.Classes;
using PowerToolbox.Extensions.DataType.Enums;
using PowerToolbox.Helpers.Root;
using PowerToolbox.Models;
using PowerToolbox.Services.Position;
using PowerToolbox.Services.Root;
using PowerToolbox.Services.Settings;
using PowerToolbox.Views.Windows;
using PowerToolbox.WindowsAPI.ComTypes;
using PowerToolbox.WindowsAPI.PInvoke.Kernel32;
using PowerToolbox.WindowsAPI.PInvoke.User32;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Device.Location;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Windows.UI;

// 抑制 CA1806，CA1822，IDE0060 警告
#pragma warning disable CA1806,CA1822,IDE0060

namespace PowerToolbox.Views.Pages
{
    /// <summary>
    /// 主题切换页面
    /// </summary>
    internal sealed partial class ThemeSwitchPage : Page, INotifyPropertyChanged
    {
        #region 第一部分：常量、资源与状态字段

        private readonly string AutoThemeSwitchTypeDarkModeString = ResourceService.ThemeSwitchResource.GetString("AutoThemeSwitchTypeDarkMode");
        private readonly string AutoThemeSwitchTypeFixedTimeString = ResourceService.ThemeSwitchResource.GetString("AutoThemeSwitchTypeFixedTime");
        private readonly string AutoThemeSwitchTypeSunriseSunsetString = ResourceService.ThemeSwitchResource.GetString("AutoThemeSwitchTypeSunriseSunset");
        private readonly string DarkString = ResourceService.ThemeSwitchResource.GetString("Dark");
        private readonly string LightString = ResourceService.ThemeSwitchResource.GetString("Light");
        private readonly string NotAvailableString = ResourceService.ThemeSwitchResource.GetString("NotAvailable");
        private readonly string PolarDayString = ResourceService.ThemeSwitchResource.GetString("PolarDay");
        private readonly string PolarNightString = ResourceService.ThemeSwitchResource.GetString("PolarNight");
        private readonly Guid CLSID_DesktopWallpaper = new("C2CF3110-460E-4fC1-B9D0-8A1C0C9CC4BD");
        private readonly SynchronizationContext synchronizationContext = SynchronizationContext.Current;
        private string packageFamilyName = string.Empty;
        private bool isInitialized;
        private IDesktopWallpaper desktopWallpaper;

        #endregion 第一部分：常量、资源与状态字段

        #region 第二部分：属性、列表与事件

        private Brush SystemAppBackground
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(SystemAppBackground)));
                }
            }
        }

        private ElementTheme SystemAppTheme
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(SystemAppTheme)));
                }
            }
        }

        private ImageSource SystemAppImage
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(SystemAppImage)));
                }
            }
        }

        private bool IsManualCloseInfoBar
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(IsManualCloseInfoBar)));
                }
            }
        }

        private bool IsThemeSwitchNotificationEnabled
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(IsThemeSwitchNotificationEnabled)));
                }
            }
        }

        private ComboBoxItemModel SelectedSystemThemeStyle
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(SelectedSystemThemeStyle)));
                }
            }
        }

        private ComboBoxItemModel SelectedAppThemeStyle
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(SelectedAppThemeStyle)));
                }
            }
        }

        private bool IsShowThemeColorInStartAndTaskbar
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(IsShowThemeColorInStartAndTaskbar)));
                }
            }
        }

        private bool IsShowThemeColorInStartAndTaskbarEnabled
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(IsShowThemeColorInStartAndTaskbarEnabled)));
                }
            }
        }

        private bool IsAutoThemeSwitchEnable
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(IsAutoThemeSwitchEnable)));
                }
            }
        }

        private ComboBoxItemModel SelectedAutoThemeSwitchType
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(SelectedAutoThemeSwitchType)));
                }
            }
        }

        private bool IsAutoSwitchSystemTheme
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(IsAutoSwitchSystemTheme)));
                }
            }
        }

        private bool IsAutoSwitchAppTheme
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(IsAutoSwitchAppTheme)));
                }
            }
        }

        private bool IsShowColorInDarkTheme
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(IsShowColorInDarkTheme)));
                }
            }
        }

        private bool IsGettingPosition
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(IsGettingPosition)));
                }
            }
        }

        private int SunriseOffset
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(SunriseOffset)));
                }
            }
        }

        private int SunsetOffset
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(SunsetOffset)));
                }
            }
        }

        private string Longitude
        {
            get;

            set
            {
                if (!string.Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(Longitude)));
                }
            }
        }

        private string Latitude
        {
            get;

            set
            {
                if (!string.Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(Latitude)));
                }
            }
        }

        private string SunriseTime
        {
            get;

            set
            {
                if (!string.Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(SunriseTime)));
                }
            }
        }

        private string SunsetTime
        {
            get;

            set
            {
                if (!string.Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(SunsetTime)));
                }
            }
        }

        private bool IsPolarNightRegion
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(IsPolarNightRegion)));
                }
            }
        }

        private bool IsPolarDayRegion
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(IsPolarDayRegion)));
                }
            }
        }

        private TimeSpan SystemThemeLightTime
        {
            get;

            set
            {
                if (!TimeSpan.Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(SystemThemeLightTime)));
                }
            }
        }

        private TimeSpan SystemThemeDarkTime
        {
            get;

            set
            {
                if (!TimeSpan.Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(SystemThemeDarkTime)));
                }
            }
        }

        private TimeSpan AppThemeLightTime
        {
            get;

            set
            {
                if (!TimeSpan.Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(AppThemeLightTime)));
                }
            }
        }

        private TimeSpan AppThemeDarkTime
        {
            get;

            set
            {
                if (!TimeSpan.Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(AppThemeDarkTime)));
                }
            }
        }

        private WinRTObservableCollection<ComboBoxItemModel> AutoThemeSwitchTypeCollection { get; } = [];

        private WinRTObservableCollection<ComboBoxItemModel> SystemThemeStyleCollection { get; } = [];

        private WinRTObservableCollection<ComboBoxItemModel> AppThemeStyleCollection { get; } = [];

        public event PropertyChangedEventHandler PropertyChanged;

        #endregion 第二部分：属性、列表与事件

        #region 第三部分：构造函数

        internal ThemeSwitchPage()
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
                await InitializeDataAsync();
            }

            await InitializeSystemThemeSettingsAsync();
        }

        #endregion 第四部分：父类虚方法重写

        #region 第五部分：挂载事件处理

        /// <summary>
        /// 打开系统个性化
        /// </summary>
        private void OnOpenPersonalizeClicked(object sender, RoutedEventArgs args)
        {
            OpenPersonalize();
        }

        /// <summary>
        /// 启用开机自启任务
        /// </summary>
        private async void OnEnableStartupTaskClicked(object sender, RoutedEventArgs args)
        {
            await SetStartupTaskEnabledAsync(2);
            bool isStartupTaskEnabled = await GetStartupTaskEnabledAsync();
            IsThemeSwitchNotificationEnabled = AutoThemeSwitchService.AutoThemeSwitchEnable && !isStartupTaskEnabled;
        }

        /// <summary>
        /// 刷新主题样式设置值
        /// </summary>
        private async void OnRefreshClicked(SplitButton sender, SplitButtonClickEventArgs args)
        {
            await InitializeSystemThemeSettingsAsync();
        }

        /// <summary>
        /// 手动关闭信息栏提示
        /// </summary>
        private void OnCloseInfoBarClicked(InfoBar sender, object args)
        {
            IsManualCloseInfoBar = true;
        }

        /// <summary>
        /// 修改系统主题样式
        /// </summary>
        private void OnSystemThemeStyleSelectionChanged(object sender, SelectionChangedEventArgs args)
        {
            if (sender is ComboBox comboBox && !Equals(SelectedSystemThemeStyle, comboBox.SelectedItem))
            {
                SelectedSystemThemeStyle = comboBox.SelectedItem is ComboBoxItemModel systemThemeStyle ? systemThemeStyle : null;

                if (SelectedSystemThemeStyle is not null)
                {
                    int systemTheme = 0;

                    if (Equals(SelectedSystemThemeStyle, SystemThemeStyleCollection[0]))
                    {
                        systemTheme = 1;
                        IsShowThemeColorInStartAndTaskbarEnabled = false;
                        IsShowThemeColorInStartAndTaskbar = false;
                    }
                    else if (Equals(SelectedSystemThemeStyle, SystemThemeStyleCollection[1]))
                    {
                        systemTheme = 0;
                        IsShowThemeColorInStartAndTaskbarEnabled = true;
                    }
                    SetSystemTheme(systemTheme, IsShowThemeColorInStartAndTaskbar);
                }
            }
        }

        /// <summary>
        /// 修改应用主题样式
        /// </summary>
        private void OnAppThemeStyleSelectionChanged(object sender, SelectionChangedEventArgs args)
        {
            if (sender is ComboBox comboBox && !Equals(SelectedAppThemeStyle, comboBox.SelectedItem))
            {
                SelectedAppThemeStyle = comboBox.SelectedItem is ComboBoxItemModel appThemeStyle ? appThemeStyle : null;

                if (SelectedAppThemeStyle is not null)
                {
                    int appTheme = 0;

                    if (Equals(SelectedAppThemeStyle, AppThemeStyleCollection[0]))
                    {
                        appTheme = 1;
                    }
                    else if (Equals(SelectedSystemThemeStyle, SystemThemeStyleCollection[1]))
                    {
                        appTheme = 0;
                    }
                    SetAppTheme(appTheme);
                }
            }
        }

        /// <summary>
        /// 在“开始菜单”和任务栏中显示主题色
        /// </summary>
        private async void OnShowThemeColorInStartAndTaskbarToggled(object sender, RoutedEventArgs args)
        {
            if (sender is ToggleSwitch toggleSwitch && !Equals(IsShowThemeColorInStartAndTaskbar, toggleSwitch.IsOn))
            {
                IsShowThemeColorInStartAndTaskbar = toggleSwitch.IsOn;
                await SetShowThemeColorInStartAndTaskbarAsync(IsShowThemeColorInStartAndTaskbar);
                IsShowThemeColorInStartAndTaskbar = await GetShowThemeColorInStartAndTaskbarAsync();
            }
        }

        /// <summary>
        /// 保存自动修改主题设置值
        /// </summary>
        private async void OnSaveClicked(SplitButton sender, SplitButtonClickEventArgs args)
        {
            if (IsAutoSwitchSystemTheme && Equals(SystemThemeLightTime, SystemThemeDarkTime))
            {
                await MainWindow.Current.ShowNotificationAsync(new(OperationKind.ThemeChangeSameTime));
                return;
            }
            else if (IsAutoSwitchAppTheme && Equals(AppThemeLightTime, AppThemeDarkTime))
            {
                await MainWindow.Current.ShowNotificationAsync(new(OperationKind.ThemeChangeSameTime));
                return;
            }

            await SaveThemeSettingsAsync(IsAutoThemeSwitchEnable, Convert.ToString(SelectedAutoThemeSwitchType.SelectedValue), IsAutoSwitchSystemTheme, IsAutoSwitchAppTheme, IsShowColorInDarkTheme, SystemThemeLightTime, SystemThemeDarkTime, AppThemeLightTime, AppThemeDarkTime, SunriseOffset, SunsetOffset);
            if (IsAutoThemeSwitchEnable)
            {
                OpenAutoSwitchProgram();
            }

            IsThemeSwitchNotificationEnabled = AutoThemeSwitchService.AutoThemeSwitchEnable && !await GetStartupTaskEnabledAsync();
            await MainWindow.Current.ShowNotificationAsync(new(OperationKind.ThemeSwitchSaveResult));
        }

        /// <summary>
        /// 恢复默认值
        /// </summary>
        private async void OnRestoreDefaultClicked(object sender, RoutedEventArgs args)
        {
            await SaveThemeSettingsAsync(AutoThemeSwitchService.DefaultAutoThemeSwitchEnable, AutoThemeSwitchService.DefaultAutoThemeSwitchType, AutoThemeSwitchService.DefaultAutoSwitchSystemTheme, AutoThemeSwitchService.DefaultAutoSwitchAppTheme, AutoThemeSwitchService.DefaultIsShowColorInDarkTheme, AutoThemeSwitchService.DefaultSystemThemeLightTime, AutoThemeSwitchService.DefaultSystemThemeDarkTime, AutoThemeSwitchService.DefaultAppThemeLightTime, AutoThemeSwitchService.DefaultAppThemeDarkTime, AutoThemeSwitchService.DefaultSunriseOffset, AutoThemeSwitchService.DefaultSunsetOffset);
            IsAutoThemeSwitchEnable = AutoThemeSwitchService.AutoThemeSwitchEnable;
            for (int index = 0; index < AutoThemeSwitchService.AutoThemeSwitchTypeCollection.Count; index++)
            {
                if (string.Equals(AutoThemeSwitchService.AutoThemeSwitchTypeCollection[index], AutoThemeSwitchService.AutoThemeSwitchType))
                {
                    SelectedAutoThemeSwitchType = AutoThemeSwitchTypeCollection[index];
                }
            }
            IsAutoSwitchSystemTheme = AutoThemeSwitchService.AutoSwitchSystemTheme;
            IsAutoSwitchAppTheme = AutoThemeSwitchService.AutoSwitchAppTheme;
            IsShowColorInDarkTheme = AutoThemeSwitchService.IsShowColorInDarkTheme;
            SystemThemeLightTime = AutoThemeSwitchService.SystemThemeLightTime;
            SystemThemeDarkTime = AutoThemeSwitchService.SystemThemeDarkTime;
            AppThemeLightTime = AutoThemeSwitchService.AppThemeLightTime;
            AppThemeDarkTime = AutoThemeSwitchService.AppThemeDarkTime;
            SunriseOffset = AutoThemeSwitchService.SunriseOffset;
            SunsetOffset = AutoThemeSwitchService.SunsetOffset;
            IsThemeSwitchNotificationEnabled = AutoThemeSwitchService.AutoThemeSwitchEnable && !await GetStartupTaskEnabledAsync();
            await MainWindow.Current.ShowNotificationAsync(new(OperationKind.ThemeSwitchRestoreResult));
        }

        /// <summary>
        /// 启动自动切换主题程序
        /// </summary>
        private void OnOpenAutoSwitchProgramClicked(object sender, RoutedEventArgs args)
        {
            OpenAutoSwitchProgram();
        }

        /// <summary>
        /// 是否启用自动切换主题
        /// </summary>
        private async void OnAutoThemeSwitchEnableToggled(object sender, RoutedEventArgs args)
        {
            if (sender is ToggleSwitch toggleSwitch && !Equals(IsAutoThemeSwitchEnable, toggleSwitch.IsOn))
            {
                IsAutoThemeSwitchEnable = toggleSwitch.IsOn;
            }

            if (Equals(SelectedAutoThemeSwitchType, AutoThemeSwitchTypeCollection[1]))
            {
                if (IsAutoThemeSwitchEnable)
                {
                    if (!DevicePositionService.IsInitialized)
                    {
                        await InitializeDeviceServiceAsync();
                    }
                }
                else
                {
                    if (DevicePositionService.IsInitialized)
                    {
                        await UnInitializeDeviceServiceAsync();
                        Latitude = NotAvailableString;
                        Longitude = NotAvailableString;
                        SunriseTime = NotAvailableString;
                        SunsetTime = NotAvailableString;
                    }
                }
            }
        }

        /// <summary>
        /// 自动切换主题类型发生改变时触发的事件
        /// </summary>
        private async void OnAutoThemeSwitchTypeSelectionChanged(object sender, SelectionChangedEventArgs args)
        {
            if (sender is ComboBox comboBox && !Equals(SelectedAutoThemeSwitchType, comboBox.SelectedItem))
            {
                SelectedAutoThemeSwitchType = comboBox.SelectedItem is ComboBoxItemModel autoThemeSwitchType ? autoThemeSwitchType : null;
            }

            if (SelectedAutoThemeSwitchType is not null)
            {
                if (IsAutoThemeSwitchEnable)
                {
                    if (Equals(SelectedAutoThemeSwitchType, AutoThemeSwitchTypeCollection[1]))
                    {
                        if (!DevicePositionService.IsInitialized)
                        {
                            await InitializeDeviceServiceAsync();
                        }
                    }
                    else
                    {
                        if (DevicePositionService.IsInitialized)
                        {
                            await UnInitializeDeviceServiceAsync();
                            Latitude = NotAvailableString;
                            Longitude = NotAvailableString;
                            SunriseTime = NotAvailableString;
                            SunsetTime = NotAvailableString;
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 修改选定的自动修改系统主题设置选项
        /// </summary>
        private void OnAutoSwitchSystemThemeToggled(object sender, RoutedEventArgs args)
        {
            if (sender is ToggleSwitch toggleSwitch && !Equals(IsAutoSwitchSystemTheme, toggleSwitch.IsOn))
            {
                IsAutoSwitchSystemTheme = toggleSwitch.IsOn;
            }
        }

        /// <summary>
        /// 关闭浮出控件
        /// </summary>
        private void OnCloseAppThemeSetTimeFlyoutClicked(object sender, RoutedEventArgs args)
        {
            AppThemeSetTimeFlyout.Hide();
        }

        /// <summary>
        /// 显示设置时间控件
        /// </summary>
        private void OnShowSetTimeFlyoutClicked(object sender, RoutedEventArgs args)
        {
            FlyoutBase.ShowAttachedFlyout(sender as FrameworkElement);
        }

        /// <summary>
        /// 修改选定的自动修改系统主题设置选项
        /// </summary>
        private void OnAutoSwitchAppThemeToggled(object sender, RoutedEventArgs args)
        {
            if (sender is ToggleSwitch toggleSwitch && !Equals(IsAutoSwitchAppTheme, toggleSwitch.IsOn))
            {
                IsAutoSwitchAppTheme = toggleSwitch.IsOn;
            }
        }

        /// <summary>
        /// 切换系统深色主题时显示主题色
        /// </summary>
        private void OnShowColorInDarkThemeToggled(object sender, RoutedEventArgs args)
        {
            if (sender is ToggleSwitch toggleSwitch && !Equals(IsShowColorInDarkTheme, toggleSwitch.IsOn))
            {
                IsShowColorInDarkTheme = toggleSwitch.IsOn;
            }
        }

        /// <summary>
        /// 关闭浮出控件
        /// </summary>
        private void OnCloseSystemThemeSetTimeFlyoutClicked(object sender, RoutedEventArgs args)
        {
            SystemThemeSetTimeFlyout.Hide();
        }

        /// <summary>
        /// 修改选定的自动修改系统浅色主题时设定时间
        /// </summary>
        private void OnSystemThemeLightTimeChanged(object sender, TimePickerValueChangedEventArgs args)
        {
            if (sender is TimePicker timePicker)
            {
                SystemThemeLightTime = timePicker.Time;
            }
        }

        /// <summary>
        /// 修改选定的自动修改系统浅色主题时设定时间
        /// </summary>
        private void OnSystemThemeDarkTimeChanged(object sender, TimePickerValueChangedEventArgs args)
        {
            if (sender is TimePicker timePicker)
            {
                SystemThemeDarkTime = timePicker.Time;
            }
        }

        /// <summary>
        /// 修改选定的自动修改应用浅色主题时设定时间
        /// </summary>
        private void OnAppThemeLightTimeChanged(object sender, TimePickerValueChangedEventArgs args)
        {
            if (sender is TimePicker timePicker)
            {
                AppThemeLightTime = timePicker.Time;
            }
        }

        /// <summary>
        /// 修改选定的自动修改应用浅色主题时设定时间
        /// </summary>
        private void OnAppThemeDarkTimeChanged(object sender, TimePickerValueChangedEventArgs args)
        {
            if (sender is TimePicker timePicker)
            {
                AppThemeDarkTime = timePicker.Time;
            }
        }

        /// <summary>
        /// 打开系统位置设置
        /// </summary>
        private void OnSystemPositionSettingsClicked(object sender, RoutedEventArgs args)
        {
            OpenSystemPositionSettings();
        }

        /// <summary>
        /// 获取设备位置
        /// </summary>
        private async void OnLocatePositionClicked(object sender, RoutedEventArgs args)
        {
            IsGettingPosition = true;
            if (IsAutoThemeSwitchEnable && Equals(SelectedAutoThemeSwitchType, AutoThemeSwitchTypeCollection[1]))
            {
                if (DevicePositionService.IsInitialized)
                {
                    if (DevicePositionService.IsLoaded)
                    {
                        UpdateDevicePositionInformation();
                    }
                    else
                    {
                        await MainWindow.Current.ShowNotificationAsync(new(OperationKind.DevicePositionLoadFailed));
                    }
                }
                else
                {
                    await InitializeDeviceServiceAsync();
                }
            }
            IsGettingPosition = false;
        }

        /// <summary>
        /// 日出偏移时间发生变化后触发的事件
        /// </summary>
        private void OnSunriseOffsetValueChanged(NumberBox sender, NumberBoxValueChangedEventArgs args)
        {
            if (double.IsNaN(sender.Value))
            {
                SunriseOffset = 0;
            }
            else
            {
                int value = Convert.ToInt32(sender.Value);
                if (!Equals(SunriseOffset, value))
                {
                    SunriseOffset = value;
                }
            }

            if (IsAutoThemeSwitchEnable && Equals(SelectedAutoThemeSwitchType, AutoThemeSwitchTypeCollection[1]) && DevicePositionService.IsInitialized && DevicePositionService.IsLoaded)
            {
                UpdateDevicePositionInformation();
            }
        }

        /// <summary>
        /// 日落偏移时间发生变化后触发的事件
        /// </summary>
        private void OnSunsetOffsetValueChanged(NumberBox sender, NumberBoxValueChangedEventArgs args)
        {
            if (double.IsNaN(sender.Value))
            {
                SunsetOffset = 0;
            }
            else
            {
                int value = Convert.ToInt32(sender.Value);
                if (!Equals(SunsetOffset, value))
                {
                    SunsetOffset = value;
                }
            }

            if (IsAutoThemeSwitchEnable && Equals(SelectedAutoThemeSwitchType, AutoThemeSwitchTypeCollection[1]) && DevicePositionService.IsInitialized && DevicePositionService.IsLoaded)
            {
                UpdateDevicePositionInformation();
            }
        }

        /// <summary>
        /// 注册表内容发生变更时触发的事件
        /// </summary>
        private void OnNotifyKeyValueChanged(object sender, string key)
        {
            if (string.Equals(key, @"Control Panel\Desktop") || string.Equals(key, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Wallpapers") || string.Equals(key, @"Control Panel\Colors"))
            {
                synchronizationContext.Post(async (_) =>
                {
                    await InitializeSystemThemeSettingsAsync();
                }, null);

                // 注册的变化通知在使用一次后就消失了，需要重新注册
                RegistryHelper.MonitorRegistryValueChange(Registry.CurrentUser, key);
            }
        }

        /// <summary>
        /// 应用程序即将关闭时发生的事件
        /// </summary>
        private async void OnApplicationExit()
        {
            try
            {
                GlobalNotificationService.ApplicationExit -= OnApplicationExit;
                if (IsAutoThemeSwitchEnable && Equals(SelectedAutoThemeSwitchType, AutoThemeSwitchTypeCollection[1]) && DevicePositionService.IsInitialized)
                {
                    await UnInitializeDeviceServiceAsync();
                    Latitude = NotAvailableString;
                    Longitude = NotAvailableString;
                    SunriseTime = NotAvailableString;
                    SunsetTime = NotAvailableString;
                }
            }
            catch (Exception e)
            {
                LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(ThemeSwitchPage), nameof(OnApplicationExit), 1, e);
            }
        }

        #endregion 第五部分：挂载事件处理

        #region 第六部分：数据操作与业务逻辑

        /// <summary>
        /// 初始化数据
        /// </summary>
        private async Task InitializeDataAsync()
        {
            SystemThemeStyleCollection.Add(new() { SelectedValue = ElementTheme.Light, DisplayMember = LightString });
            SystemThemeStyleCollection.Add(new() { SelectedValue = ElementTheme.Dark, DisplayMember = DarkString });
            AppThemeStyleCollection.Add(new() { SelectedValue = ElementTheme.Light, DisplayMember = LightString });
            AppThemeStyleCollection.Add(new() { SelectedValue = ElementTheme.Dark, DisplayMember = DarkString });
            AutoThemeSwitchTypeCollection.Add(new() { SelectedValue = AutoThemeSwitchService.AutoThemeSwitchTypeCollection[0], DisplayMember = AutoThemeSwitchTypeFixedTimeString });
            AutoThemeSwitchTypeCollection.Add(new() { SelectedValue = AutoThemeSwitchService.AutoThemeSwitchTypeCollection[1], DisplayMember = AutoThemeSwitchTypeSunriseSunsetString });
            AutoThemeSwitchTypeCollection.Add(new() { SelectedValue = AutoThemeSwitchService.AutoThemeSwitchTypeCollection[2], DisplayMember = AutoThemeSwitchTypeDarkModeString });
            IsAutoThemeSwitchEnable = AutoThemeSwitchService.AutoThemeSwitchEnable;
            IsAutoSwitchSystemTheme = AutoThemeSwitchService.AutoSwitchSystemTheme;
            IsAutoSwitchAppTheme = AutoThemeSwitchService.AutoSwitchAppTheme;
            IsShowColorInDarkTheme = AutoThemeSwitchService.IsShowColorInDarkTheme;
            SystemThemeLightTime = AutoThemeSwitchService.SystemThemeLightTime;
            SystemThemeDarkTime = AutoThemeSwitchService.SystemThemeDarkTime;
            AppThemeLightTime = AutoThemeSwitchService.AppThemeLightTime;
            AppThemeDarkTime = AutoThemeSwitchService.AppThemeDarkTime;
            SunriseOffset = AutoThemeSwitchService.SunriseOffset;
            SunsetOffset = AutoThemeSwitchService.SunsetOffset;
            SelectedSystemThemeStyle = SystemThemeStyleCollection[0];
            SelectedAppThemeStyle = AppThemeStyleCollection[0];
            SelectedAutoThemeSwitchType = AutoThemeSwitchTypeCollection[0];
            Longitude = NotAvailableString;
            Latitude = NotAvailableString;
            SunriseTime = NotAvailableString;
            SunsetTime = NotAvailableString;
            RegistryHelper.NotifyKeyValueChanged += OnNotifyKeyValueChanged;
            int length = 0;
            if (Kernel32Library.GetCurrentPackageFamilyName(ref length, null) is not (int)Kernel32Library.APPMODEL_ERROR_NO_PACKAGE)
            {
                StringBuilder packageFamilyNameBuilder = new(length + 1);
                Kernel32Library.GetCurrentPackageFamilyName(ref length, packageFamilyNameBuilder);
                packageFamilyName = Convert.ToString(packageFamilyNameBuilder);
            }
            GlobalNotificationService.ApplicationExit += OnApplicationExit;
            await Task.Run(() =>
            {
                desktopWallpaper = (IDesktopWallpaper)Activator.CreateInstance(Type.GetTypeFromCLSID(CLSID_DesktopWallpaper));
                RegistryHelper.MonitorRegistryValueChange(Registry.CurrentUser, @"Control Panel\Desktop");
                RegistryHelper.MonitorRegistryValueChange(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Wallpapers");
                RegistryHelper.MonitorRegistryValueChange(Registry.CurrentUser, @"Control Panel\Colors");
            });
        }

        /// <summary>
        /// 初始化系统主题设置内容
        /// </summary>
        internal async Task InitializeSystemThemeSettingsAsync()
        {
            Dictionary<string, object> wallpaperDict = await GetWallpaperInfoAsync();

            string wallpaper = Convert.ToString(wallpaperDict["Wallpaper"]);

            if (!string.IsNullOrEmpty(wallpaper))
            {
                try
                {
                    SystemAppImage = new BitmapImage()
                    {
                        UriSource = new(wallpaper)
                    };
                }
                catch (Exception e)
                {
                    LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(ThemeSwitchPage), nameof(InitializeSystemThemeSettingsAsync), 1, e);
                }
            }
            else
            {
                SystemAppImage = null;
            }

            SystemAppBackground = new SolidColorBrush((Color)wallpaperDict["Color"]);

            ElementTheme systemTheme = await Task.Run(GetSystemTheme);
            SelectedSystemThemeStyle = SystemThemeStyleCollection.FirstOrDefault(item => Equals(item.SelectedValue, systemTheme));

            ElementTheme appTheme = await Task.Run(GetAppTheme);
            SystemAppTheme = appTheme;
            SelectedAppThemeStyle = AppThemeStyleCollection.FirstOrDefault(item => Equals(item.SelectedValue, appTheme));

            SelectedAutoThemeSwitchType = AutoThemeSwitchTypeCollection.FirstOrDefault(item => string.Equals(Convert.ToString(item.SelectedValue), AutoThemeSwitchService.AutoThemeSwitchType, StringComparison.OrdinalIgnoreCase));
            IsShowThemeColorInStartAndTaskbarEnabled = Equals(SelectedSystemThemeStyle, SystemThemeStyleCollection[1]);
            bool showThemeColorInStartAndTaskbar = await GetShowThemeColorInStartAndTaskbarAsync();
            IsShowThemeColorInStartAndTaskbar = showThemeColorInStartAndTaskbar;
            IsThemeSwitchNotificationEnabled = AutoThemeSwitchService.AutoThemeSwitchEnable && !await GetStartupTaskEnabledAsync();

            if (IsAutoThemeSwitchEnable && Equals(SelectedAutoThemeSwitchType, AutoThemeSwitchTypeCollection[1]) && !DevicePositionService.IsInitialized)
            {
                await InitializeDeviceServiceAsync();
            }
        }

        /// <summary>
        /// 初始化设备位置服务
        /// </summary>
        private async Task InitializeDeviceServiceAsync()
        {
            await Task.Run(() =>
            {
                try
                {
                    if (!DevicePositionService.IsInitialized)
                    {
                        // 先订阅再启动，避免错过首次同步通知，也避免启动重试后重复订阅。
                        DevicePositionService.StatusOrPositionChanged -= OnStatusOrPositionChanged;
                        DevicePositionService.StatusOrPositionChanged += OnStatusOrPositionChanged;
                        DevicePositionService.Initialize();
                    }
                }
                catch (Exception e)
                {
                    LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(ThemeSwitchPage), nameof(InitializeDeviceServiceAsync), 1, e);
                }
            });
        }

        /// <summary>
        /// 卸载设备位置服务
        /// </summary>
        private async Task UnInitializeDeviceServiceAsync()
        {
            await Task.Run(() =>
            {
                try
                {
                    if (DevicePositionService.IsInitialized)
                    {
                        DevicePositionService.UnInitialize();
                        DevicePositionService.StatusOrPositionChanged -= OnStatusOrPositionChanged;
                    }
                }
                catch (Exception e)
                {
                    LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(ThemeSwitchPage), nameof(UnInitializeDeviceServiceAsync), 1, e);
                }
            });
        }

        /// <summary>
        /// 位置或状态发生变化后触发的事件
        /// </summary>
        private async void OnStatusOrPositionChanged()
        {
            switch (DevicePositionService.GeoPositionStatus)
            {
                case GeoPositionStatus.Ready:
                    {
                        synchronizationContext.Post((_) =>
                        {
                            UpdateDevicePositionInformation();
                        }, null);
                        break;
                    }
                case GeoPositionStatus.Initializing:
                    {
                        synchronizationContext.Post((_) =>
                        {
                            Latitude = NotAvailableString;
                            Longitude = NotAvailableString;
                            SunriseTime = NotAvailableString;
                            SunsetTime = NotAvailableString;
                        }, null);
                        break;
                    }
                case GeoPositionStatus.NoData:
                    {
                        synchronizationContext.Post((_) =>
                        {
                            Latitude = NotAvailableString;
                            Longitude = NotAvailableString;
                            SunriseTime = NotAvailableString;
                            SunsetTime = NotAvailableString;
                        }, null);
                        break;
                    }
                case GeoPositionStatus.Disabled:
                    {
                        synchronizationContext.Post((_) =>
                        {
                            Latitude = NotAvailableString;
                            Longitude = NotAvailableString;
                            SunriseTime = NotAvailableString;
                            SunsetTime = NotAvailableString;
                        }, null);
                        break;
                    }
                default:
                    {
                        synchronizationContext.Post((_) =>
                        {
                            Latitude = NotAvailableString;
                            Longitude = NotAvailableString;
                            SunriseTime = NotAvailableString;
                            SunsetTime = NotAvailableString;
                        }, null);
                        break;
                    }
            }

            // 如果定位服务被禁用，直接卸载当前服务
            if (DevicePositionService.Permission is GeoPositionPermission.Denied || DevicePositionService.GeoPositionStatus is GeoPositionStatus.Disabled)
            {
                try
                {
                    DevicePositionService.StatusOrPositionChanged -= OnStatusOrPositionChanged;
                    synchronizationContext.Post(async (_) =>
                    {
                        await MainWindow.Current.ShowNotificationAsync(new(OperationKind.DevicePositionInitializeFailed));
                    }, null);
                }
                catch (Exception e)
                {
                    LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(ThemeSwitchPage), nameof(OnStatusOrPositionChanged), 1, e);
                }
            }
        }

        /// <summary>
        /// 获取桌面壁纸信息
        /// </summary>
        private async Task<Dictionary<string, object>> GetWallpaperInfoAsync()
        {
            return await Task.Run(() =>
            {
                Dictionary<string, object> wallpaperDict = [];
                if (desktopWallpaper.GetWallpaper(System.Windows.Forms.Screen.PrimaryScreen.DeviceName, out string wallpaper) is 0 && File.Exists(wallpaper))
                {
                    wallpaperDict.Add("Wallpaper", wallpaper);
                    wallpaperDict.Add("Color", Colors.Black);
                }
                else
                {
                    wallpaperDict.Add("Wallpaper", string.Empty);
                }

                if (!wallpaperDict.ContainsKey("Color"))
                {
                    if (desktopWallpaper.GetBackgroundColor(out uint color) is 0)
                    {
                        System.Drawing.Color classicColor = System.Drawing.ColorTranslator.FromWin32((int)color);
                        wallpaperDict.Add("Color", Color.FromArgb(classicColor.A, classicColor.R, classicColor.G, classicColor.B));
                    }
                    else
                    {
                        wallpaperDict.Add("Color", Colors.Black);
                    }
                }

                return wallpaperDict;
            });
        }

        /// <summary>
        /// 获取系统主题样式
        /// </summary>
        private ElementTheme GetSystemTheme()
        {
            return RegistryHelper.ReadRegistryKey<bool>(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "SystemUsesLightTheme") ? ElementTheme.Light : ElementTheme.Dark;
        }

        /// <summary>
        /// 设置系统主题样式
        /// </summary>
        private void SetSystemTheme(int systemTheme, bool isShowThemeColorInStartAndTaskbar)
        {
            Task.Run(() =>
            {
                RegistryHelper.SaveRegistryKey(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "SystemUsesLightTheme", systemTheme);
                RegistryHelper.SaveRegistryKey(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "ColorPrevalence", isShowThemeColorInStartAndTaskbar);
                SendThemeChangeNotification();
            });
        }

        /// <summary>
        /// 获取应用主题样式
        /// </summary>
        private ElementTheme GetAppTheme()
        {
            return RegistryHelper.ReadRegistryKey<bool>(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme") ? ElementTheme.Light : ElementTheme.Dark;
        }

        /// <summary>
        /// 设置应用主题样式
        /// </summary>
        private void SetAppTheme(int appTheme)
        {
            Task.Run(() =>
            {
                RegistryHelper.SaveRegistryKey(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", appTheme);
                SendThemeChangeNotification();
            });
        }

        /// <summary>
        /// 获取在“开始菜单”和任务栏中显示主题色设置值
        /// </summary>
        private async Task<bool> GetShowThemeColorInStartAndTaskbarAsync()
        {
            return await Task.Run(() =>
            {
                return RegistryHelper.ReadRegistryKey<bool>(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "ColorPrevalence");
            });
        }

        /// <summary>
        /// 设置在“开始菜单”和任务栏中显示主题色设置值
        /// </summary>
        private async Task SetShowThemeColorInStartAndTaskbarAsync(bool isShowThemeColorInStartAndTaskbar)
        {
            await Task.Run(() =>
            {
                RegistryHelper.SaveRegistryKey(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "ColorPrevalence", isShowThemeColorInStartAndTaskbar);
                SendThemeChangeNotification();
            });
        }

        /// <summary>
        /// 发送主题切换通知消息
        /// </summary>
        private void SendThemeChangeNotification()
        {
            // 消息参数只用于本次同步广播，超时或异常也应释放分配的非托管内存。
            nint parameter = Marshal.StringToHGlobalUni("ImmersiveColorSet");
            try
            {
                User32Library.SendMessageTimeout(0xffff, WindowMessage.WM_SETTINGCHANGE, 0, parameter, SMTO.SMTO_ABORTIFHUNG, 50, out _);
            }
            finally
            {
                Marshal.FreeHGlobal(parameter);
            }
        }

        /// <summary>
        /// 获取信息栏显示状态
        /// </summary>
        private Visibility GetInfoBarVisibility(bool isManualCloseInfoBar, bool isThemeSwitchNotificationEnabled)
        {
            return !isManualCloseInfoBar && isThemeSwitchNotificationEnabled ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>
        /// 获取启动任务状态
        /// </summary>
        private async Task<bool> GetStartupTaskEnabledAsync()
        {
            return await Task.Run(() =>
            {
                int state = RegistryHelper.ReadRegistryKey<int>(Registry.CurrentUser, string.Format(@"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\SystemAppData\{0}\ThemeSwitch", packageFamilyName), "State");
                return state is 2 || state is 4;
            });
        }

        /// <summary>
        /// 设置启动任务状态
        /// </summary>
        private async Task SetStartupTaskEnabledAsync(int state)
        {
            await Task.Run(() =>
            {
                RegistryHelper.SaveRegistryKey(Registry.CurrentUser, string.Format(@"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\SystemAppData\{0}\ThemeSwitch", packageFamilyName), "State", state);
            });
        }

        /// <summary>
        /// 保存主题设置
        /// </summary>
        private async Task SaveThemeSettingsAsync(bool autoThemeSwitchEnable, string autoThemeSwitchType, bool autoSwitchSystemTheme, bool autoSwitchAppTheme, bool isShowColorInDarkTheme, TimeSpan systemThemeLightTime, TimeSpan systemThemeDarkTime, TimeSpan appThemeLightTime, TimeSpan appThemeDarkTime, int suriseOffset, int sunsetOffset)
        {
            await Task.Run(() =>
            {
                AutoThemeSwitchService.SetAutoThemeSwitchEnable(autoThemeSwitchEnable);
                if (!string.IsNullOrEmpty(autoThemeSwitchType))
                {
                    AutoThemeSwitchService.SetAutoThemeSwitchType(autoThemeSwitchType);
                }
                AutoThemeSwitchService.SetAutoSwitchSystemTheme(autoSwitchSystemTheme);
                AutoThemeSwitchService.SetAutoSwitchAppTheme(autoSwitchAppTheme);
                AutoThemeSwitchService.SetIsShowColorInDarkTheme(isShowColorInDarkTheme);
                AutoThemeSwitchService.SetSystemThemeLightTime(systemThemeLightTime);
                AutoThemeSwitchService.SetSystemThemeDarkTime(systemThemeDarkTime);
                AutoThemeSwitchService.SetAppThemeLightTime(appThemeLightTime);
                AutoThemeSwitchService.SetAppThemeDarkTime(appThemeDarkTime);
                AutoThemeSwitchService.SetSunriseOffset(suriseOffset);
                AutoThemeSwitchService.SetSunsetOffset(sunsetOffset);
            });
        }

        /// <summary>
        /// 更新设备地理位置信息
        /// </summary>
        private void UpdateDevicePositionInformation()
        {
            Latitude = Convert.ToString(DevicePositionService.Latitude);
            Longitude = Convert.ToString(DevicePositionService.Longitude);
            // 日期只读取一次，避免跨午夜时混用两天的年月日。
            DateTime today = DateTime.Today;
            SunTimes sunTime = SunRiseSetHelper.CalculateSunriseSunset(DevicePositionService.Latitude, DevicePositionService.Longitude, today.Year, today.Month, today.Day);

            // 正常地区时间
            if (sunTime.HasSunrise && sunTime.HasSunset)
            {
                IsPolarDayRegion = false;
                IsPolarNightRegion = false;
                TimeSpan standardSunriseTime = new(sunTime.SunriseHour, sunTime.SunriseMinute, 0);
                TimeSpan standardSunsetTime = new(sunTime.SunsetHour, sunTime.SunsetMinute, 0);
                TimeSpan calculatedSunriseTime = standardSunriseTime + TimeSpan.FromMinutes(SunriseOffset);
                TimeSpan calculatedSunsetTime = standardSunsetTime + TimeSpan.FromMinutes(SunsetOffset);
                TimeSpan sunriseTime = new(calculatedSunriseTime.Hours, calculatedSunriseTime.Minutes, 0);
                TimeSpan sunsetTime = new(calculatedSunsetTime.Hours, calculatedSunsetTime.Minutes, 0);

                // 先校验完整偏移值，负时间或次日时间取 Hours 后会丢失日期信息。
                if (calculatedSunriseTime >= TimeSpan.Zero && calculatedSunsetTime < TimeSpan.FromDays(1) && calculatedSunriseTime < calculatedSunsetTime)
                {
                    SunriseTime = sunriseTime.ToString(@"hh\:mm");
                    SunsetTime = sunsetTime.ToString(@"hh\:mm");
                }
                else
                {
                    SunriseOffset = 0;
                    SunsetOffset = 0;
                    SunriseTime = standardSunriseTime.ToString(@"hh\:mm");
                    SunsetTime = standardSunsetTime.ToString(@"hh\:mm");
                }
            }
            // 极圈过渡期可能只有一个事件。缺少另一个事件时不能将 -1 作为有效时间。
            else if (sunTime.HasSunrise || sunTime.HasSunset)
            {
                IsPolarDayRegion = false;
                IsPolarNightRegion = false;
                SunriseTime = sunTime.HasSunrise ? new TimeSpan(sunTime.SunriseHour, sunTime.SunriseMinute, 0).ToString(@"hh\:mm") : NotAvailableString;
                SunsetTime = sunTime.HasSunset ? new TimeSpan(sunTime.SunsetHour, sunTime.SunsetMinute, 0).ToString(@"hh\:mm") : NotAvailableString;
            }
            // 极地地区时间
            else
            {
                SunriseOffset = 0;
                SunsetOffset = 0;

                // 计算结果已包含纬度方向。XAML 用反向可见性隐藏无效时间，
                // 因此极昼应显示日落位置的提示，极夜应显示日出位置的提示。
                IsPolarDayRegion = sunTime.IsPolarDay;
                IsPolarNightRegion = sunTime.IsPolarNight;
                SunriseTime = sunTime.IsPolarNight ? PolarNightString : NotAvailableString;
                SunsetTime = sunTime.IsPolarDay ? PolarDayString : NotAvailableString;
            }
        }

        /// <summary>
        /// 打开自动切换主题程序
        /// </summary>
        private void OpenAutoSwitchProgram()
        {
            Task.Run(() =>
            {
                try
                {
                    ProcessStartInfo startInfo = new()
                    {
                        UseShellExecute = true,
                        WorkingDirectory = Environment.CurrentDirectory,
                        FileName = Path.Combine(Path.GetDirectoryName(System.Windows.Forms.Application.ExecutablePath), "ThemeSwitch.exe"),
                        Verb = "open"
                    };
                    Process.Start(startInfo);
                }
                catch (Exception e)
                {
                    LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(ThemeSwitchPage), nameof(OpenAutoSwitchProgram), 1, e);
                }
            });
        }

        /// <summary>
        /// 获取自动切换系统主题时间显示状态值
        /// </summary>
        private Visibility GetAutoSwitchSystemThemeTimeVisibility(object selectedAutoThemeSwitchType, bool isAutoSwitchSystemTheme)
        {
            return Equals(selectedAutoThemeSwitchType, AutoThemeSwitchTypeCollection[0].SelectedValue) && isAutoSwitchSystemTheme ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>
        /// 获取自动切换应用主题时间显示状态值
        /// </summary>
        private Visibility GetAutoSwitchAppThemeTimeVisibility(object selectedAutoThemeSwitchType, bool isAutoSwitchAppTheme)
        {
            return Equals(selectedAutoThemeSwitchType, AutoThemeSwitchTypeCollection[0].SelectedValue) && isAutoSwitchAppTheme ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>
        /// 获取自动切换主题类型值
        /// </summary>
        private Visibility GetAutoThemeSwitchTypeVisibility(bool isAutoThemeSwitchEnable, object selectedAutoThemeSwitchType, object comparedAutoThemeSwitchType)
        {
            return isAutoThemeSwitchEnable && string.Equals(Convert.ToString(selectedAutoThemeSwitchType), Convert.ToString(comparedAutoThemeSwitchType)) ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>
        /// 打开系统个性化
        /// </summary>
        private void OpenPersonalize()
        {
            Task.Run(() =>
            {
                try
                {
                    Process.Start("ms-settings:colors");
                }
                catch (Exception e)
                {
                    LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(ThemeSwitchPage), nameof(OpenPersonalize), 1, e);
                }
            });
        }

        /// <summary>
        /// 打开系统位置设置
        /// </summary>
        private void OpenSystemPositionSettings()
        {
            Task.Run(() =>
            {
                try
                {
                    Process.Start("ms-settings:privacy-location");
                }
                catch (Exception e)
                {
                    LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(ThemeSwitchPage), nameof(OpenSystemPositionSettings), 1, e);
                }
            });
        }

        private bool GetIsNotPolarRegion(bool isPolarDayRegion, bool isPolarNightRegion)
        {
            return !(isPolarDayRegion || isPolarNightRegion);
        }

        #endregion 第六部分：数据操作与业务逻辑
    }
}
