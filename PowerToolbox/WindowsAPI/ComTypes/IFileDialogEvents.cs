using System;
using System.Runtime.InteropServices;

namespace PowerToolbox.WindowsAPI.ComTypes
{
    [ComImport, Guid("973510DB-7D7F-452B-8975-74A85828D354"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IFileDialogEvents
    {
        [PreserveSig]
        int OnFileOk(nint pfd);

        [PreserveSig]
        int OnFolderChanging(nint pfd, nint folder);

        [PreserveSig]
        int OnFolderChange(nint pfd);

        [PreserveSig]
        int OnSelectionChange(nint pfd);

        [PreserveSig]
        int OnShareViolation(nint pfd, nint item, out uint response);

        [PreserveSig]
        int OnTypeChange(nint pfd);

        [PreserveSig]
        int OnOverwrite(nint pfd, nint item, out uint response);
    }
}
