using Microsoft.UI.Xaml.Controls;

// 抑制 CA1822，IDE0060 警告
#pragma warning disable CA1822,IDE0060

namespace PowerToolbox.Views.Pages
{
    /// <summary>
    /// 二维码页面
    /// </summary>
    internal sealed partial class QRCode : Page
    {
        #region 第一部分：构造函数

        internal QRCode()
        {
            InitializeComponent();
        }

        #endregion 第一部分：构造函数
    }
}
