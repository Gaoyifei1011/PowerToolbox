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

            try
            {
                if (await GetDragDropSelectedFileCollectionAsync(args.DataView) is ReadOnlyCollection<string> fileCollection && fileCollection.Count is 1)
                {
                    filePath = fileCollection[0];
                }
            }
            catch (Exception e)
            {
                LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(OnDrop), 1, e);
            }
            finally
            {
                args.Handled = true;
                dragOperationDeferral.Complete();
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

            return await Task.Run(async () =>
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
            string verifiedData = string.Empty;

            switch (dataVerifyType)
            {
                case DataVerifyType.AICH:
                    {
                        try
                        {
                            AICH aich = new();
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = aich.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = aich.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            aich.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.AICH) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.Blake2b:
                    {
                        try
                        {
                            Blake2b blake2b = new();
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = blake2b.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = blake2b.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            blake2b.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.Blake2b) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.Blake3:
                    {
                        try
                        {
                            Blake3 blake3 = new();
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = blake3.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = blake3.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            blake3.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.Blake3) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.BTIH:
                    {
                        try
                        {
                            BTIH btih = new();
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = btih.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = btih.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            btih.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.BTIH) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.CRC_32:
                    {
                        try
                        {
                            Crc32 crc32 = new();
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = crc32.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = crc32.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            crc32.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.CRC_32) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.CRC_64:
                    {
                        try
                        {
                            Crc64 crc64 = new();
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = crc64.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = crc64.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            crc64.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = string.Format("{0:x}", BitConverter.ToUInt64(hashBytes, 0));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.CRC_64) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.ED2K:
                    {
                        try
                        {
                            ED2K ed2k = new();
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = ed2k.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = ed2k.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            ed2k.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.ED2K) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.EdonR224:
                    {
                        try
                        {
                            EdonR224 edonR224 = new();
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = edonR224.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = edonR224.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            edonR224.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.EdonR224) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.EdonR256:
                    {
                        try
                        {
                            EdonR256 edonR256 = new();
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = edonR256.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = edonR256.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            edonR256.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.EdonR256) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.EdonR384:
                    {
                        try
                        {
                            EdonR384 edonR384 = new();
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = edonR384.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = edonR384.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            edonR384.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.EdonR384) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.EdonR512:
                    {
                        try
                        {
                            EdonR512 edonR512 = new();
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = edonR512.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = edonR512.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            edonR512.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.EdonR512) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.GOST12256:
                    {
                        try
                        {
                            GOST12_256 gost12_256 = new();
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = gost12_256.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = gost12_256.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            gost12_256.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.GOST12256) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.GOST12512:
                    {
                        try
                        {
                            GOST12_512 gost12_512 = new();
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = gost12_512.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = gost12_512.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            gost12_512.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.GOST12512) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.GOST94:
                    {
                        try
                        {
                            GOST94 gost94 = new();
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = gost94.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = gost94.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            gost94.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.GOST94) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.GOST94CryptoPro:
                    {
                        try
                        {
                            GOST94CryptoPro gost94CryptoPro = new();
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = gost94CryptoPro.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = gost94CryptoPro.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            gost94CryptoPro.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.GOST94CryptoPro) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.HAS160:
                    {
                        try
                        {
                            Has160 has160 = new();
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = has160.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = has160.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            has160.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.HAS160) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.Keccak224:
                    {
                        try
                        {
                            Keccak keccak = new(224);
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = keccak.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = keccak.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            keccak.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.Keccak224) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.Keccak256:
                    {
                        try
                        {
                            Keccak keccak = new(256);
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = keccak.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = keccak.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            keccak.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.Keccak256) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.Keccak384:
                    {
                        try
                        {
                            Keccak keccak = new(384);
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = keccak.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = keccak.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            keccak.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.Keccak384) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.Keccak512:
                    {
                        try
                        {
                            Keccak keccak = new(512);
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = keccak.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = keccak.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            keccak.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.Keccak512) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.MD2:
                    {
                        try
                        {
                            MD2 md2 = new();
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = md2.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = md2.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            md2.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.MD2) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.MD4:
                    {
                        try
                        {
                            MD4 md4 = new();
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = md4.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = md4.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            md4.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.MD4) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.MD5:
                    {
                        try
                        {
                            MD5 md5 = MD5.Create();
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = md5.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = md5.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            md5.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.MD5) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.RIPEMD_128:
                    {
                        try
                        {
                            RIPEMD128 ripemd128 = new();
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = ripemd128.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = ripemd128.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            ripemd128.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.RIPEMD_128) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.RIPEMD_160:
                    {
                        try
                        {
                            RIPEMD160 ripemd160 = RIPEMD160.Create();
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = ripemd160.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = ripemd160.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            ripemd160.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.RIPEMD_160) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.SHA_1:
                    {
                        try
                        {
                            SHA1 sha1 = SHA1.Create();
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = sha1.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = sha1.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            sha1.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.SHA_1) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.SHA_224:
                    {
                        try
                        {
                            Sha224 sha224 = new();
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = sha224.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = sha224.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            sha224.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.SHA_224) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.SHA_256:
                    {
                        try
                        {
                            Shake256 sha256 = new();
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = sha256.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            sha256.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.SHA_256) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.SHA_384:
                    {
                        try
                        {
                            SHA384 sha384 = SHA384.Create();
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = sha384.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = sha384.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            sha384.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.SHA_384) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.SHA_512:
                    {
                        try
                        {
                            SHA512 sha512 = SHA512.Create();
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = sha512.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = sha512.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            sha512.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.SHA_512) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.SHA3_224:
                    {
                        try
                        {
                            Sha3_224 sha3_224 = new();
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = sha3_224.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = sha3_224.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            sha3_224.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.SHA3_224) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.SHA3_256:
                    {
                        try
                        {
                            Sha3_256 sha3_256 = new();
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = sha3_256.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = sha3_256.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            sha3_256.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.SHA3_256) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.SHA3_384:
                    {
                        try
                        {
                            Sha3_384 sha3_384 = new();
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = sha3_384.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = sha3_384.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            sha3_384.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.SHA3_384) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.SHA3_512:
                    {
                        try
                        {
                            Sha3_512 sha3_512 = new();
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = sha3_512.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = sha3_512.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            sha3_512.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.SHA3_512) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.Shake128:
                    {
                        try
                        {
                            Shake128 shake128 = new();
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = shake128.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = shake128.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            shake128.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.Shake128) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.Shake256:
                    {
                        try
                        {
                            Shake256 shake256 = new();
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = shake256.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = shake256.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            shake256.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.Shake256) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.SM3:
                    {
                        try
                        {
                            SM3 sm3 = new();
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = sm3.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = sm3.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            sm3.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.SM3) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.Snefru128:
                    {
                        try
                        {
                            Snefru128 snefru128 = new();
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = snefru128.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = snefru128.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            snefru128.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.Snefru128) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.Snefru256:
                    {
                        try
                        {
                            Snefru256 snefru256 = new();
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = snefru256.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = snefru256.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            snefru256.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.Snefru256) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.TIGER:
                    {
                        try
                        {
                            Tiger tiger = new(1);
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = tiger.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = tiger.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            tiger.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.TIGER) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.TIGER2:
                    {
                        try
                        {
                            Tiger tiger = new(128);
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = tiger.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = tiger.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            tiger.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.TIGER2) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.TTH:
                    {
                        try
                        {
                            TTH tth = new();
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = tth.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = tth.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            tth.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.TTH) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.WHIRLPOOL:
                    {
                        try
                        {
                            Whirlpool whirlpool = new();
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = whirlpool.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = whirlpool.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            whirlpool.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.WHIRLPOOL) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.XXH32:
                    {
                        try
                        {
                            XxHash32 xxHash32 = new();
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = xxHash32.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = xxHash32.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            xxHash32.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.XXH32) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.XXH64:
                    {
                        try
                        {
                            XXHash64 xxhash64 = new(0);
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = xxhash64.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = xxhash64.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            xxhash64.Dispose();

                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.XXH64) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.XXH3_64:
                    {
                        try
                        {
                            XxHash3_64 xxhash3_64 = new();
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = xxhash3_64.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = xxhash3_64.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            xxhash3_64.Dispose();
                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.XXH3_64) + 1, e);
                        }
                        break;
                    }
                case DataVerifyType.XXH3_128:
                    {
                        try
                        {
                            XxHash3_128 xxhash3_128 = new();
                            byte[] hashBytes = null;
                            if (!string.IsNullOrEmpty(contentData))
                            {
                                if (selectedVerifyIndex is 0 && File.Exists(contentData))
                                {
                                    FileStream fileStream = new(contentData, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
                                    hashBytes = xxhash3_128.ComputeHash(fileStream);
                                    fileStream.Dispose();
                                }
                                else if (selectedVerifyIndex is 1)
                                {
                                    hashBytes = xxhash3_128.ComputeHash(Encoding.UTF8.GetBytes(contentData));
                                }
                            }
                            xxhash3_128.Dispose();
                            if (hashBytes is not null)
                            {
                                verifiedData = Convert.ToString(BitConverter.ToString(hashBytes).Replace("-", string.Empty));
                            }
                        }
                        catch (Exception e)
                        {
                            LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(DataVerifyPage), nameof(GetVerifiedData), Convert.ToInt32(DataVerifyType.XXH3_128) + 1, e);
                        }
                        break;
                    }
            }

            return verifiedData;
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
