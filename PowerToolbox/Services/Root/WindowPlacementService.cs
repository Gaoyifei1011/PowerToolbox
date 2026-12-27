using Microsoft.Win32;
using PowerToolbox.Helpers.Root;
using PowerToolbox.WindowsAPI.PInvoke.User32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using System.Xml;

namespace PowerToolbox.Services.Root
{
    /// <summary>
    /// 窗口信息服务
    /// </summary>
    internal static class WindowPlacementService
    {
        private static readonly string windowInfoRegistryPath = @"Software\PowerToolbox\WindowPlacement";

        /// <summary>
        /// 获取窗口位置
        /// </summary>
        internal static unsafe WINDOWPLACEMENT? GetWindowPlacement(string windowName)
        {
            if (!string.IsNullOrEmpty(windowName))
            {
                try
                {
                    if (RegistryHelper.ReadRegistryKey<string>(Registry.CurrentUser, windowInfoRegistryPath, windowName) is string windowPlacementRoot && !string.IsNullOrEmpty(windowPlacementRoot))
                    {
                        XmlDocument xmlDocument = new();
                        xmlDocument.LoadXml(windowPlacementRoot);

                        XmlElement windowPlacementRootElement = xmlDocument.DocumentElement;
                        ReadOnlyCollection<Rectangle> monitorInfoCollection = GetAllMonitorInfoCollection();

                        // 屏幕枚举顺序可能改变。每条记录仅需匹配一块尚未使用的屏幕，
                        // 不能要求它同时等于所有屏幕。逐个移除匹配项也能识别重复记录和热插拔。
                        XmlNodeList monitorNodeList = windowPlacementRootElement.SelectNodes("Monitor/MonitorItem");
                        if (monitorNodeList.Count is 0 || monitorNodeList.Count != monitorInfoCollection.Count)
                        {
                            return null;
                        }

                        List<Rectangle> remaining = new(monitorInfoCollection);
                        foreach (XmlElement monitorElement in monitorNodeList)
                        {
                            // 左侧或上方的副屏可以有负坐标。只约束矩形的宽高和实际布局。
                            if (!int.TryParse(monitorElement.GetAttribute("Left"), out int left) ||
                                !int.TryParse(monitorElement.GetAttribute("Top"), out int top) ||
                                !int.TryParse(monitorElement.GetAttribute("Right"), out int right) ||
                                !int.TryParse(monitorElement.GetAttribute("Bottom"), out int bottom) ||
                                right <= left || bottom <= top || !remaining.Remove(Rectangle.FromLTRB(left, top, right, bottom)))
                            {
                                return null;
                            }
                        }

                        // 读取窗口位置
                        XmlElement windowPlacementElement = windowPlacementRootElement.SelectSingleNode("WindowPlacement") as XmlElement;
                        // 缺失或损坏的坐标不能用零补齐，否则会将窗口还原到错误的位置。
                        if (windowPlacementElement is null ||
                            !int.TryParse(windowPlacementElement.GetAttribute("NormalPositionLeft"), out int normalLeft) ||
                            !int.TryParse(windowPlacementElement.GetAttribute("NormalPositionTop"), out int normalTop) ||
                            !int.TryParse(windowPlacementElement.GetAttribute("NormalPositionRight"), out int normalRight) ||
                            !int.TryParse(windowPlacementElement.GetAttribute("NormalPositionBottom"), out int normalBottom) ||
                            normalRight <= normalLeft || normalBottom <= normalTop)
                        {
                            return null;
                        }

                        WINDOWPLACEMENT windowPlacement = new()
                        {
                            length = sizeof(WINDOWPLACEMENT)
                        };
                        if (Enum.TryParse(windowPlacementElement.GetAttribute("Flags"), out WINDOWPLACEMENTFLAGS windowPlacementFlags))
                        {
                            windowPlacement.flags = windowPlacementFlags;
                        }
                        if (Enum.TryParse(windowPlacementElement.GetAttribute("ShowCmd"), out SHOWWINDOWCMD showWindowCmd))
                        {
                            windowPlacement.showCmd = showWindowCmd;
                        }
                        windowPlacement.ptMinPosition.X = int.TryParse(windowPlacementElement.GetAttribute("MinPositionX"), out int minPositionX) ? minPositionX : default;
                        windowPlacement.ptMinPosition.Y = int.TryParse(windowPlacementElement.GetAttribute("MinPositionY"), out int minPositionY) ? minPositionY : default;
                        windowPlacement.ptMaxPosition.X = int.TryParse(windowPlacementElement.GetAttribute("MaxPositionX"), out int maxPositionX) ? maxPositionX : default;
                        windowPlacement.ptMaxPosition.Y = int.TryParse(windowPlacementElement.GetAttribute("MaxPositionY"), out int maxPositionY) ? maxPositionY : default;
                        windowPlacement.rcNormalPosition.left = normalLeft;
                        windowPlacement.rcNormalPosition.top = normalTop;
                        windowPlacement.rcNormalPosition.right = normalRight;
                        windowPlacement.rcNormalPosition.bottom = normalBottom;

                        // flags 允许组合，最小化前是否最大化只取决于这一位。
                        if (windowPlacement.showCmd is SHOWWINDOWCMD.SW_SHOWMINIMIZED && (windowPlacement.flags & WINDOWPLACEMENTFLAGS.WPF_RESTORETOMAXIMIZED) is not 0)
                        {
                            windowPlacement.showCmd = SHOWWINDOWCMD.SW_MAXIMIZE;
                        }
                        else if (windowPlacement.showCmd is not SHOWWINDOWCMD.SW_MAXIMIZE)
                        {
                            windowPlacement.showCmd = SHOWWINDOWCMD.SW_NORMAL;
                        }
                        return windowPlacement;
                    }
                    else
                    {
                        return null;
                    }
                }
                catch (Exception e)
                {
                    LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(WindowPlacementService), nameof(GetWindowPlacement), 1, e);
                    return null;
                }
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// 保存窗口位置
        /// </summary>
        internal static void SaveWindowPlacement(string windowName, WINDOWPLACEMENT windowPlacement)
        {
            if (!string.IsNullOrEmpty(windowName))
            {
                try
                {
                    XmlDocument xmlDocument = new();
                    XmlDeclaration xmlDeclaration = xmlDocument.CreateXmlDeclaration("1.0", "UTF-8", null);
                    xmlDocument.AppendChild(xmlDeclaration);
                    XmlElement windowPlacementRootElement = xmlDocument.CreateElement("WindowPlacementRoot");
                    xmlDocument.AppendChild(windowPlacementRootElement);

                    // 获取显示器信息
                    XmlElement monitorElement = xmlDocument.CreateElement("Monitor");
                    ReadOnlyCollection<Rectangle> monitorInfoCollection = GetAllMonitorInfoCollection();
                    foreach (Rectangle monitorInfo in monitorInfoCollection)
                    {
                        XmlElement monitorItemElement = xmlDocument.CreateElement("MonitorItem");
                        monitorItemElement.SetAttribute("Left", Convert.ToString(monitorInfo.Left));
                        monitorItemElement.SetAttribute("Top", Convert.ToString(monitorInfo.Top));
                        monitorItemElement.SetAttribute("Right", Convert.ToString(monitorInfo.Right));
                        monitorItemElement.SetAttribute("Bottom", Convert.ToString(monitorInfo.Bottom));
                        monitorElement.AppendChild(monitorItemElement);
                    }
                    windowPlacementRootElement.AppendChild(monitorElement);

                    XmlElement windowPlacementElement = xmlDocument.CreateElement("WindowPlacement");

                    // 存储窗口位置
                    windowPlacementElement.SetAttribute("Flags", Convert.ToString(windowPlacement.flags));
                    windowPlacementElement.SetAttribute("ShowCmd", Convert.ToString(windowPlacement.showCmd));
                    windowPlacementElement.SetAttribute("MinPositionX", Convert.ToString(windowPlacement.ptMinPosition.X));
                    windowPlacementElement.SetAttribute("MinPositionY", Convert.ToString(windowPlacement.ptMinPosition.Y));
                    // 最小化与最大化有独立坐标，分别写入，确保下次加载时可往返还原。
                    windowPlacementElement.SetAttribute("MaxPositionX", Convert.ToString(windowPlacement.ptMaxPosition.X));
                    windowPlacementElement.SetAttribute("MaxPositionY", Convert.ToString(windowPlacement.ptMaxPosition.Y));
                    windowPlacementElement.SetAttribute("NormalPositionLeft", Convert.ToString(windowPlacement.rcNormalPosition.left));
                    windowPlacementElement.SetAttribute("NormalPositionTop", Convert.ToString(windowPlacement.rcNormalPosition.top));
                    windowPlacementElement.SetAttribute("NormalPositionBottom", Convert.ToString(windowPlacement.rcNormalPosition.bottom));
                    windowPlacementElement.SetAttribute("NormalPositionRight", Convert.ToString(windowPlacement.rcNormalPosition.right));
                    windowPlacementRootElement.AppendChild(windowPlacementElement);
                    RegistryHelper.SaveRegistryKey(Registry.CurrentUser, windowInfoRegistryPath, windowName, xmlDocument.OuterXml);
                }
                catch (Exception e)
                {
                    LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(WindowPlacementService), nameof(SaveWindowPlacement), 1, e);
                }
            }
        }

        /// <summary>
        /// 获取所有显示器信息列表
        /// </summary>
        private static unsafe ReadOnlyCollection<Rectangle> GetAllMonitorInfoCollection()
        {
            Screen[] screens = Screen.AllScreens;
            List<Rectangle> monitorList = [with(screens.Length)];

            foreach (Screen screen in screens)
            {
                Rectangle bounds = screen.Bounds;

                monitorList.Add(bounds);
            }

            return monitorList.AsReadOnly();
        }
    }
}
