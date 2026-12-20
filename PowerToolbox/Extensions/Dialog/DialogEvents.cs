using PowerToolbox.WindowsAPI.ComTypes;
using System;
using System.Runtime.ExceptionServices;

namespace PowerToolbox.Extensions.Dialog
{
    internal sealed class DialogEvents : IFileDialogEvents
    {
        private const int Cancelled = unchecked((int)0x800704C7);
        private readonly CommonItemDialog _owner;
        private readonly IFileOpenDialog _dialog;
        internal ExceptionDispatchInfo Error;
        internal bool Accepted;

        internal DialogEvents(CommonItemDialog owner, IFileOpenDialog dialog)
        {
            _owner = owner;
            _dialog = dialog;
        }

        public int OnFileOk(nint pfd)
        {
            Accepted = false;
            if (Error is not null)
            {
                return 1;
            }

            try
            {
                Accepted = _owner.Confirm(CommonItemDialog.ReadSelection(_dialog));
                return Accepted ? 0 : 1; // S_FALSE 表示继续显示对话框。
            }
            catch (Exception ex)
            {
                // 不能让托管异常直接穿过 COM 回调边界。
                Error = ExceptionDispatchInfo.Capture(ex);
                _dialog.Close(Cancelled);
                return 1;
            }
        }

        public int OnFolderChanging(nint pfd, nint folder)
        {
            return 0;
        }

        public int OnFolderChange(nint pfd)
        {
            return 0;
        }

        public int OnSelectionChange(nint pfd)
        {
            return 0;
        }

        public int OnShareViolation(nint pfd, nint item, out uint response)
        {
            response = 0;
            return 0;
        }

        public int OnTypeChange(nint pfd)
        {
            return 0;
        }

        public int OnOverwrite(nint pfd, nint item, out uint response)
        {
            response = 0;
            return 0;
        }
    }
}
