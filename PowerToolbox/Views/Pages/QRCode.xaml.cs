using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using PowerToolbox.Models;
using System.Collections.Generic;
using System.ComponentModel;

// 抑制 CA1822，IDE0060 警告
#pragma warning disable CA1822,IDE0060

namespace PowerToolbox.Views.Pages
{
    /// <summary>
    /// 二维码页面
    /// </summary>
    internal sealed partial class QRCode : Page, INotifyPropertyChanged
    {
        #region 第一部分：属性、列表与事件

        private string QRCodeText
        {
            get;

            set
            {
                if (!string.Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(QRCodeText)));
                }
            }
        }

        private InfoBarSeverity ResultSeverity
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(ResultSeverity)));
                }
            }
        }

        private string ResultMessage
        {
            get;

            set
            {
                if (!string.Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(ResultMessage)));
                }
            }
        }

        private bool IsGenerating
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(IsGenerating)));
                }
            }
        }

        private ComboBoxItemModel SelectedQRCodeType
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(SelectedQRCodeType)));
                }
            }
        }

        private ComboBoxItemModel SelectedErrorCorrectionLevel
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(SelectedErrorCorrectionLevel)));
                }
            }
        }

        private ComboBoxItemModel SelectedIconFormat
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(SelectedIconFormat)));
                }
            }
        }

        private ImageSource ImageSource
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(ImageSource)));
                }
            }
        }

        private bool IsImageEmpty
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(IsImageEmpty)));
                }
            }
        }

        private List<ComboBoxItemModel> QRCodeTypeList { get; } = [];

        private List<ComboBoxItemModel> ErrorCorrectionLevelList { get; } = [];

        private List<ComboBoxItemModel> IconFormatList { get; } = [];

        public event PropertyChangedEventHandler PropertyChanged;

        #endregion 第一部分：属性、列表与事件

        #region 第二部分：构造函数

        internal QRCode()
        {
            InitializeComponent();
        }

        #endregion 第二部分：构造函数

        #region 第三部分：挂载事件处理

        /// <summary>
        /// 输入内容发生改变时触发的事件
        /// </summary>
        private void OnTextChanged(object sender, TextChangedEventArgs args)
        {
            if (sender is TextBox textBox)
            {
                QRCodeText = textBox.Text;
            }
        }

        /// <summary>
        /// 生成二维码
        /// </summary>
        private void OnGenerateClicked(object sender, RoutedEventArgs args)
        {
            // TODO：未完成
        }

        /// <summary>
        /// 二维码生成类型选中项发生变化时触发的事件
        /// </summary>
        private void OnQRCodeTypeSelectionChanged(object sender, SelectionChangedEventArgs args)
        {
            if (sender is ComboBox comboBox && !Equals(SelectedQRCodeType, comboBox.SelectedItem))
            {
                SelectedQRCodeType = comboBox.SelectedItem is ComboBoxItemModel qrCodeType ? qrCodeType : null;
            }
        }

        /// <summary>
        /// 二维码生成纠错级别选中项发生变化时触发的事件
        /// </summary>
        private void OnErrorCorrectionLevelSelectionChanged(object sender, SelectionChangedEventArgs args)
        {
            if (sender is ComboBox comboBox && !Equals(SelectedErrorCorrectionLevel, comboBox.SelectedItem))
            {
                SelectedErrorCorrectionLevel = comboBox.SelectedItem is ComboBoxItemModel qrCodeType ? qrCodeType : null;
            }
        }

        private void OnIconFormatSelectionChanged(object sender, SelectionChangedEventArgs args)
        {
        }

        /// <summary>
        /// 保存生成的二维码图片
        /// </summary>
        private void OnSaveImageClicked(object sender, RoutedEventArgs args)
        {
        }

        #endregion 第三部分：挂载事件处理
    }
}
