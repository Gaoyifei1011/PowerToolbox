using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using PowerToolbox.Extensions.DataType.Classes;
using PowerToolbox.Services.Root;
using System;
using System.Collections;
using System.Collections.ObjectModel;
using System.Diagnostics;

// 抑制 IDE0060 警告
#pragma warning disable IDE0060

namespace PowerToolbox.Views.Pages
{
    /// <summary>
    /// 自定义扩展菜单页面
    /// </summary>
    internal sealed partial class ShellMenuPage : Page
    {
        #region 第一部分：常量、资源与状态字段

        private readonly string ShellMenuString = ResourceService.ShellMenuResource.GetString("ShellMenu");
        private readonly string ShellMenuEditString = ResourceService.ShellMenuResource.GetString("ShellMenuEdit");

        #endregion 第一部分：常量、资源与状态字段

        #region 第二部分：属性、列表与事件

        internal ReadOnlyCollection<Type> PageCollection { get; } = new([typeof(ShellMenuListPage), typeof(ShellMenuEditPage)]);

        internal WinRTObservableCollection<DictionaryEntry> BreadcrumbBarCollection { get; } = [];

        #endregion 第二部分：属性、列表与事件

        #region 第三部分：构造函数

        internal ShellMenuPage()
        {
            InitializeComponent();
        }

        #endregion 第三部分：构造函数

        #region 第四部分：父类虚方法重写

        /// <summary>
        /// 导航到该页面触发的事件
        /// </summary>
        protected override void OnNavigatedTo(NavigationEventArgs args)
        {
            base.OnNavigatedTo(args);
            ShellMenuFrame.ContentTransitions = SuppressNavigationTransitionCollection;

            // 第一次导航
            if (GetCurrentPageType() is null)
            {
                NavigateTo(PageCollection[0], null, null);
            }
        }

        #endregion 第四部分：父类虚方法重写

        #region 第五部分：挂载事件处理

        /// <summary>
        /// 单击痕迹栏条目时发生的事件
        /// </summary>
        private void OnItemClicked(BreadcrumbBar sender, BreadcrumbBarItemClickedEventArgs args)
        {
            if (args.Item is DictionaryEntry breadcrumbBarItem && BreadcrumbBarCollection.Count is 2 && Equals(breadcrumbBarItem.Key, BreadcrumbBarCollection[0].Key))
            {
                NavigateTo(PageCollection[0], null, false);
            }
        }

        /// <summary>
        /// 导航完成后发生
        /// </summary>
        private void OnNavigated(object sender, NavigationEventArgs args)
        {
            if (BreadcrumbBarCollection.Count is 0 && Equals(GetCurrentPageType(), PageCollection[0]))
            {
                BreadcrumbBarCollection.Add(new()
                {
                    Key = "ShellMenu",
                    Value = ShellMenuString
                });
            }
            else if (BreadcrumbBarCollection.Count is 1 && Equals(GetCurrentPageType(), PageCollection[1]))
            {
                BreadcrumbBarCollection.Add(new()
                {
                    Key = "ShellMenuEdit",
                    Value = ShellMenuEditString
                });
            }
            else if (BreadcrumbBarCollection.Count is 2 && Equals(GetCurrentPageType(), PageCollection[0]))
            {
                BreadcrumbBarCollection.RemoveAt(1);
            }
        }

        /// <summary>
        /// 导航失败后发生的事件
        /// </summary>
        private void OnNavigationFailed(object sender, NavigationFailedEventArgs args)
        {
            args.Handled = true;
        }

        #endregion 第五部分：挂载事件处理

        #region 第六部分：数据操作与业务逻辑

        /// <summary>
        /// 页面向前导航
        /// </summary>
        internal void NavigateTo(Type navigationPageType, object parameter = null, bool? slideDirection = null)
        {
            try
            {
                ShellMenuFrame.ContentTransitions = slideDirection.HasValue ? slideDirection.Value ? RightSlideNavigationTransitionCollection : LeftSlideNavigationTransitionCollection : SuppressNavigationTransitionCollection;

                // 导航到该项目对应的页面
                ShellMenuFrame.Navigate(navigationPageType, parameter);
            }
            catch (Exception e)
            {
                LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(ShellMenuPage), nameof(NavigateTo), 1, e);
            }
        }

        /// <summary>
        /// 获取当前导航到的页
        /// </summary>
        private Type GetCurrentPageType()
        {
            return ShellMenuFrame.CurrentSourcePageType;
        }

        #endregion 第六部分：数据操作与业务逻辑
    }
}
