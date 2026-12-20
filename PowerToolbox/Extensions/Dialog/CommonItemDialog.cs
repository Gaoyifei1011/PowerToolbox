using Microsoft.Win32;
using PowerToolbox.WindowsAPI.ComTypes;
using PowerToolbox.WindowsAPI.PInvoke.Shell32;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading;

namespace PowerToolbox.Extensions.Dialog
{
    /// <summary>
    /// 用于显示常见 Win32 对话框的抽象基类。
    /// </summary>
    public abstract class CommonItemDialog : CommonDialog
    {
        private const int Cancelled = unchecked((int)0x800704C7);
        private static readonly Guid FileOpenClsid = new("DC1C5A9C-E88A-4DDE-A5A1-60F82A20AEF7");
        private string _title;
        private string _initial;
        private string _fallback;
        private string _root;
        private int _showing;
        internal string[] Names = [];

        public string Title
        {
            get { return _title ?? string.Empty; }
            set { _title = value; }
        }

        /// <summary>
        /// 始终优先打开此目录，覆盖 Shell 记忆的位置。
        /// </summary>
        public string InitialDirectory
        {
            get { return _initial ?? string.Empty; }
            set { _initial = value; }
        }

        /// <summary>
        /// 没有可用的历史位置时使用此目录。
        /// </summary>
        public string DefaultDirectory
        {
            get { return _fallback ?? string.Empty; }
            set { _fallback = value; }
        }

        /// <summary>
        /// 导航根目录（需要 IFileDialog2）。不要将此选项作为权限检查。
        /// </summary>
        public string RootDirectory
        {
            get { return _root ?? string.Empty; }
            set { _root = value; }
        }

        /// <summary>
        /// 同一用途请重复使用相同的 GUID，让 Shell 分开记忆位置。
        /// </summary>
        public Guid? ClientGuid { get; set; }

        public bool AddToRecent { get; set; }
        public bool DereferenceLinks { get; set; }
        public bool ShowHiddenItems { get; set; }
        public bool ValidateNames { get; set; }
        public IList<FileDialogCustomPlace> CustomPlaces { get; set; }

        public override void Reset()
        {
            Names = [];
            _title = _initial = _fallback = _root = null;
            ClientGuid = null;
            CustomPlaces = [];
            AddToRecent = DereferenceLinks = ValidateNames = true;
            ShowHiddenItems = false;
        }

        public override string ToString()
        {
            return base.ToString() + ": Title: " + Title;
        }

        internal CommonItemDialog()
        { }

        /// <summary>
        /// WinUI 3、WinForms 和 Win32 可直接传入所有者 HWND。用户取消时返回 false。
        /// </summary>
        public bool? ShowDialog(nint owner)
        {
            CheckPermissionsToShowDialog();
            return RunDialog(owner);
        }

        private static void CheckThread()
        {
            if (Thread.CurrentThread.GetApartmentState() is not ApartmentState.STA)
            {
                throw new InvalidOperationException("请在 STA 界面线程上调用 ShowDialog，不能使用 Task.Run。");
            }

            if (Environment.OSVersion.Platform is not PlatformID.Win32NT)
            {
                throw new PlatformNotSupportedException("文件夹选择对话框需要 Windows Shell。");
            }
        }

        protected override bool RunDialog(IntPtr hwndOwner)
        {
            CheckThread();
            if (Interlocked.CompareExchange(ref _showing, 1, 0) is not 0)
            {
                throw new InvalidOperationException("此对话框已在显示中。");
            }

            string[] oldNames = Names;
            bool accepted = false;
            try
            {
                object instance = Activator.CreateInstance(Type.GetTypeFromCLSID(FileOpenClsid, true));
                try
                {
                    IFileOpenDialog dialog = (IFileOpenDialog)instance;
                    Configure(dialog);
                    DialogEvents sink = new(this, dialog);
                    dialog.Advise(sink, out uint cookie);
                    int hr;
                    try
                    {
                        hr = dialog.Show(hwndOwner);
                    }
                    finally
                    {
                        dialog.Unadvise(cookie);
                        GC.KeepAlive(sink);
                    }
                    sink.Error?.Throw();
                    if (hr is Cancelled)
                    {
                        return false;
                    }

                    Marshal.ThrowExceptionForHR(hr, new(-1));
                    if (hr is not 0)
                    {
                        return false;
                    }

                    if (!sink.Accepted)
                    {
                        throw new InvalidOperationException("Windows 未返回确认的文件夹选择结果。");
                    }

                    accepted = true;
                    return true;
                }
                finally
                {
                    Release(instance);
                }
            }
            finally
            {
                if (!accepted)
                {
                    Names = oldNames;
                }

                Interlocked.Exchange(ref _showing, 0);
            }
        }

