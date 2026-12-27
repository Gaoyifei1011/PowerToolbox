using Microsoft.Win32;
using System;
using System.Device.Location;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using ThemeSwitch.Extensions.DataType.Classes;
using ThemeSwitch.Extensions.DataType.Enums;
using ThemeSwitch.Helpers.Root;
using ThemeSwitch.Services.Controls.Settings;
using ThemeSwitch.Services.Position;
using ThemeSwitch.Services.Root;
using ThemeSwitch.WindowsAPI.PInvoke.User32;

// 抑制 CA1806 警告
#pragma warning disable CA1806

namespace ThemeSwitch
{
    /// <summary>
    /// 主题切换 桌面程序
    /// </summary>
    internal static class Program
    {
        private static readonly System.Timers.Timer timer = new()
        {
            Interval = 10000,
            Enabled = false
        };

        internal static ManualResetEvent ManualResetEvent { get; set; }

        /// <summary>
        /// 主题切换后台程序
        /// </summary>
        [STAThread]
        internal static void Main()
        {
            if (!RuntimeHelper.IsMSIX)
            {
                try
                {
                    Process.Start("powertoolbox:");
                }
                catch (Exception)
                { }
                return;
            }

            using Mutex mutex = new(true, nameof(ThemeSwitch), out bool createdNew);

            // 将命名互斥体保留到主线程退出，避免等待期间被提前回收导致第二个后台进程启动。
            if (!createdNew)
            {
                return;
            }
            InitializeProgramResources();
            AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
            if (AutoThemeSwitchService.AutoThemeSwitchEnable)
            {
                ManualResetEvent = new(false);
                timer.Elapsed += OnElapsed;
                timer.Start();
                ManualResetEvent.WaitOne();
                timer.Stop();
                timer.Elapsed -= OnElapsed;
                ManualResetEvent.Dispose();
                ManualResetEvent = null;
            }
        }

        /// <summary>
        /// 处理应用非 UI 线程异常
        /// </summary>
        private static void OnUnhandledException(object sender, UnhandledExceptionEventArgs args)
        {
            LogService.WriteLog(TraceEventType.Warning, nameof(ThemeSwitch), nameof(Program), nameof(OnUnhandledException), 1, args.ExceptionObject as Exception);
        }

        /// <summary>
        /// 时间流逝触发的事件
        /// </summary>
        private static async void OnElapsed(object sender, ElapsedEventArgs args)
        {
            // 上一次定位或广播超过定时间隔时跳过本轮，不让两个回调同时修改设置。
            if (Interlocked.Exchange(ref updating, 1) is not 0)
            {
                return;
            }
            try
            {
                await UpdateThemeAsync();
            }
            catch (Exception e)
            {
                LogService.WriteLog(TraceEventType.Error, nameof(ThemeSwitch), nameof(Program), nameof(OnElapsed), 1, e);
            }
            finally
            {
                Interlocked.Exchange(ref updating, 0);
            }
        }

        private static int updating;

