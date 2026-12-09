using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using PowerToolbox.Models;
using System.Collections.Generic;
using System.ComponentModel;

// 抑制 CA1822，IDE0060 警告
#pragma warning disable CA1822,IDE0060

namespace PowerToolbox.Views.Pages
{
    /// <summary>
    /// 条形码页面
    /// </summary>
    internal sealed partial class BarCodePage : Page, INotifyPropertyChanged
    {
        #region 第一部分：属性、列表与事件

        private string BarCodeText
        {
            get;

            set
            {
                if (!string.Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(BarCodeText)));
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

        private ComboBoxItemModel SelectedBarCodeType
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(SelectedBarCodeType)));
                }
            }
        }

        private List<ComboBoxItemModel> BarCodeTypeList { get; } = [];

        public event PropertyChangedEventHandler PropertyChanged;

        #endregion 第一部分：属性、列表与事件

        #region 第二部分：构造函数

        internal BarCodePage()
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
                BarCodeText = textBox.Text;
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
        private void OnBarCodeTypeSelectionChanged(object sender, SelectionChangedEventArgs args)
        {
            if (sender is Microsoft.UI.Xaml.Controls.ComboBox comboBox && !Equals(SelectedBarCodeType, comboBox.SelectedItem))
            {
                SelectedBarCodeType = comboBox.SelectedItem is ComboBoxItemModel barCodeType ? barCodeType : null;
            }
        }

        #endregion 第三部分：挂载事件处理
    }
}