        internal virtual FILEOPENDIALOGOPTIONS GetOptions()
        {
            FILEOPENDIALOGOPTIONS flags = FILEOPENDIALOGOPTIONS.FOS_FORCEFILESYSTEM | FILEOPENDIALOGOPTIONS.FOS_PATHMUSTEXIST | FILEOPENDIALOGOPTIONS.FOS_DEFAULTNOMINIMODE;
            if (!AddToRecent)
            {
                flags |= FILEOPENDIALOGOPTIONS.FOS_DONTADDTORECENT;
            }

            if (!DereferenceLinks)
            {
                flags |= FILEOPENDIALOGOPTIONS.FOS_NODEREFERENCELINKS;
            }

            if (ShowHiddenItems)
            {
                flags |= FILEOPENDIALOGOPTIONS.FOS_FORCESHOWHIDDEN;
            }

            if (!ValidateNames)
            {
                flags |= FILEOPENDIALOGOPTIONS.FOS_NOVALIDATE;
            }

            return flags;
        }

        private void Configure(IFileOpenDialog dialog)
        {
            if (ClientGuid.HasValue)
            {
                Guid guid = ClientGuid.Value;
                dialog.SetClientGuid(guid);
            }

            IShellItem item = Parse(DefaultDirectory);
            bool hasDefault = item is not null;
            if (hasDefault)
            {
                try
                {
                    dialog.SetDefaultFolder(item);
                }
                finally
                {
                    Release(item);
                }
            }
            item = Parse(InitialDirectory);
            if (item is not null)
            {
                try
                {
                    if (!hasDefault) dialog.SetDefaultFolder(item);
                    dialog.SetFolder(item);
                }
                finally
                {
                    Release(item);
                }
            }

            if (RootDirectory.Length is not 0)
            {
                if (dialog is IFileDialog2 extended)
                {
                    item = Parse(RootDirectory);
                    if (item is not null)
                    {
                        try
                        {
                            extended.SetNavigationRoot(item);
                        }
                        finally
                        {
                            Release(item);
                        }
                    }
                }
            }
            if (Title.Length is not 0)
            {
                dialog.SetTitle(Title);
            }

            if (Names.Length is not 0 && !string.IsNullOrEmpty(Names[0]))
            {
                dialog.SetFileName(Names[0]);
            }

            dialog.SetOptions(GetOptions());

            if (CustomPlaces is null)
            {
                return;
            }

            foreach (FileDialogCustomPlace place in CustomPlaces)
            {
                if (place is null)
                {
                    continue;
                }

                item = place.KnownFolder == Guid.Empty ? Parse(place.Path) : FromKnownFolder(place.KnownFolder);
                if (item is null)
                {
                    continue;
                }

                try
                {
                    dialog.AddPlace(item, 0);
                } // FDAP_BOTTOM
                catch (ArgumentException)// Shell 不支持的快捷位置。
                { }
                finally
                {
                    Release(item);
                }
            }
        }

        private static IShellItem Parse(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return null;
            }

            Guid iid = typeof(IShellItem).GUID;
            int hr = Shell32Library.SHCreateItemFromParsingName(path, null, iid, out IShellItem item);
            return hr < 0 ? null : item;
        }

        private static IShellItem FromKnownFolder(Guid id)
        {
            return Shell32Library.SHGetKnownFolderPath(id, 0, 0, out string path) < 0 ? null : Parse(path);
        }

        /// <summary>
        /// 在 OnFileOk 中读取结果，使事件处理程序能检查和否决选择。
        /// </summary>
        internal static string[] ReadSelection(IFileOpenDialog dialog)
        {
            dialog.GetResults(out IShellItemArray results);

            if (results is null)
            {
                return [];
            }

            try
            {
                results.GetCount(out uint count);
                if (count is 0)
                {
                    throw new InvalidOperationException("Shell 返回了空选择。");
                }

                string[] names = new string[checked((int)count)];
                for (uint i = 0; i < count; i++)
                {
                    results.GetItemAt(i, out IShellItem item);
                    try
                    {
                        item.GetDisplayName(SIGDN.SIGDN_DESKTOPABSOLUTEPARSING, out string name); // SIGDN_DESKTOPABSOLUTEPARSING
                        names[i] = name;
                        if (string.IsNullOrEmpty(names[i]))
                        {
                            throw new InvalidOperationException("无法获取所选文件夹的路径。");
                        }
                    }
                    finally
                    {
                        Release(item);
                    }
                }
                return names;
            }
            finally
            {
                Release(results);
            }
        }

        protected virtual void OnItemOk(CancelEventArgs args)
        { }

        internal bool Confirm(string[] selection)
        {
            string[] previous = Names;
            bool accepted = false;
            try
            {
                Names = selection;
                CancelEventArgs args = new();
                OnItemOk(args);
                accepted = !args.Cancel;
                return accepted;
            }
            finally
            {
                if (!accepted)
                {
                    Names = previous;
                }
            }
        }

        private static void Release(object obj)
        {
            if (obj is not null && Marshal.IsComObject(obj))
            {
                Marshal.ReleaseComObject(obj);
            }
        }
    }
}
