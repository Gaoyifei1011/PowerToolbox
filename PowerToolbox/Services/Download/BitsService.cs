using PowerToolbox.Extensions.DataType.Classes;
using PowerToolbox.Extensions.DataType.Enums;
using PowerToolbox.Services.Root;
using PowerToolbox.WindowsAPI.ComTypes;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace PowerToolbox.Services.Download
{
    /// <summary>
    /// 后台智能传输服务
    /// </summary>
    internal static class BitsService
    {
        private static readonly string displayName = "PowerToolbox";
        private static readonly object bitsLock = new();
        private static readonly Guid CLSID_BackgroundCopyManager = new("4991D34B-80A1-4291-83B6-3328366B9097");

        private static IBackgroundCopyManager backgroundCopyManager;

        private static Dictionary<string, (string saveFilePath, IBackgroundCopyJob backgroundCopyJob, BackgroundCopyCallback backgroundCopyCallback)> BitsDict { get; } = [];

        internal static event Action<DownloadProgress> DownloadProgress;

        /// <summary>
        /// 初始化后台智能传输服务
        /// </summary>
        internal static void Initialize()
        {
            // 预热与第一次下载可能并发。实际创建任务时也会通过同一把锁获取实例。
            Task.Run(() =>
            {
                try
                {
                    GetManager();
                }
                catch (Exception e)
                {
                    LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(BitsService), nameof(Initialize), 1, e);
                }
            });
        }

        private static IBackgroundCopyManager GetManager()
        {
            lock (bitsLock)
            {
                // 初始化失败不缓存空引用，下一次用户发起请求时允许重试。
                return backgroundCopyManager ??= (IBackgroundCopyManager)Activator.CreateInstance(Type.GetTypeFromCLSID(CLSID_BackgroundCopyManager));
            }
        }

        /// <summary>
        /// 终止所有下载任务，仅用于应用关闭时
        /// </summary>
        internal static void TerminateDownload()
        {
            Task.Factory.StartNew((param) =>
            {
                lock (bitsLock)
                {
                    foreach (KeyValuePair<string, (string saveFilePath, IBackgroundCopyJob backgroundCopyJob, BackgroundCopyCallback backgroundCopyCallback)> bits in BitsDict)
                    {
                        bits.Value.backgroundCopyJob.Cancel();
                    }
                }
            }, null, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default);
        }

        /// <summary>
        /// 使用下载链接创建下载
        /// </summary>
        internal static void CreateDownload(string url, string saveFilePath)
        {
            if (string.IsNullOrEmpty(url) || string.IsNullOrEmpty(saveFilePath))
            {
                return;
            }

            Task.Run(() =>
            {
                IBackgroundCopyJob job = null;
                BackgroundCopyCallback callback = null;
                bool queued = false;
                try
                {
                    // 接口保留了 HRESULT。必须逐步确认成功，否则任务可能从未启动却一直显示排队。
                    IBackgroundCopyManager manager = GetManager();
                    Marshal.ThrowExceptionForHR(manager.CreateJob(displayName, BG_JOB_TYPE.BG_JOB_TYPE_DOWNLOAD, out Guid id, out job));
                    Marshal.ThrowExceptionForHR(job.AddFile(url, saveFilePath));
                    // 普通整文件下载需要 JobTransferred 通知，文件区间通知不能替代作业完成通知。
                    Marshal.ThrowExceptionForHR(job.SetNotifyFlags(BG_JOB_NOTIFICATION_TYPE.BG_NOTIFY_JOB_TRANSFERRED |
                        BG_JOB_NOTIFICATION_TYPE.BG_NOTIFY_JOB_ERROR | BG_JOB_NOTIFICATION_TYPE.BG_NOTIFY_JOB_MODIFICATION));
                    callback = new() { DownloadID = id.ToString() };
                    callback.StatusChanged += OnStatusChanged;
                    Marshal.ThrowExceptionForHR(job.SetNotifyInterface(callback));

                    lock (bitsLock)
                    {
                        BitsDict.Add(callback.DownloadID, (saveFilePath, job, callback));
                    }

                    // Resume 可能立即触发进度通知，必须先在调度器登记作业。
                    queued = true;
                    DownloadProgress?.Invoke(new()
                    {
                        DownloadID = callback.DownloadID,
                        DownloadProgressState = DownloadProgressState.Queued,
                        FileName = Path.GetFileName(saveFilePath),
                        FilePath = saveFilePath
                    });
                    Marshal.ThrowExceptionForHR(job.Resume());
                }
                catch (Exception e)
                {
                    LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(BitsService), nameof(CreateDownload), 1, e);
                    // 对创建了一半的任务执行回滚，避免遗留挂起的系统作业和无法结束的界面条目。
                    if (callback is not null)
                    {
                        callback.StatusChanged -= OnStatusChanged;
                    }
                    if (queued)
                    {
                        lock (bitsLock)
                        {
                            BitsDict.Remove(callback.DownloadID);
                        }
                        DownloadProgress?.Invoke(new()
                        {
                            DownloadID = callback.DownloadID,
                            DownloadProgressState = DownloadProgressState.Failed,
                            FileName = Path.GetFileName(saveFilePath),
                            FilePath = saveFilePath
                        });
                    }
                    job?.Cancel();
                }
            });
        }

        /// <summary>
        /// 继续下载
        /// </summary>
        internal static void ContinueDownload(string downloadID)
        {
            if (string.IsNullOrEmpty(downloadID))
            {
                return;
            }

            Task.Factory.StartNew((param) =>
            {
                lock (bitsLock)
                {
                    if (BitsDict.TryGetValue(downloadID, out (string saveFilePath, IBackgroundCopyJob backgroundCopyJob, BackgroundCopyCallback backgroundCopyCallback) downloadValue))
                    {
                        int continueResult = downloadValue.backgroundCopyJob.Resume();

                        if (continueResult is 0)
                        {
                            DownloadProgress?.Invoke(new()
                            {
                                DownloadID = downloadID,
                                DownloadProgressState = DownloadProgressState.Queued,
                                FileName = Path.GetFileName(downloadValue.saveFilePath),
                                FilePath = downloadValue.saveFilePath,
                                DownloadSpeed = 0,
                                CompletedSize = 0,
                                TotalSize = 0,
                            });
                        }
                    }
                }
            }, null, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default);
        }

        /// <summary>
        /// 暂停下载
        /// </summary>
        internal static void PauseDownload(string downloadID)
        {
            if (string.IsNullOrEmpty(downloadID))
            {
                return;
            }

            Task.Factory.StartNew((param) =>
            {
                lock (bitsLock)
                {
                    if (BitsDict.TryGetValue(downloadID, out (string saveFilePath, IBackgroundCopyJob backgroundCopyJob, BackgroundCopyCallback backgroundCopyCallback) downloadValue))
                    {
                        int pauseResult = downloadValue.backgroundCopyJob.Suspend();

                        if (pauseResult is 0)
                        {
                            DownloadProgress?.Invoke(new()
                            {
                                DownloadID = downloadID,
                                DownloadProgressState = DownloadProgressState.Paused,
                                FileName = Path.GetFileName(downloadValue.saveFilePath),
                                FilePath = downloadValue.saveFilePath,
                                DownloadSpeed = 0,
                                CompletedSize = 0,
                                TotalSize = 0,
                            });
                        }
                    }
                }
            }, null, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default);
        }

        /// <summary>
        /// 删除下载
        /// </summary>
        internal static void DeleteDownload(string downloadID)
        {
            if (string.IsNullOrEmpty(downloadID))
            {
                return;
            }

            Task.Factory.StartNew((param) =>
            {
                lock (bitsLock)
                {
                    if (BitsDict.TryGetValue(downloadID, out (string saveFilePath, IBackgroundCopyJob backgroundCopyJob, BackgroundCopyCallback backgroundCopyCallback) downloadValue))
                    {
                        int deleteResult = downloadValue.backgroundCopyJob.Cancel();

                        if (deleteResult is 0)
                        {
                            try
                            {
                                downloadValue.backgroundCopyCallback.StatusChanged -= OnStatusChanged;
                            }
                            catch (Exception e)
                            {
                                LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(BitsService), nameof(DeleteDownload), 1, e);
                            }

                            BitsDict.Remove(downloadID);
                            DownloadProgress?.Invoke(new()
                            {
                                DownloadID = downloadID,
                                DownloadProgressState = DownloadProgressState.Deleted,
                                FileName = Path.GetFileName(downloadValue.saveFilePath),
                                FilePath = downloadValue.saveFilePath,
                                DownloadSpeed = 0,
                                CompletedSize = 0,
                                TotalSize = 0,
                            });
                        }
                    }
                }
            }, null, CancellationToken.None, TaskCreationOptions.DenyChildAttach, System.Threading.Tasks.TaskScheduler.Default);
        }

        /// <summary>
        /// 下载状态发生变化触发的事件
        /// </summary>
        private static void OnStatusChanged(BackgroundCopyCallback callback, IBackgroundCopyJob downloadJob, BG_JOB_STATE state)
        {
            // 下载文件中
            if (state is BG_JOB_STATE.BG_JOB_STATE_TRANSFERRING)
            {
                downloadJob.GetProgress(out BG_JOB_PROGRESS progress);

                // BITS 可在后台线程同时调用多个作业的回调，读取字典也要与写操作同步。
                lock (bitsLock)
                {
                    if (!BitsDict.TryGetValue(callback.DownloadID, out var downloadValue))
                    {
                        return;
                    }
                    DownloadProgress?.Invoke(new()
                    {
                        DownloadID = callback.DownloadID,
                        DownloadProgressState = DownloadProgressState.Downloading,
                        FileName = Path.GetFileName(downloadValue.saveFilePath),
                        FilePath = downloadValue.saveFilePath,
                        DownloadSpeed = 0,
                        CompletedSize = progress.BytesTransferred,
                        TotalSize = progress.BytesTotal is ulong.MaxValue ? 0 : progress.BytesTotal,
                    });
                }
            }
            // 下载完成
            else if (state is BG_JOB_STATE.BG_JOB_STATE_TRANSFERRED)
            {
                downloadJob.GetProgress(out BG_JOB_PROGRESS progress);

                try
                {
                    callback.StatusChanged -= OnStatusChanged;
                    // BITS 传完数据后仍须提交文件。接口保留 HRESULT，失败时不能报告已完成。
                    int completeResult = downloadJob.Complete();

                    lock (bitsLock)
                    {
                        if (BitsDict.TryGetValue(callback.DownloadID, out (string saveFilePath, IBackgroundCopyJob backgroundCopyJob, BackgroundCopyCallback backgroundCopyCallback) downloadValue))
                        {
                            // 仅在成功提交后移除作业。失败时仍允许删除或在应用退出时取消。
                            if (completeResult >= 0)
                            {
                                BitsDict.Remove(callback.DownloadID);
                            }
                            DownloadProgress?.Invoke(new()
                            {
                                DownloadID = callback.DownloadID,
                                DownloadProgressState = completeResult >= 0 ? DownloadProgressState.Finished : DownloadProgressState.Failed,
                                FileName = Path.GetFileName(downloadValue.saveFilePath),
                                FilePath = downloadValue.saveFilePath,
                                DownloadSpeed = 0,
                                CompletedSize = progress.BytesTransferred,
                                TotalSize = progress.BytesTotal is ulong.MaxValue ? 0 : progress.BytesTotal,
                            });
                        }
                    }
                }
                catch (Exception e)
                {
                    LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(BitsService), nameof(OnStatusChanged), 1, e);
                }
            }
            // 暂时性错误由 BITS 自动重试，不能提前取消回调，否则恢复后接收不到完成通知。
            else if (state is BG_JOB_STATE.BG_JOB_STATE_ERROR)
            {
                downloadJob.GetProgress(out BG_JOB_PROGRESS progress);

                try
                {
                    callback.StatusChanged -= OnStatusChanged;
                    lock (bitsLock)
                    {
                        if (BitsDict.TryGetValue(callback.DownloadID, out (string saveFilePath, IBackgroundCopyJob backgroundCopyJob, BackgroundCopyCallback backgroundCopyCallback) downloadValue))
                        {
                            // 永久错误任务仍需保留在 BitsDict，供用户删除或应用退出时取消。
                            DownloadProgress?.Invoke(new()
                            {
                                DownloadID = callback.DownloadID,
                                DownloadProgressState = DownloadProgressState.Failed,
                                FileName = Path.GetFileName(downloadValue.saveFilePath),
                                FilePath = downloadValue.saveFilePath,
                                DownloadSpeed = 0,
                                CompletedSize = progress.BytesTransferred,
                                TotalSize = progress.BytesTotal is ulong.MaxValue ? 0 : progress.BytesTotal,
                            });
                        }
                    }
                }
                catch (Exception e)
                {
                    LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(BitsService), nameof(OnStatusChanged), 2, e);
                }
            }
        }
    }
}