        private static async Task UpdateThemeAsync()
        {
            AutoThemeSwitchService.InitializeOrUpdateAutoThemeSwitch();

            // 已启用自动切换主题
            if (AutoThemeSwitchService.AutoThemeSwitchEnable)
            {
                // 固定时间段
                if (string.Equals(AutoThemeSwitchService.AutoThemeSwitchType, AutoThemeSwitchService.AutoThemeSwitchTypeCollection[0]))
                {
                    // 如果地理位置服务开启，关闭地理位置服务
                    if (DevicePositionService.IsInitialized)
                    {
                        await UnInitializeDeviceServiceAsync();
                    }

                    TimeSpan currentTime = DateTimeOffset.Now.TimeOfDay;

                    // 自动切换系统主题
                    if (AutoThemeSwitchService.AutoSwitchSystemTheme)
                    {
                        SetSystemTheme(currentTime, AutoThemeSwitchService.SystemThemeLightTime, AutoThemeSwitchService.SystemThemeDarkTime, AutoThemeSwitchService.IsShowColorInDarkTheme);
                    }

                    // 自动切换应用主题
                    if (AutoThemeSwitchService.AutoSwitchAppTheme)
                    {
                        SetAppTheme(currentTime, AutoThemeSwitchService.AppThemeLightTime, AutoThemeSwitchService.AppThemeDarkTime);
                    }
                }
                // 日落日出
                else if (Equals(AutoThemeSwitchService.AutoThemeSwitchType, AutoThemeSwitchService.AutoThemeSwitchTypeCollection[1]))
                {
                    if (DevicePositionService.IsInitialized)
                    {
                        ApplySolarTheme();
                    }
                    else
                    {
                        await InitializeDeviceServiceAsync();
                    }
                }
                // 夜间模式
                else if (Equals(AutoThemeSwitchService.AutoThemeSwitchType, AutoThemeSwitchService.AutoThemeSwitchTypeCollection[2]))
                {
                    // 如果地理位置服务开启，关闭地理位置服务
                    if (DevicePositionService.IsInitialized)
                    {
                        await UnInitializeDeviceServiceAsync();
                    }

                    // 自动切换系统主题
                    if (AutoThemeSwitchService.AutoSwitchSystemTheme)
                    {
                        if (IsNightLightEnabled())
                        {
                            bool isModified = SetSystemDarkTheme(AutoThemeSwitchService.IsShowColorInDarkTheme);

                            if (isModified)
                            {
                                SendThemeChangeNotification();
                            }
                        }
                        else
                        {
                            bool isModified = SetSystemLightTheme();

                            if (isModified)
                            {
                                SendThemeChangeNotification();
                            }
                        }

                        // 自动切换应用主题
                        if (AutoThemeSwitchService.AutoSwitchAppTheme)
                        {
                            if (IsNightLightEnabled())
                            {
                                bool isModified = SetAppDarkTheme();

                                if (isModified)
                                {
                                    SendThemeChangeNotification();
                                }
                            }
                            else
                            {
                                bool isModified = SetAppLightTheme();

                                if (isModified)
                                {
                                    SendThemeChangeNotification();
                                }
                            }
                        }
                    }
                }
            }
            else
            {
                timer.Stop();
                ManualResetEvent?.Set();
            }
        }

        /// <summary>
        /// 加载应用程序所需的资源
        /// </summary>
        private static void InitializeProgramResources()
        {
            LogService.Initialize();
            AutoThemeSwitchService.InitializeOrUpdateAutoThemeSwitch();
        }

        /// <summary>
        /// 浅色时间段采用左闭右开区间，开始那一分钟立即生效，结束时立即切换深色。
        /// 跨午夜时取两段的并集。两时刻相同时保留原先全天浅色的行为。
        /// </summary>
        private static bool IsLightTime(TimeSpan currentTime, TimeSpan lightTime, TimeSpan darkTime)
        {
            return lightTime < darkTime
                ? currentTime >= lightTime && currentTime < darkTime
                : currentTime >= lightTime || currentTime < darkTime;
        }

        private static void SetSystemTheme(TimeSpan currentTime, TimeSpan lightTime, TimeSpan darkTime, bool isShowColorInDarkTheme)
        {
            bool changed = IsLightTime(currentTime, lightTime, darkTime) ? SetSystemLightTheme() : SetSystemDarkTheme(isShowColorInDarkTheme);
            if (changed)
            {
                SendThemeChangeNotification();
            }
        }

        private static void SetAppTheme(TimeSpan currentTime, TimeSpan lightTime, TimeSpan darkTime)
        {
            bool changed = IsLightTime(currentTime, lightTime, darkTime) ? SetAppLightTheme() : SetAppDarkTheme();
            if (changed)
            {
                SendThemeChangeNotification();
            }
        }

