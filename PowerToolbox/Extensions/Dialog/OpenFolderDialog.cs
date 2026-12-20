using PowerToolbox.WindowsAPI.ComTypes;
using System.ComponentModel;
using System.IO;

namespace PowerToolbox.Extensions.Dialog
{
    /// <summary>
    /// 使用 Windows Shell 选择一个或多个文件夹。在 STA 界面线程上调用。
    /// </summary>
    public sealed class OpenFolderDialog : CommonItemDialog
    {
        public OpenFolderDialog()
        {
            Reset();
        }

        /// <summary>
        /// 第一个文件夹的完整路径。赋值可预填名称，设置初始位置请用 InitialDirectory。
        /// </summary>
        public string FolderName
        {
            get { return Names.Length is 0 ? string.Empty : Names[0]; }
            set { Names = value is null ? [] : [value]; }
        }

        /// <summary>
        /// 本次选择的所有完整路径的副本。
        /// </summary>
        public string[] FolderNames
        {
            get { return (string[])Names.Clone(); }
        }

        public string SafeFolderName
        {
            get { return Path.GetFileName(FolderName) ?? string.Empty; }
        }

        public string[] SafeFolderNames
        {
            get
            {
                string[] result = FolderNames;
                for (int i = 0; i < result.Length; i++)
                {
                    result[i] = Path.GetFileName(result[i]) ?? string.Empty;
                }

                return result;
            }
        }

        public bool Multiselect { get; set; }

        /// <summary>
        /// 确定前触发。可读取 FolderNames，设置 e.Cancel = true 会保留对话框。
        /// </summary>
        public event CancelEventHandler FolderOk;

        protected override void OnItemOk(CancelEventArgs args)
        {
            FolderOk?.Invoke(this, args);
        }

        public override void Reset()
        {
            base.Reset();
            Multiselect = false;
        }

        internal override FILEOPENDIALOGOPTIONS GetOptions()
        {
            FILEOPENDIALOGOPTIONS flags = base.GetOptions() | FILEOPENDIALOGOPTIONS.FOS_PICKFOLDERS | FILEOPENDIALOGOPTIONS.FOS_FILEMUSTEXIST;
            if (Multiselect)
            {
                flags |= FILEOPENDIALOGOPTIONS.FOS_ALLOWMULTISELECT;
            }

            return flags;
        }

        public override string ToString()
        {
            return base.ToString() + ", FolderName: " + FolderName;
        }
    }
}
