using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using PowerToolbox.Extensions.DataType.Classes;
using PowerToolbox.Extensions.DataType.Enums;
using PowerToolbox.Extensions.Hashing;
using PowerToolbox.Models;
using PowerToolbox.Services.Root;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;

// 抑制 CA1822，CA2022，IDE0060 警告
#pragma warning disable CA1822,CA2022,IDE0060

namespace PowerToolbox.Views.Pages
{
    /// <summary>
    /// 数据校验页面
    /// </summary>
    internal sealed partial class DataVerifyPage : Page, INotifyPropertyChanged
    {
        #region 第一部分：常量、资源与状态字段

        private readonly string AICHString = ResourceService.DataVerifyResource.GetString("AICH");
        private readonly string Blake2bString = ResourceService.DataVerifyResource.GetString("Blake2b");
        private readonly string Blake3String = ResourceService.DataVerifyResource.GetString("Blake3");
        private readonly string BTIHString = ResourceService.DataVerifyResource.GetString("BTIH");
        private readonly string ContentString = ResourceService.DataVerifyResource.GetString("Content");
        private readonly string ContentEmptyString = ResourceService.DataVerifyResource.GetString("ContentEmpty");
        private readonly string ContentInitializeString = ResourceService.DataVerifyResource.GetString("ContentInitialize");
        private readonly string ContentVerifyFailedString = ResourceService.DataVerifyResource.GetString("ContentVerifyFailed");
        private readonly string ContentVerifyPartSuccessfullyString = ResourceService.DataVerifyResource.GetString("ContentVerifyPartSuccessfully");
        private readonly string ContentVerifyWholeSuccessfullyString = ResourceService.DataVerifyResource.GetString("ContentVerifyWholeSuccessfully");
        private readonly string CRC32String = ResourceService.DataVerifyResource.GetString("CRC32");
        private readonly string CRC64String = ResourceService.DataVerifyResource.GetString("CRC64");
        private readonly string DragOverContentString = ResourceService.DataVerifyResource.GetString("DragOverContent");
        private readonly string ED2KString = ResourceService.DataVerifyResource.GetString("ED2K");
        private readonly string EdonR224String = ResourceService.DataVerifyResource.GetString("EdonR224");
        private readonly string EdonR256String = ResourceService.DataVerifyResource.GetString("EdonR256");
        private readonly string EdonR384String = ResourceService.DataVerifyResource.GetString("EdonR384");
        private readonly string EdonR512String = ResourceService.DataVerifyResource.GetString("EdonR512");
        private readonly string GOST12256String = ResourceService.DataVerifyResource.GetString("GOST12256");
        private readonly string GOST12512String = ResourceService.DataVerifyResource.GetString("GOST12512");
        private readonly string GOST94String = ResourceService.DataVerifyResource.GetString("GOST94");
        private readonly string GOST94CryptoProString = ResourceService.DataVerifyResource.GetString("GOST94CryptoPro");
        private readonly string FileString = ResourceService.DataVerifyResource.GetString("File");
        private readonly string FileInitializeString = ResourceService.DataVerifyResource.GetString("FileInitialize");
        private readonly string FileNotExistedString = ResourceService.DataVerifyResource.GetString("FileNotExisted");
        private readonly string FileNotSelectedString = ResourceService.DataVerifyResource.GetString("FileNotSelected");
        private readonly string FileVerifyFailedString = ResourceService.DataVerifyResource.GetString("FileVerifyFailed");
        private readonly string FileVerifyPartSuccessfullyString = ResourceService.DataVerifyResource.GetString("FileVerifyPartSuccessfully");
        private readonly string FileVerifyWholeSuccessfullyString = ResourceService.DataVerifyResource.GetString("FileVerifyWholeSuccessfully");
        private readonly string Has160String = ResourceService.DataVerifyResource.GetString("Has160");
        private readonly string Keccak224String = ResourceService.DataVerifyResource.GetString("Keccak224");
        private readonly string Keccak256String = ResourceService.DataVerifyResource.GetString("Keccak256");
        private readonly string Keccak384String = ResourceService.DataVerifyResource.GetString("Keccak384");
        private readonly string Keccak512String = ResourceService.DataVerifyResource.GetString("Keccak512");
        private readonly string MD2String = ResourceService.DataVerifyResource.GetString("MD2");
        private readonly string MD4String = ResourceService.DataVerifyResource.GetString("MD4");
        private readonly string MD5String = ResourceService.DataVerifyResource.GetString("MD5");
        private readonly string NoMultiFileString = ResourceService.DataVerifyResource.GetString("NoMultiFile");
        private readonly string RIPEMD128String = ResourceService.DataVerifyResource.GetString("RIPEMD128");
        private readonly string RIPEMD160String = ResourceService.DataVerifyResource.GetString("RIPEMD160");
        private readonly string SelectFileString = ResourceService.DataVerifyResource.GetString("SelectFile");
        private readonly string SHA1String = ResourceService.DataVerifyResource.GetString("SHA1");
        private readonly string SHA224String = ResourceService.DataVerifyResource.GetString("SHA224");
        private readonly string SHA256String = ResourceService.DataVerifyResource.GetString("SHA256");
        private readonly string SHA3224String = ResourceService.DataVerifyResource.GetString("SHA3224");
        private readonly string SHA3256String = ResourceService.DataVerifyResource.GetString("SHA3256");
        private readonly string SHA3384String = ResourceService.DataVerifyResource.GetString("SHA3384");
        private readonly string SHA3512String = ResourceService.DataVerifyResource.GetString("SHA3512");
        private readonly string SHA384String = ResourceService.DataVerifyResource.GetString("SHA384");
        private readonly string SHA512String = ResourceService.DataVerifyResource.GetString("SHA512");
        private readonly string Shake128String = ResourceService.DataVerifyResource.GetString("Shake128");
        private readonly string Shake256String = ResourceService.DataVerifyResource.GetString("Shake256");
        private readonly string SM3String = ResourceService.DataVerifyResource.GetString("SM3");
        private readonly string Snefru128String = ResourceService.DataVerifyResource.GetString("Snefru128");
        private readonly string Snefru256String = ResourceService.DataVerifyResource.GetString("Snefru256");
        private readonly string TIGERString = ResourceService.DataVerifyResource.GetString("TIGER");
        private readonly string TIGER2String = ResourceService.DataVerifyResource.GetString("TIGER2");
        private readonly string TTHString = ResourceService.DataVerifyResource.GetString("TTH");
        private readonly string UnknownErrorString = ResourceService.DataVerifyResource.GetString("UnknownError");
        private readonly string UseLowerCaseString = ResourceService.DataVerifyResource.GetString("UseLowerCase");
        private readonly string UseUpperCaseString = ResourceService.DataVerifyResource.GetString("UseUpperCase");
        private readonly string VerifyingString = ResourceService.DataVerifyResource.GetString("Verifying");
        private readonly string VerifyTypeNotSelectedString = ResourceService.DataVerifyResource.GetString("VerifyTypeNotSelected");
        private readonly string WhirlpoolString = ResourceService.DataVerifyResource.GetString("Whirlpool");
        private readonly string XXH3128String = ResourceService.DataVerifyResource.GetString("XXH3128");
        private readonly string XXH32String = ResourceService.DataVerifyResource.GetString("XXH32");
        private readonly string XXH364String = ResourceService.DataVerifyResource.GetString("XXH364");
        private readonly string XXH64String = ResourceService.DataVerifyResource.GetString("XXH64");
        private int selectVerifyIndex = -1;
        private string selectedVerifyFile = string.Empty;
        private string selectedVerifyContent = string.Empty;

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