        private static void SendThemeChangeNotification()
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
        /// 定时轮询与定位回调使用同一套规则，避免刚定位成功的结果被下一次轮询覆盖。
        /// </summary>
        private static void ApplySolarTheme()
        {
            DateTime now = DateTime.Now;
            TimeSpan currentTime = now.TimeOfDay;
            // 未取得位置或当天只有一个日出、日落事件时，沿用用户设置的固定时间。
            TimeSpan systemLight = AutoThemeSwitchService.SystemThemeLightTime;
            TimeSpan systemDark = AutoThemeSwitchService.SystemThemeDarkTime;
            TimeSpan appLight = AutoThemeSwitchService.AppThemeLightTime;
            TimeSpan appDark = AutoThemeSwitchService.AppThemeDarkTime;
            if (DevicePositionService.IsLoaded)
            {
                SunTimes sun = SunRiseSetHelper.CalculateSunriseSunset(DevicePositionService.Latitude,
                    DevicePositionService.Longitude, now.Year, now.Month, now.Day);
                if (sun.HasSunrise && sun.HasSunset)
                {
                    TimeSpan sunrise = new(sun.SunriseHour, sun.SunriseMinute, 0);
                    TimeSpan sunset = new(sun.SunsetHour, sun.SunsetMinute, 0);
                    TimeSpan light = sunrise + TimeSpan.FromMinutes(AutoThemeSwitchService.SunriseOffset);
                    TimeSpan dark = sunset + TimeSpan.FromMinutes(AutoThemeSwitchService.SunsetOffset);
                    // 与设置页的预览一致。偏移超出当天或使顺序颠倒时回退到未偏移的时刻。
                    bool valid = light >= TimeSpan.Zero && dark < TimeSpan.FromDays(1) && light < dark;
                    systemLight = appLight = valid ? light : sunrise;
                    systemDark = appDark = valid ? dark : sunset;
                }
                else if (!sun.HasSunrise && !sun.HasSunset && (sun.IsPolarDay || sun.IsPolarNight))
                {
                    // 极昼、极夜已由日照算法按实际纬度判定，两半球都直接使用判定结果。
                    bool changed = false;
                    if (AutoThemeSwitchService.AutoSwitchSystemTheme)
                    {
                        changed = sun.IsPolarDay ? SetSystemLightTheme() : SetSystemDarkTheme(AutoThemeSwitchService.IsShowColorInDarkTheme);
                    }
                    if (AutoThemeSwitchService.AutoSwitchAppTheme)
                    {
                        // 不能用短路或跳过第二次设置，两个主题都变更后只广播一次。
                        changed |= sun.IsPolarDay ? SetAppLightTheme() : SetAppDarkTheme();
                    }
                    if (changed)
                    {
                        SendThemeChangeNotification();
                    }
                    return;
                }
            }

            if (AutoThemeSwitchService.AutoSwitchSystemTheme)
            {
                SetSystemTheme(currentTime, systemLight, systemDark, AutoThemeSwitchService.IsShowColorInDarkTheme);
            }
            if (AutoThemeSwitchService.AutoSwitchAppTheme)
            {
                SetAppTheme(currentTime, appLight, appDark);
            }
        }

        /// <summary>
        /// 设置系统浅色主题
        /// </summary>
        private static bool SetSystemLightTheme()
        {
            bool isModified = false;

            if (GetSystemTheme() is ElementTheme.Dark)
            {
                RegistryHelper.SaveRegistryKey(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "SystemUsesLightTheme", 1);
                isModified = true;
            }

            if (RegistryHelper.ReadRegistryKey<int>(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "ColorPrevalence") is 1)
            {
                RegistryHelper.SaveRegistryKey(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "ColorPrevalence", 0);
                isModified = true;
            }

            return isModified;
        }

        /// <summary>
        /// 设置系统深色主题
        /// </summary>
        private static bool SetSystemDarkTheme(bool isShowColorInDarkTheme)
        {
            bool isModified = false;

            if (GetSystemTheme() is ElementTheme.Light)
            {
                RegistryHelper.SaveRegistryKey(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "SystemUsesLightTheme", 0);
                isModified = true;
            }

            if (isShowColorInDarkTheme && RegistryHelper.ReadRegistryKey<int>(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "ColorPrevalence") is 0)
            {
                RegistryHelper.SaveRegistryKey(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "ColorPrevalence", 1);
                isModified = true;
            }

            return isModified;
        }

        /// <summary>
        /// 设置应用浅色主题
        /// </summary>
        private static bool SetAppLightTheme()
        {
            bool isModified = false;

            if (GetAppTheme() is ElementTheme.Dark)
            {
                RegistryHelper.SaveRegistryKey(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1);
                isModified = true;
            }

            return isModified;
        }

