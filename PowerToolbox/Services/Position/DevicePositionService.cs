using PowerToolbox.Services.Root;
using System;
using System.Device.Location;
using System.Diagnostics;

namespace PowerToolbox.Services.Position
{
    /// <summary>
    /// 设备位置服务
    /// </summary>
    internal static class DevicePositionService
    {
        private static GeoCoordinateWatcher geoCoordinateWatcher = null;

        internal static GeoPositionStatus GeoPositionStatus { get; private set; } = GeoPositionStatus.NoData;

        internal static GeoPositionPermission Permission { get; private set; } = GeoPositionPermission.Unknown;

        internal static double Longitude { get; private set; }

        internal static double Latitude { get; private set; }

        internal static bool IsInitialized { get; private set; }

        internal static bool IsLoaded { get; private set; }

        internal static event Action StatusOrPositionChanged;

        /// <summary>
        /// 位置服务初始化
        /// </summary>
        internal static void Initialize()
        {
            try
            {
                if (!IsInitialized && geoCoordinateWatcher is null)
                {
                    geoCoordinateWatcher = new(GeoPositionAccuracy.Default)
                    {
                        MovementThreshold = 20
                    };
                    geoCoordinateWatcher.PositionChanged += OnPositionChanged;
                    geoCoordinateWatcher.StatusChanged += OnStatusChanged;
                    // Start 期间就可能收到状态回调。先建立状态，避免回调已关闭服务后又被标为已初始化。
                    IsInitialized = true;
                    geoCoordinateWatcher.Start();
                }
            }
            catch (Exception e)
            {
                LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DevicePositionService), nameof(Initialize), 1, e);
                UnInitialize();
            }
        }

        /// <summary>
        /// 位置服务卸载
        /// </summary>
        internal static void UnInitialize()
        {
            // 先取消当前引用，迟到的旧回调不能再覆盖新位置，启动失败时也允许下次重试。
            GeoCoordinateWatcher watcher = geoCoordinateWatcher;
            geoCoordinateWatcher = null;
            IsInitialized = false;
            IsLoaded = false;
            GeoPositionStatus = GeoPositionStatus.NoData;
            Permission = GeoPositionPermission.Unknown;
            Longitude = 0;
            Latitude = 0;
            if (watcher is null)
            {
                return;
            }

            try
            {
                using (watcher)
                {
                    watcher.PositionChanged -= OnPositionChanged;
                    watcher.StatusChanged -= OnStatusChanged;
                    watcher.Stop();
                }
            }
            catch (Exception e)
            {
                LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DevicePositionService), nameof(UnInitialize), 1, e);
            }
        }

        /// <summary>
        /// GeoCoordinateWatcher 类状态发生变化后触发的事件
        /// </summary>
        private static void OnStatusChanged(object sender, GeoPositionStatusChangedEventArgs args)
        {
            if (sender is not GeoCoordinateWatcher watcher || !ReferenceEquals(watcher, geoCoordinateWatcher))
            {
                return;
            }

            Permission = watcher.Permission;
            GeoPositionStatus = args.Status;
            GeoCoordinate location = args.Status is GeoPositionStatus.Ready ? watcher.Position.Location : null;
            // 从 Ready 转为 NoData 时，之前的成功标志必须一起失效。不能把 (0, 0) 当成新位置。
            IsLoaded = location is not null && !location.IsUnknown;
            if (!IsLoaded && args.Status is GeoPositionStatus.Ready)
            {
                GeoPositionStatus = GeoPositionStatus.NoData;
            }
            Latitude = IsLoaded ? location.Latitude : 0;
            Longitude = IsLoaded ? location.Longitude : 0;
            StatusOrPositionChanged?.Invoke();

            if (Permission is GeoPositionPermission.Denied || GeoPositionStatus is GeoPositionStatus.Disabled)
            {
                UnInitialize();
            }
        }

        /// <summary>
        /// 设备位置变化后触发的事件
        /// </summary>
        private static void OnPositionChanged(object sender, GeoPositionChangedEventArgs<GeoCoordinate> args)
        {
            // 首次 Ready 可能早于首个有效坐标，收到位置后再恢复可用状态。
            if (sender is GeoCoordinateWatcher watcher && ReferenceEquals(watcher, geoCoordinateWatcher) &&
                watcher.Status is GeoPositionStatus.Ready && !args.Position.Location.IsUnknown)
            {
                GeoPositionStatus = GeoPositionStatus.Ready;
                IsLoaded = true;
                Latitude = args.Position.Location.Latitude;
                Longitude = args.Position.Location.Longitude;
                StatusOrPositionChanged?.Invoke();
            }
        }
    }
}
