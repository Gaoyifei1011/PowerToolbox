using System;
using System.ComponentModel;
using System.IO;

namespace PowerToolbox.Models
{
    /// <summary>
    /// 文件名称模型
    /// </summary>
    internal sealed class OldAndNewNameModel : INotifyPropertyChanged
    {
        /// <summary>
        /// 是否处于修改状态中
        /// </summary>
        internal bool IsModifyingNow
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(IsModifyingNow)));
                }
            }
        }

        /// <summary>
        /// 文件的初始名称
        /// </summary>
        internal string OriginalFileName
        {
            get;

            set
            {
                if (!string.Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(OriginalFileName)));
                }
            }
        }

        /// <summary>
        /// 文件的初始路径
        /// </summary>
        internal string OriginalFilePath
        {
            get;

            set
            {
                if (!string.Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(OriginalFilePath)));
                }
            }
        }

        /// <summary>
        /// 文件新名称
        /// </summary>
        internal string NewFileName
        {
            get;

            set
            {
                if (!string.Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(NewFileName)));
                }
            }
        }

        /// <summary>
        /// 文件新名称
        /// </summary>
        internal string NewFilePath
        {
            get;

            set
            {
                if (!string.Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(NewFilePath)));
                }
            }
        }

        /// <summary>
        /// 在原目录中生成预览路径。无效输入先清空旧路径，执行时由单项错误列表提示。
        /// </summary>
        internal void UpdateNewFilePath()
        {
            // Replace 会把父目录中的同名文本一并替换。先校验末级名称，再拼接原目录，也避免绝对路径、盘符、上级目录或分隔符使 Path.Combine 跳出原目录。
            NewFilePath = null;
            if (string.IsNullOrEmpty(OriginalFilePath) || string.IsNullOrWhiteSpace(NewFileName) || NewFileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || NewFileName.IndexOfAny(['\\', '/', ':']) >= 0 || NewFileName.EndsWith(".", StringComparison.Ordinal) || NewFileName.EndsWith(" ", StringComparison.Ordinal))
            {
                return;
            }

            string directory = Path.GetDirectoryName(OriginalFilePath);
            if (directory is not null)
            {
                NewFilePath = Path.Combine(directory, NewFileName);
            }
        }

        /// <summary>
        /// 使用预览得到的目标路径执行单项改名；调用方将异常记录到对应文件。
        /// </summary>
        internal void ApplyRename()
        {
            if (string.IsNullOrEmpty(NewFilePath))
            {
                throw new ArgumentException("目标名称无效，请输入不包含目录的有效名称。", nameof(NewFileName));
            }

            // 在调用方的 try 内查询属性。预览后文件被移除时只让当前项失败。
            // 使用区分大小写的比较，保留用户只改大小写的操作。
            FileAttributes attributes = File.GetAttributes(OriginalFilePath);
            if (string.Equals(OriginalFilePath, NewFilePath, StringComparison.Ordinal))
            {
                return;
            }

            if ((attributes & FileAttributes.Directory) is not 0)
            {
                Directory.Move(OriginalFilePath, NewFilePath);
            }
            else
            {
                File.Move(OriginalFilePath, NewFilePath);
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
    }
}