        /// <summary>
        /// 设置应用深色主题
        /// </summary>
        private static bool SetAppDarkTheme()
        {
            bool isModified = false;

            if (GetAppTheme() is ElementTheme.Light)
            {
                RegistryHelper.SaveRegistryKey(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 0);
                isModified = true;
            }

            return isModified;
        }

        /// <summary>
        /// 初始化设备位置服务
        /// </summary>
        private static async Task InitializeDeviceServiceAsync()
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
                    LogService.WriteLog(TraceEventType.Error, nameof(ThemeSwitch), nameof(Program), nameof(InitializeDeviceServiceAsync), 1, e);
                }
            });
        }

        /// <summary>
        /// 卸载设备位置服务
        /// </summary>
        private static async Task UnInitializeDeviceServiceAsync()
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
                    LogService.WriteLog(TraceEventType.Error, nameof(ThemeSwitch), nameof(Program), nameof(UnInitializeDeviceServiceAsync), 1, e);
                }
            });
        }

        /// <summary>
        /// 位置或状态发生变化后触发的事件
        /// </summary>
        private static void OnStatusOrPositionChanged()
        {
            // 延迟送达的事件不应覆盖用户刚切换的固定时间或夜间模式设置。
            if (!AutoThemeSwitchService.AutoThemeSwitchEnable ||
                !Equals(AutoThemeSwitchService.AutoThemeSwitchType, AutoThemeSwitchService.AutoThemeSwitchTypeCollection[1]))
            {
                return;
            }
            if (DevicePositionService.GeoPositionStatus is GeoPositionStatus.Ready)
            {
                ApplySolarTheme();
            }

            // 如果定位服务被禁用，直接卸载当前服务，并使用固定时间段数据
            if (DevicePositionService.Permission is GeoPositionPermission.Denied || DevicePositionService.GeoPositionStatus is GeoPositionStatus.Disabled)
            {
                try
                {
                    TimeSpan currentTime = DateTimeOffset.Now.TimeOfDay;

                    // 自动切换系统主题
                    if (AutoThemeSwitchService.AutoSwitchSystemTheme)
                    {
                        SetSystemTheme(currentTime, AutoThemeSwitchService.SystemThemeLightTime, AutoThemeSwitchService.SystemThemeDarkTime, AutoThemeSwitchService.IsShowColorInDarkTheme);
                    }

                    // 自动切换应用主题
                    if (AutoThemeSwitchService.AutoSwitchAppTheme)
                    {
                        SetAppTheme(currentTime, AutoThemeSwitchService.AppThemeLightTime, AutoThemeSwitchService.AppThemeDarkTime);
                    }

                    DevicePositionService.StatusOrPositionChanged -= OnStatusOrPositionChanged;
                }
                catch (Exception e)
                {
                    LogService.WriteLog(TraceEventType.Error, nameof(ThemeSwitch), nameof(Program), nameof(OnStatusOrPositionChanged), 1, e);
                }
            }
        }

        /// <summary>
        /// 获取系统主题样式
        /// </summary>
        private static ElementTheme GetSystemTheme()
        {
            return RegistryHelper.ReadRegistryKey<bool>(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "SystemUsesLightTheme") ? ElementTheme.Light : ElementTheme.Dark;
        }

        /// <summary>
        /// 获取应用主题样式
        /// </summary>
        private static ElementTheme GetAppTheme()
        {
            return RegistryHelper.ReadRegistryKey<bool>(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme") ? ElementTheme.Light : ElementTheme.Dark;
        }

        /// <summary>
        /// 获取系统夜间模式状态
        /// </summary>
        private static bool IsNightLightEnabled()
        {
            string blueLightReductionStateKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\CloudStore\Store\DefaultAccount\Current\default$windows.data.bluelightreduction.bluelightreductionstate\windows.data.bluelightreduction.bluelightreductionstate";
            object data = RegistryHelper.ReadRegistryKey<object>(Registry.CurrentUser, blueLightReductionStateKey, "Data");
            if (data is null)
            {
                return false;
            }
            return data is byte[] byteData && byteData.Length > 24 && byteData[23] is 0x10 && byteData[24] is 0x00;
        }
    }
}
