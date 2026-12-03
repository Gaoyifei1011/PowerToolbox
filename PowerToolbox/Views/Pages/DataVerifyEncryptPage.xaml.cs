using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using PowerToolbox.Services.Root;
using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;

// 抑制 IDE0060 警告
#pragma warning disable IDE0060

namespace PowerToolbox.Views.Pages
{
    /// <summary>
    /// 数据校验与加密页面
    /// </summary>
    internal sealed partial class DataVerifyEncryptPage : Page, INotifyPropertyChanged
    {
        #region 第一部分：常量、资源与状态字段

        private readonly string DataDecryptString = ResourceService.DataVerifyEncryptResource.GetString("DataDecrypt");
        private readonly string DataEncryptString = ResourceService.DataVerifyEncryptResource.GetString("DataEncrypt");
        private readonly string DataVerifyString = ResourceService.DataVerifyEncryptResource.GetString("DataVerify");

        #endregion 第一部分：常量、资源与状态字段

        #region 第二部分：属性、列表与事件

        private int SelectedIndex
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(SelectedIndex)));
                }
            }
        }

        private StringCollection DataVerifyEncryptSelectorRadioCollection { get; } = [];

        private ReadOnlyCollection<Type> PageCollection { get; } = new([typeof(DataVerifyPage), typeof(DataEncryptPage), typeof(DataDecryptPage)]);

        public event PropertyChangedEventHandler PropertyChanged;

        #endregion 第二部分：属性、列表与事件

        #region 第三部分：构造函数

        internal DataVerifyEncryptPage()
        {
            InitializeComponent();
            InitializeData();
        }

        #endregion 第三部分：构造函数

        #region 第四部分：父类虚方法重写

        /// <summary>
        /// 导航到该页面时发生的事件
        /// </summary>
        protected override void OnNavigatedTo(NavigationEventArgs args)
        {
            base.OnNavigatedTo(args);
            DataVerifyEncryptFrame.ContentTransitions = SuppressNavigationTransitionCollection;

            // 第一次导航
            if (GetCurrentPageType() is null)
            {
                NavigateTo(PageCollection[0], this);
            }
        }

        #endregion 第四部分：父类虚方法重写

        #region 第五部分：挂载事件处理

        /// <summary>
        /// 点击选择器栏选中项发生变化后发生的事件
        /// </summary>
        private void OnSelectionChanged(object sender, SelectionChangedEventArgs args)
        {
            if (sender is RadioButtons radioButtons && !Equals(SelectedIndex, radioButtons.SelectedIndex))
            {
                SelectedIndex = radioButtons.SelectedIndex;
            }

            if (SelectedIndex >= 0 && SelectedIndex < DataVerifyEncryptSelectorRadioCollection.Count)
            {
                int index = SelectedIndex;
                Type currentPage = GetCurrentPageType();
                int currentIndex = PageCollection.IndexOf(PageCollection.FirstOrDefault(item => Equals(item, currentPage)));

                if (index is 0)
                {
                    if (currentPage is null)
                    {
                        NavigateTo(PageCollection[0]);
                    }
                    else if (!Equals(currentPage, PageCollection[0]))
                    {
                        NavigateTo(PageCollection[0], null, index > currentIndex);
                    }
                }
                else if (index is 1 && !Equals(currentPage, PageCollection[1]))
                {
                    NavigateTo(PageCollection[1], null, index > currentIndex);
                }
                else if (index is 2 && !Equals(currentPage, PageCollection[2]))
                {
                    NavigateTo(PageCollection[2], null, index > currentIndex);
                }
            }
        }

        /// <summary>
        /// 导航失败后发生的事件
        /// </summary>
        private void OnNavigationFailed(object sender, NavigationFailedEventArgs args)
        {
            args.Handled = true;
            int index = PageCollection.IndexOf(PageCollection.FirstOrDefault(item => Equals(item, GetCurrentPageType())));

            if (index >= 0 && index < DataVerifyEncryptSelectorRadioCollection.Count)
            {
                SelectedIndex = index;
            }

            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyEncryptPage), nameof(OnNavigationFailed), 1, args.Exception);
        }

        #endregion 第五部分：挂载事件处理

        #region 第六部分：数据操作与业务逻辑

        /// <summary>
        /// 初始化数据
        /// </summary>
        private void InitializeData()
        {
            DataVerifyEncryptSelectorRadioCollection.Add(DataVerifyString);
            DataVerifyEncryptSelectorRadioCollection.Add(DataEncryptString);
            DataVerifyEncryptSelectorRadioCollection.Add(DataDecryptString);
        }

        /// <summary>
        /// 页面向前导航
        /// </summary>
        private void NavigateTo(Type navigationPageType, object parameter = null, bool? slideDirection = null)
        {
            try
            {
                DataVerifyEncryptFrame.ContentTransitions = slideDirection.HasValue ? slideDirection.Value ? RightSlideNavigationTransitionCollection : LeftSlideNavigationTransitionCollection : SuppressNavigationTransitionCollection;

                // 导航到该项目对应的页面
                DataVerifyEncryptFrame.Navigate(navigationPageType, parameter);
            }
            catch (Exception e)
            {
                LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyEncryptPage), nameof(NavigateTo), 1, e);
            }
        }

        /// <summary>
        /// 获取当前导航到的页
        /// </summary>
        internal Type GetCurrentPageType()
        {
            return DataVerifyEncryptFrame.CurrentSourcePageType;
        }

        /// <summary>
        /// 获取当前导航控件内容对应的页面
        /// </summary>
        internal object GetFrameContent()
        {
            return DataVerifyEncryptFrame.Content;
        }

        #endregion 第六部分：数据操作与业务逻辑
    }
}
