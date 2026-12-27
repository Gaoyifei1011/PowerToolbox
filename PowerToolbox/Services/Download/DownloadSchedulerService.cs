using PowerToolbox.Extensions.DataType.Classes;
using PowerToolbox.Extensions.DataType.Enums;
using PowerToolbox.Services.Root;
using PowerToolbox.Services.Settings;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

namespace PowerToolbox.Services.Download
{
    /// <summary>
    /// 下载调度服务
    /// </summary>
    internal static class DownloadSchedulerService
    {
        private static volatile bool isInitialized;
        private static string doEngineMode;

        internal static SemaphoreSlim DownloadSchedulerSemaphoreSlim { get; } = new(1, 1);

        internal static List<DownloadScheduler> DownloadSchedulerList { get; } = [];

        internal static event Action<DownloadScheduler> DownloadProgress;

        /// <summary>
        /// 下载状态发生改变时触发的事件
        /// </summary>
        private static void OnDownloadProgress(DownloadProgress downloadProgress)
        {
            if (!isInitialized || downloadProgress is null || string.IsNullOrEmpty(downloadProgress.DownloadID))
            {
                return;
            }

            // 在锁内更新活动列表并生成独立快照。通知订阅方时已经释放锁，
            // 避免回调查询任务总数时再次等待同一个 SemaphoreSlim。
            try
            {
                DownloadScheduler snapshot;
                DownloadSchedulerSemaphoreSlim.Wait();
                try
                {
                    if (!isInitialized)
                    {
                        return;
                    }
                    DownloadProgressState state = downloadProgress.DownloadProgressState;
                    DownloadScheduler item = DownloadSchedulerList.Find(entry => string.Equals(entry.DownloadID, downloadProgress.DownloadID));
                    if (item is null)
                    {
                        // 只有首次排队才能创建条目，忽略删除或完成后迟到的进度回调。
                        if (state != DownloadProgressState.Queued)
                        {
                            return;
                        }
                        item = new()
                        {
                            DownloadID = downloadProgress.DownloadID,
                            FileName = downloadProgress.FileName,
                            FilePath = downloadProgress.FilePath,
                            CompletedSize = downloadProgress.CompletedSize,
                            TotalSize = downloadProgress.TotalSize
                        };
                        DownloadSchedulerList.Add(item);
                    }

                    long now = Stopwatch.GetTimestamp();
                    item.DownloadSpeed = 0;
                    if (state is DownloadProgressState.Downloading)
                    {
                        // Aria2 已给出字节/秒。BITS 和传递优化的回调周期不固定，必须除以实际秒数。
                        double seconds = (now - item.TimeStamp) / (double)Stopwatch.Frequency;
                        if (string.Equals(doEngineMode, DownloadOptionsService.DoEngineModeCollection[2]))
                        {
                            item.DownloadSpeed = Math.Max(0, downloadProgress.DownloadSpeed);
                        }
                        else if (item.TimeStamp is not 0 && seconds > 0)
                        {
                            item.DownloadSpeed = Math.Max(0, downloadProgress.CompletedSize - item.CompletedSize) / seconds;
                        }
                    }

                    // 暂停和重新排队常携带零占位值，保留最后一次真实进度。失败也不伪造 1/1。
                    if (state is DownloadProgressState.Downloading or DownloadProgressState.Finished || (state is DownloadProgressState.Failed && downloadProgress.TotalSize > 0))
                    {
                        item.CompletedSize = downloadProgress.CompletedSize;
                        item.TotalSize = downloadProgress.TotalSize;
                    }
                    item.TimeStamp = state is DownloadProgressState.Queued or DownloadProgressState.Downloading ? now : 0;
                    item.DownloadProgressState = state;
                    snapshot = new()
                    {
                        DownloadID = item.DownloadID,
                        FileName = item.FileName,
                        FilePath = item.FilePath,
                        DownloadProgressState = state,
                        CompletedSize = item.CompletedSize,
                        TotalSize = item.TotalSize,
                        DownloadSpeed = item.DownloadSpeed
                    };
                    if (state is DownloadProgressState.Failed or DownloadProgressState.Finished or DownloadProgressState.Deleted)
                    {
                        DownloadSchedulerList.Remove(item);
                    }

                    // 多个引擎线程可能同时送达事件。按更新顺序排队，只允许一个线程负责发送。
                    notifications.Enqueue(snapshot);
                    if (dispatching)
                    {
                        return;
                    }
                    dispatching = true;
                }
                finally
                {
                    DownloadSchedulerSemaphoreSlim.Release();
                }

                while (true)
                {
                    DownloadSchedulerSemaphoreSlim.Wait();
                    try
                    {
                        if (notifications.Count is 0)
                        {
                            dispatching = false;
                            return;
                        }
                        snapshot = notifications.Dequeue();
                    }
                    finally
                    {
                        DownloadSchedulerSemaphoreSlim.Release();
                    }

                    try
                    {
                        DownloadProgress?.Invoke(snapshot);
                    }
                    catch (Exception e)
                    {
                        // 单次界面通知失败时仍要处理后续任务，不允许队列永久停在发送状态。
                        LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DownloadSchedulerService), nameof(OnDownloadProgress), 2, e);
                    }
                }
            }
            catch (Exception e)
            {
                LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DownloadSchedulerService), nameof(OnDownloadProgress), 1, e);
            }
        }

        private static readonly Queue<DownloadScheduler> notifications = new();
        private static bool dispatching;

        /// <summary>
        /// 初始化后台下载调度器
        /// 先检查当前网络状态信息，加载暂停任务信息，然后初始化下载监控任务
        /// </summary>
        internal static void InitializeDownloadScheduler()
        {
            if (!isInitialized)
            {
                isInitialized = true;

                // 获取当前下载引擎
                doEngineMode = DownloadOptionsService.DoEngineMode;

                // 初始化下载服务
                if (string.Equals(doEngineMode, DownloadOptionsService.DoEngineModeCollection[0]))
                {
                    DeliveryOptimizationService.DownloadProgress += OnDownloadProgress;
                }
                else if (string.Equals(doEngineMode, DownloadOptionsService.DoEngineModeCollection[1]))
                {
                    BitsService.Initialize();
                    BitsService.DownloadProgress += OnDownloadProgress;
                }
                else if (string.Equals(doEngineMode, DownloadOptionsService.DoEngineModeCollection[2]))
                {
                    Aria2Service.InitializeAria2Conf();
                    Aria2Service.Initialize();
                    Aria2Service.DownloadProgress += OnDownloadProgress;
                }
            }
        }

        /// <summary>
        /// 关闭下载监控任务
        /// </summary>
        internal static void CloseDownloadScheduler()
        {
            if (isInitialized)
            {
                isInitialized = false;

                // 已在执行的回调和窗口关闭检查仍可能访问此锁，不能在回调释放前 Dispose。
                DownloadSchedulerSemaphoreSlim.Wait();
                try
                {
                    notifications.Clear();
                    DownloadSchedulerList.Clear();
                }
                finally
                {
                    DownloadSchedulerSemaphoreSlim.Release();
                }

                // 注销下载服务
                try
                {
                    if (string.Equals(doEngineMode, DownloadOptionsService.DoEngineModeCollection[0]))
                    {
                        DeliveryOptimizationService.TerminateDownload();
                        DeliveryOptimizationService.DownloadProgress -= OnDownloadProgress;
                    }
                    else if (string.Equals(doEngineMode, DownloadOptionsService.DoEngineModeCollection[1]))
                    {
                        BitsService.TerminateDownload();
                        BitsService.DownloadProgress -= OnDownloadProgress;
                    }
                    else if (string.Equals(doEngineMode, DownloadOptionsService.DoEngineModeCollection[2]))
                    {
                        Aria2Service.Release();
                        Aria2Service.DownloadProgress -= OnDownloadProgress;
                    }
                }
                catch (Exception e)
                {
                    LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DownloadSchedulerService), nameof(CloseDownloadScheduler), 1, e);
                }
            }
        }

        /// <summary>
        /// 创建下载任务
        /// </summary>
        internal static void CreateDownload(string fileLink, string filePath)
        {
            if (string.IsNullOrEmpty(fileLink) || string.IsNullOrEmpty(filePath))
            {
                return;
            }

            if (string.Equals(doEngineMode, DownloadOptionsService.DoEngineModeCollection[0]))
            {
                DeliveryOptimizationService.CreateDownload(fileLink, filePath);
            }
            else if (string.Equals(doEngineMode, DownloadOptionsService.DoEngineModeCollection[1]))
            {
                BitsService.CreateDownload(fileLink, filePath);
            }
            else if (string.Equals(doEngineMode, DownloadOptionsService.DoEngineModeCollection[2]))
            {
                Aria2Service.CreateDownload(fileLink, filePath);
            }
        }

        /// <summary>
        /// 继续下载任务
        /// </summary>
        internal static void ContinueDownload(string downloadID)
        {
            if (string.IsNullOrEmpty(downloadID))
            {
                return;
            }

            if (string.Equals(doEngineMode, DownloadOptionsService.DoEngineModeCollection[0]))
            {
                DeliveryOptimizationService.ContinueDownload(downloadID);
            }
            else if (string.Equals(doEngineMode, DownloadOptionsService.DoEngineModeCollection[1]))
            {
                BitsService.ContinueDownload(downloadID);
            }
            else if (string.Equals(doEngineMode, DownloadOptionsService.DoEngineModeCollection[2]))
            {
                Aria2Service.ContinueDownload(downloadID);
            }
        }

        /// <summary>
        /// 暂停下载任务
        /// </summary>
        internal static void PauseDownload(string downloadID)
        {
            if (string.IsNullOrEmpty(downloadID))
            {
                return;
            }

            if (string.Equals(doEngineMode, DownloadOptionsService.DoEngineModeCollection[0]))
            {
                DeliveryOptimizationService.PauseDownload(downloadID);
            }
            else if (string.Equals(doEngineMode, DownloadOptionsService.DoEngineModeCollection[1]))
            {
                BitsService.PauseDownload(downloadID);
            }
            else if (string.Equals(doEngineMode, DownloadOptionsService.DoEngineModeCollection[2]))
            {
                Aria2Service.PauseDownload(downloadID);
            }
        }

        /// <summary>
        /// 删除下载任务
        /// </summary>
        internal static void DeleteDownload(string downloadID)
        {
            if (string.IsNullOrEmpty(downloadID))
            {
                return;
            }

            if (string.Equals(doEngineMode, DownloadOptionsService.DoEngineModeCollection[0]))
            {
                DeliveryOptimizationService.DeleteDownload(downloadID);
            }
            else if (string.Equals(doEngineMode, DownloadOptionsService.DoEngineModeCollection[1]))
            {
                BitsService.DeleteDownload(downloadID);
            }
            else if (string.Equals(doEngineMode, DownloadOptionsService.DoEngineModeCollection[2]))
            {
                Aria2Service.DeleteDownload(downloadID);
            }
        }

        /// <summary>
        /// 终止所有下载任务，仅用于应用关闭时
        /// </summary>
        internal static void TerminateDownload()
        {
            if (string.Equals(doEngineMode, DownloadOptionsService.DoEngineModeCollection[0]))
            {
                DeliveryOptimizationService.TerminateDownload();
            }
            else if (string.Equals(doEngineMode, DownloadOptionsService.DoEngineModeCollection[1]))
            {
                BitsService.TerminateDownload();
            }
            else if (string.Equals(doEngineMode, DownloadOptionsService.DoEngineModeCollection[2]))
            {
                Aria2Service.Release();
            }
        }
    }
}