        internal string VerifyFile
        {
            get;

            set
            {
                if (!string.Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(VerifyFile)));
                }
            }
        }

        private string VerifyContent
        {
            get;

            set
            {
                if (!string.Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(VerifyContent)));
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

        private ComboBoxItemModel SelectedUpperCaseType
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(SelectedUpperCaseType)));
                }
            }
        }

        internal bool IsVerifying
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(IsVerifying)));
                }
            }
        }

        private StringCollection DataVerifySelectorRadioCollection { get; } = [];

        private List<DataVerifyTypeModel> DataVerifyTypeList { get; } = [];

        private List<ComboBoxItemModel> UpperCaseTypeList { get; } = [];

        private WinRTObservableCollection<DataVerifyResultModel> DataVerifyResultCollection { get; } = [];

        public event PropertyChangedEventHandler PropertyChanged;

        #endregion 第二部分：属性、列表与事件

        #region 第三部分：构造函数

        internal DataVerifyPage()
        {
            InitializeComponent();
            InitializeData();
        }

        #endregion 第三部分：构造函数

        #region 第四部分：挂载事件处理

        /// <summary>
        /// 设置拖动的数据的可视表示形式
        /// </summary>
        private async void OnDataDragOver(object sender, Microsoft.UI.Xaml.DragEventArgs args)
        {
            DragOperationDeferral dragOperationDeferral = args.GetDeferral();

            try
            {
                if (IsVerifying)
                {
                    args.AcceptedOperation = DataPackageOperation.None;
                    args.DragUIOverride.IsCaptionVisible = true;
                    args.DragUIOverride.IsContentVisible = false;
                    args.DragUIOverride.IsGlyphVisible = true;
                    args.DragUIOverride.Caption = VerifyingString;
                }
                else
                {
                    if (await GetDragDropSelectedFileCollectionAsync(args.DataView) is ReadOnlyCollection<string> fileCollection && fileCollection.Count is 1)
                    {
                        args.AcceptedOperation = DataPackageOperation.Copy;
                        args.DragUIOverride.IsCaptionVisible = true;
                        args.DragUIOverride.IsContentVisible = false;
                        args.DragUIOverride.IsGlyphVisible = true;
                        args.DragUIOverride.Caption = DragOverContentString;
                    }
                    else
                    {
                        args.AcceptedOperation = DataPackageOperation.None;
                        args.DragUIOverride.IsCaptionVisible = true;
                        args.DragUIOverride.IsContentVisible = false;
                        args.DragUIOverride.IsGlyphVisible = true;
                        args.DragUIOverride.Caption = NoMultiFileString;
                    }
                }
            }
            catch (Exception e)
            {
                LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(OnDragOver), 1, e);
            }
            finally
            {
                args.Handled = true;
                dragOperationDeferral.Complete();
            }
        }

        /// <summary>
        /// 拖动文件完成后获取文件信息
        /// </summary>
        private async void OnDataDrop(object sender, Microsoft.UI.Xaml.DragEventArgs args)
        {
            DragOperationDeferral dragOperationDeferral = args.GetDeferral();
            string filePath = string.Empty;
            ReadOnlyCollection<string> fileCollection = await GetDragDropSelectedFileCollectionAsync(args.DataView);
            dragOperationDeferral.Complete();
            args.Handled = true;
            if (fileCollection is not null && fileCollection.Count is 1)
            {
                filePath = fileCollection[0];
            }

            if (File.Exists(filePath))
            {
                VerifyFile = filePath;
            }
        }

        /// <summary>
        /// 选中项发生改变时触发的事件
        /// </summary>
        private void OnSelectionChanged(object sender, SelectionChangedEventArgs args)
        {
            if (sender is RadioButtons radioButtons && !Equals(SelectedIndex, radioButtons.SelectedIndex))
            {
                SelectedIndex = radioButtons.SelectedIndex;
            }

            if (SelectedIndex >= 0 && SelectedIndex < DataVerifySelectorRadioCollection.Count)
            {
                int index = SelectedIndex;
                if (index is 0 && ResultSeverity is InfoBarSeverity.Informational)
                {
                    ResultMessage = FileInitializeString;
                }
                else if (index is 1 && ResultSeverity is InfoBarSeverity.Informational)
                {
                    ResultMessage = ContentInitializeString;
                }
            }
        }

        /// <summary>
        /// 打开本地文件
        /// </summary>
        private void OnOpenLocalFileClicked(object sender, RoutedEventArgs args)
        {
            OpenFileDialog openFileDialog = new()
            {
                Multiselect = false,
                Title = SelectFileString
            };
            if (openFileDialog.ShowDialog() is DialogResult.OK && !string.IsNullOrEmpty(openFileDialog.FileName))
            {
                VerifyFile = openFileDialog.FileName;
            }
            openFileDialog.Dispose();
        }

        /// <summary>
        /// 校验内容发生改变时触发的事件
        /// </summary>
        private void OnTextChanged(object sender, TextChangedEventArgs args)
        {
            if (sender is Microsoft.UI.Xaml.Controls.TextBox textBox)
            {
                VerifyContent = textBox.Text;
            }
        }

        /// <summary>
        /// 输出格式选项发生变化后触发的事件
        /// </summary>
        private void OnUseUpperCaseSelectionChanged(object sender, SelectionChangedEventArgs args)
        {
            if (sender is Microsoft.UI.Xaml.Controls.ComboBox comboBox && !Equals(SelectedUpperCaseType, comboBox.SelectedItem))
            {
                SelectedUpperCaseType = comboBox.SelectedItem is ComboBoxItemModel upperCaseType ? upperCaseType : null;

                if (SelectedUpperCaseType is not null)
                {
                    if (Equals(SelectedUpperCaseType, UpperCaseTypeList[0]))
                    {
                        foreach (DataVerifyResultModel dataVerifyResultItem in DataVerifyResultCollection)
                        {
                            dataVerifyResultItem.Result = dataVerifyResultItem.Result.ToLowerInvariant();
                        }
                    }
                    else if (Equals(SelectedUpperCaseType, UpperCaseTypeList[1]))
                    {
                        foreach (DataVerifyResultModel dataVerifyResultItem in DataVerifyResultCollection)
                        {
                            dataVerifyResultItem.Result = dataVerifyResultItem.Result.ToUpperInvariant();
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 全选
        /// </summary>
        private void OnSelectAllClicked(object sender, RoutedEventArgs args)
        {
            DataVerifyGridView.SelectAll();
        }

        /// <summary>
        /// 全部不选
        /// </summary>
        private void OnSelectNoneClicked(object sender, RoutedEventArgs args)
        {
            DataVerifyGridView.DeselectRange(new(0, (uint)DataVerifyGridView.Items.Count));
        }

        /// <summary>
        /// 全部反选
        /// </summary>
        private void OnSelectReverseClicked(object sender, RoutedEventArgs args)
        {
            ReadOnlyCollection<Microsoft.UI.Xaml.Data.ItemIndexRange> selectedRangeList = new([.. DataVerifyGridView.SelectedRanges]);
            DataVerifyGridView.SelectAll();
            foreach (Microsoft.UI.Xaml.Data.ItemIndexRange itemIndexRange in selectedRangeList)
            {
                DataVerifyGridView.DeselectRange(itemIndexRange);
            }
        }

        /// <summary>
        /// 开始数据校验
        /// </summary>
        private async void OnStartVerifyClicked(object sender, RoutedEventArgs args)
        {
            selectVerifyIndex = SelectedIndex;
            selectedVerifyFile = VerifyFile;
            selectedVerifyContent = VerifyContent;
            if (!VerifyCheck(selectVerifyIndex, selectedVerifyFile, selectedVerifyContent))
            {
                return;
            }

            List<DataVerifyTypeModel> selectedDataVerifyTypeList = [];
            foreach (object dataVerifyTypeItemObj in DataVerifyGridView.SelectedItems)
            {
                if (dataVerifyTypeItemObj is DataVerifyTypeModel dataVerifyType)
                {
                    selectedDataVerifyTypeList.Add(dataVerifyType);
                }
            }

            if (selectedDataVerifyTypeList.Count is 0)
            {
                ResultSeverity = InfoBarSeverity.Error;
                ResultMessage = VerifyTypeNotSelectedString;
                return;
            }

            IsVerifying = true;
            ResultSeverity = InfoBarSeverity.Informational;
            ResultMessage = VerifyingString;
            DataVerifyResultCollection.Clear();
            if (await GetDataVerifyResultCollectionAsync(selectVerifyIndex, selectedVerifyFile, selectedVerifyContent, selectedDataVerifyTypeList.AsReadOnly()) is ReadOnlyCollection<DataVerifyResultModel> dataVerifyResultCollection)
            {
                UpdateDataVerifyResult(selectVerifyIndex, selectedDataVerifyTypeList.AsReadOnly(), dataVerifyResultCollection);
            }
            else
            {
                ResultSeverity = InfoBarSeverity.Error;
                if (selectVerifyIndex is 0)
                {
                    ResultMessage = FileVerifyFailedString;
                }
                else if (selectVerifyIndex is 1)
                {
                    ResultMessage = ContentVerifyFailedString;
                }
            }
            IsVerifying = false;
        }

        #endregion 第四部分：挂载事件处理

        #region 第五部分：数据操作与业务逻辑

        /// <summary>
        /// 初始化数据
        /// </summary>
        private void InitializeData()
        {
            DataVerifySelectorRadioCollection.Add(FileString);
            DataVerifySelectorRadioCollection.Add(ContentString);
            DataVerifyTypeList.Add(new() { Name = AICHString, DataVerifyType = DataVerifyType.AICH });
            DataVerifyTypeList.Add(new() { Name = Blake2bString, DataVerifyType = DataVerifyType.Blake2b });
            DataVerifyTypeList.Add(new() { Name = Blake3String, DataVerifyType = DataVerifyType.Blake3 });
            DataVerifyTypeList.Add(new() { Name = BTIHString, DataVerifyType = DataVerifyType.BTIH });
            DataVerifyTypeList.Add(new() { Name = CRC32String, DataVerifyType = DataVerifyType.CRC_32 });
            DataVerifyTypeList.Add(new() { Name = CRC64String, DataVerifyType = DataVerifyType.CRC_64 });
            DataVerifyTypeList.Add(new() { Name = ED2KString, DataVerifyType = DataVerifyType.ED2K });
            DataVerifyTypeList.Add(new() { Name = EdonR224String, DataVerifyType = DataVerifyType.EdonR224 });
            DataVerifyTypeList.Add(new() { Name = EdonR256String, DataVerifyType = DataVerifyType.EdonR256 });
            DataVerifyTypeList.Add(new() { Name = EdonR384String, DataVerifyType = DataVerifyType.EdonR384 });
            DataVerifyTypeList.Add(new() { Name = EdonR512String, DataVerifyType = DataVerifyType.EdonR512 });
            DataVerifyTypeList.Add(new() { Name = GOST12256String, DataVerifyType = DataVerifyType.GOST12256 });
            DataVerifyTypeList.Add(new() { Name = GOST12512String, DataVerifyType = DataVerifyType.GOST12512 });
            DataVerifyTypeList.Add(new() { Name = GOST94String, DataVerifyType = DataVerifyType.GOST94 });
            DataVerifyTypeList.Add(new() { Name = GOST94CryptoProString, DataVerifyType = DataVerifyType.GOST94CryptoPro });
            DataVerifyTypeList.Add(new() { Name = Keccak224String, DataVerifyType = DataVerifyType.Keccak224 });
            DataVerifyTypeList.Add(new() { Name = Keccak256String, DataVerifyType = DataVerifyType.Keccak256 });
            DataVerifyTypeList.Add(new() { Name = Keccak384String, DataVerifyType = DataVerifyType.Keccak384 });
            DataVerifyTypeList.Add(new() { Name = Keccak512String, DataVerifyType = DataVerifyType.Keccak512 });
            DataVerifyTypeList.Add(new() { Name = Has160String, DataVerifyType = DataVerifyType.HAS160 });
            DataVerifyTypeList.Add(new() { Name = MD2String, DataVerifyType = DataVerifyType.MD2 });
            DataVerifyTypeList.Add(new() { Name = MD4String, DataVerifyType = DataVerifyType.MD4 });
            DataVerifyTypeList.Add(new() { Name = MD5String, DataVerifyType = DataVerifyType.MD5 });
            DataVerifyTypeList.Add(new() { Name = RIPEMD128String, DataVerifyType = DataVerifyType.RIPEMD_128 });
            DataVerifyTypeList.Add(new() { Name = RIPEMD160String, DataVerifyType = DataVerifyType.RIPEMD_160 });
            DataVerifyTypeList.Add(new() { Name = SHA1String, DataVerifyType = DataVerifyType.SHA_1 });
            DataVerifyTypeList.Add(new() { Name = SHA224String, DataVerifyType = DataVerifyType.SHA_224 });
            DataVerifyTypeList.Add(new() { Name = SHA256String, DataVerifyType = DataVerifyType.SHA_256 });
            DataVerifyTypeList.Add(new() { Name = SHA384String, DataVerifyType = DataVerifyType.SHA_384 });
            DataVerifyTypeList.Add(new() { Name = SHA512String, DataVerifyType = DataVerifyType.SHA_512 });
            DataVerifyTypeList.Add(new() { Name = SHA3224String, DataVerifyType = DataVerifyType.SHA3_224 });
            DataVerifyTypeList.Add(new() { Name = SHA3256String, DataVerifyType = DataVerifyType.SHA3_256 });
            DataVerifyTypeList.Add(new() { Name = SHA3384String, DataVerifyType = DataVerifyType.SHA3_384 });
            DataVerifyTypeList.Add(new() { Name = SHA3512String, DataVerifyType = DataVerifyType.SHA3_512 });
            DataVerifyTypeList.Add(new() { Name = Shake128String, DataVerifyType = DataVerifyType.Shake128 });
            DataVerifyTypeList.Add(new() { Name = Shake256String, DataVerifyType = DataVerifyType.Shake256 });
            DataVerifyTypeList.Add(new() { Name = SM3String, DataVerifyType = DataVerifyType.SM3 });
            DataVerifyTypeList.Add(new() { Name = Snefru128String, DataVerifyType = DataVerifyType.Snefru128 });
            DataVerifyTypeList.Add(new() { Name = Snefru256String, DataVerifyType = DataVerifyType.Snefru256 });
            DataVerifyTypeList.Add(new() { Name = TIGERString, DataVerifyType = DataVerifyType.TIGER });
            DataVerifyTypeList.Add(new() { Name = TIGER2String, DataVerifyType = DataVerifyType.TIGER2 });
            DataVerifyTypeList.Add(new() { Name = TTHString, DataVerifyType = DataVerifyType.TTH });
            DataVerifyTypeList.Add(new() { Name = WhirlpoolString, DataVerifyType = DataVerifyType.WHIRLPOOL });
            DataVerifyTypeList.Add(new() { Name = XXH32String, DataVerifyType = DataVerifyType.XXH32 });
            DataVerifyTypeList.Add(new() { Name = XXH64String, DataVerifyType = DataVerifyType.XXH64 });
            DataVerifyTypeList.Add(new() { Name = XXH3128String, DataVerifyType = DataVerifyType.XXH3_128 });
            DataVerifyTypeList.Add(new() { Name = XXH364String, DataVerifyType = DataVerifyType.XXH3_64 });
            UpperCaseTypeList.Add(new() { SelectedValue = "UseLowerCase", DisplayMember = UseLowerCaseString });
            UpperCaseTypeList.Add(new() { SelectedValue = "SelectedUpperCaseType", DisplayMember = UseUpperCaseString });
            SelectedUpperCaseType = UpperCaseTypeList[0];
            SelectedIndex = 0;
        }

        /// <summary>
        /// 校验检查
        /// </summary>
        private bool VerifyCheck(int selectedIndex, string selectedVerifyFile, string selectedVerifyContent)
        {
            if (selectedIndex is 0 && string.IsNullOrEmpty(selectedVerifyFile))
            {
                ResultSeverity = InfoBarSeverity.Error;
                if (string.IsNullOrEmpty(selectedVerifyFile))
                {
                    ResultMessage = FileNotSelectedString;
                }
                else if (!File.Exists(selectedVerifyFile))
                {
                    ResultMessage = FileNotExistedString;
                }
                else
                {
                    ResultMessage = UnknownErrorString;
                }
                return false;
            }
            else if (selectedIndex is 1 && string.IsNullOrEmpty(selectedVerifyContent))
            {
                ResultSeverity = InfoBarSeverity.Error;
                ResultMessage = ContentEmptyString;
                return false;
            }

            return true;
        }

        /// <summary>
        /// 获取校验后的数据
        /// </summary>
        private async Task<ReadOnlyCollection<DataVerifyResultModel>> GetDataVerifyResultCollectionAsync(int selectedIndex, string selectedVerifyFile, string selectedVerifyContent, ReadOnlyCollection<DataVerifyTypeModel> selectedDataVerifyTypeCollection)
        {
            if (selectedDataVerifyTypeCollection is null || selectedDataVerifyTypeCollection.Count is 0)
            {
                return default;
            }

            return await Task.Run(() =>
            {
                List<DataVerifyResultModel> dataVerifyResultList = [];
                foreach (DataVerifyTypeModel dataVerifyTypeItem in selectedDataVerifyTypeCollection)
                {
                    string verifyResultContent = string.Empty;
                    if (selectedIndex is 0 && !string.IsNullOrEmpty(selectedVerifyFile))
                    {
                        verifyResultContent = GetVerifiedData(dataVerifyTypeItem.DataVerifyType, selectedIndex, selectedVerifyFile);
                    }
                    else if (selectedIndex is 1 && !string.IsNullOrEmpty(selectedVerifyContent))
                    {
                        verifyResultContent = GetVerifiedData(dataVerifyTypeItem.DataVerifyType, selectedIndex, selectedVerifyContent);
                    }

                    if (!string.IsNullOrEmpty(verifyResultContent))
                    {
                        dataVerifyResultList.Add(new()
                        {
                            Name = dataVerifyTypeItem.Name,
                            Result = verifyResultContent
                        });
                    }
                }

                dataVerifyResultList.Sort((item1, item2) => item1.Name.CompareTo(item2.Name));
                return dataVerifyResultList.AsReadOnly();
            });
        }

        /// <summary>
        /// 获取校验数据
        /// </summary>
        private string GetVerifiedData(DataVerifyType dataVerifyType, int selectedVerifyIndex, string contentData)
        {
            if (string.IsNullOrEmpty(contentData) || selectedVerifyIndex is not (0 or 1))
            {
                return string.Empty;
            }

            try
            {
                // 将选项到算法的映射集中在一处。文件与文本共用同一个实例创建逻辑，
                // 防止两个入口使用不同的算法或遗漏资源释放。每次调用单独创建实例。
                using HashAlgorithm algorithm = dataVerifyType switch
                {
                    DataVerifyType.AICH => new AICH(),
                    DataVerifyType.Blake2b => new Blake2b(),
                    DataVerifyType.Blake3 => new Blake3(),
                    DataVerifyType.BTIH => new BTIH(),
                    DataVerifyType.CRC_32 => new Crc32(),
                    DataVerifyType.CRC_64 => new Crc64(),
                    DataVerifyType.ED2K => new ED2K(),
                    DataVerifyType.EdonR224 => new EdonR224(),
                    DataVerifyType.EdonR256 => new EdonR256(),
                    DataVerifyType.EdonR384 => new EdonR384(),
                    DataVerifyType.EdonR512 => new EdonR512(),
                    DataVerifyType.GOST12256 => new GOST12_256(),
                    DataVerifyType.GOST12512 => new GOST12_512(),
                    DataVerifyType.GOST94 => new GOST94(),
                    DataVerifyType.GOST94CryptoPro => new GOST94CryptoPro(),
                    DataVerifyType.HAS160 => new Has160(),
                    DataVerifyType.Keccak224 => new Keccak(224),
                    DataVerifyType.Keccak256 => new Keccak(256),
                    DataVerifyType.Keccak384 => new Keccak(384),
                    DataVerifyType.Keccak512 => new Keccak(512),
                    DataVerifyType.MD2 => new MD2(),
                    DataVerifyType.MD4 => new MD4(),
                    DataVerifyType.MD5 => MD5.Create(),
                    DataVerifyType.RIPEMD_128 => new RIPEMD128(),
                    DataVerifyType.RIPEMD_160 => RIPEMD160.Create(),
                    DataVerifyType.SHA_1 => SHA1.Create(),
                    DataVerifyType.SHA_224 => new Sha224(),
                    // SHA-256 与 SHAKE256 使用不同算法，不能因名称相似而复用后者。
                    DataVerifyType.SHA_256 => SHA256.Create(),
                    DataVerifyType.SHA_384 => SHA384.Create(),
                    DataVerifyType.SHA_512 => SHA512.Create(),
                    DataVerifyType.SHA3_224 => new Sha3_224(),
                    DataVerifyType.SHA3_256 => new Sha3_256(),
                    DataVerifyType.SHA3_384 => new Sha3_384(),
                    DataVerifyType.SHA3_512 => new Sha3_512(),
                    DataVerifyType.Shake128 => new Shake128(),
                    DataVerifyType.Shake256 => new Shake256(),
                    DataVerifyType.SM3 => new SM3(),
                    DataVerifyType.Snefru128 => new Snefru128(),
                    DataVerifyType.Snefru256 => new Snefru256(),
                    DataVerifyType.TIGER => new Tiger(1),
                    DataVerifyType.TIGER2 => new Tiger(128),
                    DataVerifyType.TTH => new TTH(),
                    DataVerifyType.WHIRLPOOL => new Whirlpool(),
                    DataVerifyType.XXH32 => new XxHash32(),
                    DataVerifyType.XXH64 => new XXHash64(0),
                    DataVerifyType.XXH3_64 => new XxHash3_64(),
                    DataVerifyType.XXH3_128 => new XxHash3_128(),
                    _ => throw new ArgumentOutOfRangeException(nameof(dataVerifyType))
                };

                byte[] hashBytes;
                if (selectedVerifyIndex is 0)
                {
                    // 文件可能在页面检查后被移走或锁定，直接打开并交给下方统一处理异常。
                    // 即使读取或计算中断，using 也会及时释放文件句柄。
                    using FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                    hashBytes = algorithm.ComputeHash(fileStream);
                }
                else
                {
                    hashBytes = algorithm.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                }

                // Crc64 返回本机字节序的 UInt64。固定输出 16 位十六进制，保留前导零。
                // 其他算法沿用项目原来的字节顺序，大小写由结果页面统一处理。
                return dataVerifyType is DataVerifyType.CRC_64 ? BitConverter.ToUInt64(hashBytes, 0).ToString("X16") : BitConverter.ToString(hashBytes).Replace("-", string.Empty);
            }
            catch (Exception e)
            {
                // 单项失败不影响其余算法，沿用原有的枚举值加一作为日志编号。
                LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(dataVerifyType) + 1, e);
                return string.Empty;
            }
        }

        /// <summary>
        /// 更新数据校验结果
        /// </summary>
        private void UpdateDataVerifyResult(int selectedIndex, ReadOnlyCollection<DataVerifyTypeModel> selectedDataVerifyTypeCollection, ReadOnlyCollection<DataVerifyResultModel> dataVerifyResultCollection)
        {
            if (selectedDataVerifyTypeCollection is null || dataVerifyResultCollection is null)
            {
                ResultSeverity = InfoBarSeverity.Error;
                if (selectedIndex is 0)
                {
                    ResultMessage = FileVerifyFailedString;
                }
                else if (selectedIndex is 1)
                {
                    ResultMessage = ContentVerifyFailedString;
                }
                return;
            }

            if (Equals(SelectedUpperCaseType, UpperCaseTypeList[0]))
            {
                if (dataVerifyResultCollection.Count > 0)
                {
                    foreach (DataVerifyResultModel dataVerifyResultItem in dataVerifyResultCollection)
                    {
                        dataVerifyResultItem.Result = dataVerifyResultItem.Result.ToLowerInvariant();
                        DataVerifyResultCollection.Add(dataVerifyResultItem);
                    }
                }
            }
            else if (Equals(SelectedUpperCaseType, UpperCaseTypeList[1]))
            {
                if (dataVerifyResultCollection.Count > 0)
                {
                    foreach (DataVerifyResultModel dataVerifyResultItem in dataVerifyResultCollection)
                    {
                        dataVerifyResultItem.Result = dataVerifyResultItem.Result.ToUpperInvariant();
                        DataVerifyResultCollection.Add(dataVerifyResultItem);
                    }
                }
            }

            if (DataVerifyResultCollection.Count > 0)
            {
                ResultSeverity = InfoBarSeverity.Success;
                if (Equals(selectedDataVerifyTypeCollection.Count, DataVerifyResultCollection.Count))
                {
                    if (selectedIndex is 0)
                    {
                        ResultMessage = string.Format(FileVerifyWholeSuccessfullyString, DataVerifyResultCollection.Count);
                    }
                    else if (selectedIndex is 1)
                    {
                        ResultMessage = string.Format(ContentVerifyWholeSuccessfullyString, DataVerifyResultCollection.Count);
                    }
                }
                else
                {
                    if (selectedIndex is 0)
                    {
                        ResultMessage = string.Format(FileVerifyPartSuccessfullyString, DataVerifyResultCollection.Count, selectedDataVerifyTypeCollection.Count - DataVerifyResultCollection.Count);
                    }
                    else if (selectedIndex is 1)
                    {
                        ResultMessage = string.Format(ContentVerifyPartSuccessfullyString, DataVerifyResultCollection.Count, selectedDataVerifyTypeCollection.Count - DataVerifyResultCollection.Count);
                    }
                }
            }
            else
            {
                ResultSeverity = InfoBarSeverity.Error;
                if (selectedIndex is 0)
                {
                    ResultMessage = FileVerifyFailedString;
                }
                else if (selectedIndex is 1)
                {
                    ResultMessage = ContentVerifyFailedString;
                }
            }
        }

        /// <summary>
        /// 获取拖拽支持选中的文件
        /// </summary>
        private async Task<ReadOnlyCollection<string>> GetDragDropSelectedFileCollectionAsync(DataPackageView dataPackageView)
        {
            if (dataPackageView is null)
            {
                return default;
            }

            return await Task.Run(async () =>
            {
                List<string> fileList = [];

                try
                {
                    if (dataPackageView.Contains(StandardDataFormats.StorageItems))
                    {
                        foreach (IStorageItem storageItem in await dataPackageView.GetStorageItemsAsync())
                        {
                            fileList.Add(storageItem.Path);
                        }
                    }
                }
                catch (Exception e)
                {
                    LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetDragDropSelectedFileCollectionAsync), 1, e);
                }
                return fileList.AsReadOnly();
            });
        }

        /// <summary>
        /// 获取要校验的类型
        /// </summary>
        private Visibility GetDataVerifyTypeVisibility(int selectedIndex, int comparedSelectedIndex)
        {
            return Equals(selectedIndex, comparedSelectedIndex) ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>
        /// 获取校验结果列表显示类型
        /// </summary>
        private Visibility GetVerifyResultVisibility(bool isVerifying, int verifyCount)
        {
            return isVerifying ? Visibility.Collapsed : verifyCount > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        #endregion 第五部分：数据操作与业务逻辑
    }
}
