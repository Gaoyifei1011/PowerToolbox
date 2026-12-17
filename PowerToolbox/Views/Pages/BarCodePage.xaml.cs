using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using PowerToolbox.Extensions.BarCodeGenerator;
using PowerToolbox.Models;
using PowerToolbox.Services.Root;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Windows.Storage.Streams;
using Windows.UI;

// 抑制 CA1822，IDE0060 警告
#pragma warning disable CA1822,IDE0060

namespace PowerToolbox.Views.Pages
{
    /// <summary>
    /// 条形码页面
    /// </summary>
    internal sealed partial class BarCodePage : Page, INotifyPropertyChanged
    {
        #region 第一部分：常量、资源与状态字段

        private readonly string BarCodeCreateFailedString = ResourceService.BarCodeResource.GetString("BarCodeCreateFailed");
        private readonly string BarCodeCreateSuccessfullyString = ResourceService.BarCodeResource.GetString("BarCodeCreateSuccessfully");
        private readonly string BarCodeSaveFailedString = ResourceService.BarCodeResource.GetString("BarCodeSaveFailed");
        private readonly string BarCodeSaveSuccessfullyString = ResourceService.BarCodeResource.GetString("BarCodeSaveSuccessfully");
        private readonly string BarCodeWelcomeString = ResourceService.BarCodeResource.GetString("BarCodeWelcome");
        private readonly string CodabarString = ResourceService.BarCodeResource.GetString("Codabar");
        private readonly string Code128String = ResourceService.BarCodeResource.GetString("Code128");
        private readonly string Code39String = ResourceService.BarCodeResource.GetString("Code39");
        private readonly string Code93String = ResourceService.BarCodeResource.GetString("Code93");
        private readonly string ContentEmptyString = ResourceService.BarCodeResource.GetString("ContentEmpty");
        private readonly string Ean13String = ResourceService.BarCodeResource.GetString("Ean13");
        private readonly string Ean8String = ResourceService.BarCodeResource.GetString("Ean8");
        private readonly string GeneratingString = ResourceService.BarCodeResource.GetString("Generating");
        private readonly string ItfString = ResourceService.BarCodeResource.GetString("Itf");
        private readonly string PngFileString = ResourceService.BarCodeResource.GetString("PngFile");
        private readonly string PngString = ResourceService.BarCodeResource.GetString("Png");
        private readonly string SaveString = ResourceService.BarCodeResource.GetString("Save");
        private readonly string SavingString = ResourceService.BarCodeResource.GetString("Saving");
        private readonly string SvgFileString = ResourceService.BarCodeResource.GetString("SvgFile");
        private readonly string SvgString = ResourceService.BarCodeResource.GetString("Svg");
        private readonly string UnknownString = ResourceService.BarCodeResource.GetString("Unknown");
        private readonly string UpcAString = ResourceService.BarCodeResource.GetString("UpcA");

        #endregion 第一部分：常量、资源与状态字段

        #region 第二部分：属性、列表与事件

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

        private bool IncludeCheckSum
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(IncludeCheckSum)));
                }
            }
        }

        private string SupplementCode
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(SupplementCode)));
                }
            }
        }

        private char SelectedStartCharacter
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(SelectedStartCharacter)));
                }
            }
        }

        private char SelectedEndCharacter
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(SelectedEndCharacter)));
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

        private int ModuleWidth
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(ModuleWidth)));
                }
            }
        }

        private int ModuleHeight
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(ModuleHeight)));
                }
            }
        }

        private int QuietZoneModule
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(QuietZoneModule)));
                }
            }
        }

        private Color DarkColor
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DarkColor)));
                }
            }
        }

        private Color SelectedDarkColor
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SelectedDarkColor)));
                }
            }
        }

        private Color LightColor
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(LightColor)));
                }
            }
        }

        private Color SelectedLightColor
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SelectedLightColor)));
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

        private List<ComboBoxItemModel> BarCodeTypeList { get; } = [];

        private List<char> CharacterList { get; } = [];

        private List<ComboBoxItemModel> IconFormatList { get; } = [];

        public event PropertyChangedEventHandler PropertyChanged;

        #endregion 第二部分：属性、列表与事件

        #region 第三部分：构造函数

        internal BarCodePage()
        {
            InitializeComponent();
            InitializeData();
        }

        #endregion 第三部分：构造函数

        #region 第四部分：挂载事件处理

        /// <summary>
        /// 输入内容发生改变时触发的事件
        /// </summary>
        private void OnTextChanged(object sender, TextChangedEventArgs args)
        {
            if (sender is Microsoft.UI.Xaml.Controls.TextBox textBox)
            {
                BarCodeText = textBox.Text;
            }
        }

        /// <summary>
        /// 二维码生成类型选中项发生变化时触发的事件
        /// </summary>
        private void OnBarCodeTypeSelectionChanged(object sender, SelectionChangedEventArgs args)
        {
            if (sender is Microsoft.UI.Xaml.Controls.ComboBox comboBox && !Equals(SelectedBarCodeType, comboBox.SelectedItem))
            {
                SelectedBarCodeType = comboBox.SelectedItem is ComboBoxItemModel barCodeType ? barCodeType : null;

                if (Equals(SelectedBarCodeType, BarCodeTypeList[0]))
                {
                    IncludeCheckSum = false;
                }
                else if (Equals(SelectedBarCodeType, BarCodeTypeList[3]) || Equals(SelectedBarCodeType, BarCodeTypeList[4]) || Equals(SelectedBarCodeType, BarCodeTypeList[5]))
                {
                    SupplementCode = string.Empty;
                }
                else if (Equals(SelectedBarCodeType, BarCodeTypeList[6]))
                {
                    SelectedStartCharacter = CharacterList[0];
                    SelectedEndCharacter = CharacterList[1];
                }
            }
        }

        /// <summary>
        /// 包含校验字符发生更改后触发的事件
        /// </summary>
        private void OnIncludeCheckSumToggled(object sender, RoutedEventArgs args)
        {
            if (sender is ToggleSwitch toggleSwitch && !Equals(IncludeCheckSum, toggleSwitch.IsOn))
            {
                IncludeCheckSum = toggleSwitch.IsOn;
            }
        }

        /// <summary>
        /// 补充码内容发生变化后触发的事件
        /// </summary>
        private void OnSupplementCodeTextChanged(object sender, TextChangedEventArgs args)
        {
            if (sender is Microsoft.UI.Xaml.Controls.TextBox textBox)
            {
                SupplementCode = textBox.Text;
            }
        }

        /// <summary>
        /// 起始字符选中项发生变化后触发的事件
        /// </summary>
        private void OnSelectedStartCharacterSelectionChanged(object sender, SelectionChangedEventArgs args)
        {
            if (sender is Microsoft.UI.Xaml.Controls.ComboBox comboBox && !Equals(SelectedStartCharacter, comboBox.SelectedItem))
            {
                SelectedStartCharacter = comboBox.SelectedItem is char startCharacter ? startCharacter : CharacterList[0];
            }
        }

        /// <summary>
        /// 结束字符选中项发生变化后触发的事件
        /// </summary>
        private void OnSelectedEndCharacterSelectionChanged(object sender, SelectionChangedEventArgs args)
        {
            if (sender is Microsoft.UI.Xaml.Controls.ComboBox comboBox && !Equals(SelectedEndCharacter, comboBox.SelectedItem))
            {
                SelectedEndCharacter = comboBox.SelectedItem is char endCharacter ? endCharacter : CharacterList[0];
            }
        }

        /// <summary>
        /// 图标格式选中项发生变化时触发的事件
        /// </summary>
        private void OnIconFormatSelectionChanged(object sender, SelectionChangedEventArgs args)
        {
            if (sender is Microsoft.UI.Xaml.Controls.ComboBox comboBox && !Equals(SelectedIconFormat, comboBox.SelectedItem))
            {
                SelectedIconFormat = comboBox.SelectedItem is ComboBoxItemModel iconFormat ? iconFormat : null;
                ModuleWidth = 2;
                ModuleHeight = 80;
                QuietZoneModule = 10;
                DarkColor = Colors.Black;
                LightColor = Colors.White;
            }
        }

        /// <summary>
        /// 模块宽度发生变化后触发的事件
        /// </summary>
        private void OnModuleWidthValueChanged(NumberBox sender, NumberBoxValueChangedEventArgs args)
        {
            if (double.IsNaN(sender.Value))
            {
                ModuleWidth = 2;
            }
            else
            {
                int value = Convert.ToInt32(sender.Value);
                if (!Equals(ModuleWidth, value))
                {
                    ModuleWidth = value;
                    ModuleWidth = value <= 0 ? 1 : value;
                }
            }
        }

        /// <summary>
        /// 模块高度发生变化后触发的事件
        /// </summary>
        private void OnModuleHeightValueChanged(NumberBox sender, NumberBoxValueChangedEventArgs args)
        {
            if (double.IsNaN(sender.Value))
            {
                ModuleHeight = 80;
            }
            else
            {
                int value = Convert.ToInt32(sender.Value);
                if (!Equals(ModuleHeight, value))
                {
                    ModuleHeight = value;
                    ModuleHeight = value <= 0 ? 1 : value;
                }
            }
        }

        /// <summary>
        /// 条形码周围静区模块的数量发生变化后触发的事件
        /// </summary>
        private void OnQuietZoneModuleValueChanged(NumberBox sender, NumberBoxValueChangedEventArgs args)
        {
            if (double.IsNaN(sender.Value))
            {
                QuietZoneModule = 10;
            }
            else
            {
                int value = Convert.ToInt32(sender.Value);
                if (!Equals(QuietZoneModule, value))
                {
                    QuietZoneModule = value;
                    QuietZoneModule = value < 0 ? 0 : value;
                }
            }
        }

        /// <summary>
        /// 打开深块颜色浮出控件时触发的事件
        /// </summary>
        private void OnDarkColorFlyoutOpening(object sender, object args)
        {
            SelectedDarkColor = DarkColor;
        }

        /// <summary>
        /// 修改深块颜色
        /// </summary>
        private void OnDarkColorOkClicked(object sender, RoutedEventArgs args)
        {
            DarkColor = SelectedDarkColor;
            if (DarkColorFlyout.IsOpen)
            {
                DarkColorFlyout.Hide();
            }
        }

        /// <summary>
        /// 深块颜色恢复默认
        /// </summary>
        private void OnDarkColorRestoreDefaultClicked(object sender, RoutedEventArgs args)
        {
            SelectedDarkColor = Colors.Black;
        }

        /// <summary>
        /// 关闭深块颜色浮出控件
        /// </summary>
        private void OnDarkColorCancelClicked(object sender, RoutedEventArgs args)
        {
            if (DarkColorFlyout.IsOpen)
            {
                DarkColorFlyout.Hide();
            }
        }

        /// <summary>
        /// 打开浅块颜色浮出控件时触发的事件
        /// </summary>
        private void OnLightColorFlyoutOpening(object sender, object args)
        {
            SelectedLightColor = LightColor;
        }

        /// <summary>
        /// 修改浅块颜色
        /// </summary>
        private void OnLightColorOkClicked(object sender, RoutedEventArgs args)
        {
            LightColor = SelectedLightColor;
            if (LightColorFlyout.IsOpen)
            {
                LightColorFlyout.Hide();
            }
        }

        /// <summary>
        /// 浅块颜色恢复默认
        /// </summary>
        private void OnLightColorRestoreDefaultClicked(object sender, RoutedEventArgs args)
        {
            SelectedLightColor = Colors.White;
        }

        /// <summary>
        /// 关闭浅块颜色浮出控件
        /// </summary>
        private void OnLightColorCancelClicked(object sender, RoutedEventArgs args)
        {
            if (LightColorFlyout.IsOpen)
            {
                LightColorFlyout.Hide();
            }
        }

        /// <summary>
        ///  生成条形码
        /// </summary>
        private async void OnGenerateBarCodeClicked(object sender, RoutedEventArgs args)
        {
            if (string.IsNullOrEmpty(BarCodeText))
            {
                ResultMessage = ContentEmptyString;
                return;
            }

            IsGenerating = true;
            ResultSeverity = InfoBarSeverity.Informational;
            ResultMessage = GeneratingString;
            (Barcode barcode, Exception exception) = await CreateBarCodeAsync((BarcodeType)SelectedBarCodeType.SelectedValue, BarCodeText, IncludeCheckSum, SupplementCode, SelectedStartCharacter, SelectedEndCharacter);

            if (barcode is not null)
            {
                (BitmapImage barcodeImage, exception) = await GetBarCodeImageAsync(barcode, new()
                {
                    DarkColor = System.Drawing.Color.FromArgb(DarkColor.A, DarkColor.R, DarkColor.G, DarkColor.B),
                    LightColor = System.Drawing.Color.FromArgb(LightColor.A, LightColor.R, LightColor.G, LightColor.B),
                    ModuleWidth = ModuleWidth,
                    ModuleHeight = ModuleHeight,
                    QuietZoneModules = QuietZoneModule
                });

                if (barcodeImage is not null)
                {
                    ImageSource = barcodeImage;
                    IsImageEmpty = false;
                    IsGenerating = false;
                    ResultSeverity = InfoBarSeverity.Success;
                    ResultMessage = BarCodeCreateSuccessfullyString;
                }
                else
                {
                    ImageSource = null;
                    IsImageEmpty = true;
                    IsGenerating = false;
                    ResultSeverity = InfoBarSeverity.Error;
                    ResultMessage = exception is not null && exception.Message is not null ? string.Format(BarCodeCreateFailedString, exception.Message.Replace("\r", "").Replace("\n", "")) : string.Format(BarCodeCreateFailedString, UnknownString);
                }
            }
            else
            {
                ImageSource = null;
                IsImageEmpty = true;
                IsGenerating = false;
                ResultSeverity = InfoBarSeverity.Error;
                ResultMessage = exception is not null && exception.Message is not null ? string.Format(BarCodeCreateFailedString, exception.Message.Replace("\r", "").Replace("\n", "")) : string.Format(BarCodeCreateFailedString, UnknownString);
            }
        }

        /// <summary>
        /// 保存条形码
        /// </summary>
        private async void OnSaveBarCodeClicked(object sender, RoutedEventArgs args)
        {
            if (string.IsNullOrEmpty(BarCodeText))
            {
                ResultMessage = ContentEmptyString;
                return;
            }

            string filter = string.Empty;
            if (Equals(SelectedIconFormat, IconFormatList[0]))
            {
                filter = string.Format(".png|{0}", PngFileString);
            }
            else if (Equals(SelectedIconFormat, IconFormatList[1]))
            {
                filter = string.Format(".svg|{0}", SvgFileString);
            }
            SaveFileDialog saveFileDialog = new()
            {
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                Filter = filter,
                DefaultExt = ".*",
                Title = SaveString
            };
            if (saveFileDialog.ShowDialog() is DialogResult.OK && !string.IsNullOrEmpty(saveFileDialog.FileName))
            {
                IsGenerating = true;
                ResultSeverity = InfoBarSeverity.Informational;
                ResultMessage = SavingString;
                (Barcode barcode, _) = await CreateBarCodeAsync((BarcodeType)SelectedBarCodeType.SelectedValue, BarCodeText, IncludeCheckSum, SupplementCode, SelectedStartCharacter, SelectedEndCharacter);

                if (barcode is not null)
                {
                    (BitmapImage barcodeImage, _) = await GetBarCodeImageAsync(barcode, new()
                    {
                        DarkColor = System.Drawing.Color.FromArgb(DarkColor.A, DarkColor.R, DarkColor.G, DarkColor.B),
                        LightColor = System.Drawing.Color.FromArgb(LightColor.A, LightColor.R, LightColor.G, LightColor.B),
                        ModuleWidth = ModuleWidth,
                        ModuleHeight = ModuleHeight,
                        QuietZoneModules = QuietZoneModule
                    });

                    if (barcodeImage is not null)
                    {
                        ImageSource = barcodeImage;
                        IsImageEmpty = false;
                    }
                    else
                    {
                        ImageSource = null;
                        IsImageEmpty = true;
                    }
                }
                else
                {
                    ImageSource = null;
                    IsImageEmpty = true;
                }

                BarcodePngOptions barcodePngOptions = new()
                {
                    DarkColor = System.Drawing.Color.FromArgb(DarkColor.A, DarkColor.R, DarkColor.G, DarkColor.B),
                    LightColor = System.Drawing.Color.FromArgb(LightColor.A, LightColor.R, LightColor.G, LightColor.B),
                    ModuleWidth = ModuleWidth,
                    ModuleHeight = ModuleHeight,
                    QuietZoneModules = QuietZoneModule
                };
                BarcodeSvgOptions barcodeSvgOptions = new()
                {
                    DarkColor = System.Drawing.Color.FromArgb(DarkColor.A, DarkColor.R, DarkColor.G, DarkColor.B),
                    LightColor = System.Drawing.Color.FromArgb(LightColor.A, LightColor.R, LightColor.G, LightColor.B),
                    ModuleWidth = ModuleWidth,
                    ModuleHeight = ModuleHeight,
                    QuietZoneModules = QuietZoneModule
                };

                (bool result, Exception exception) = await SaveBarCodeAsync(barcode, Convert.ToString(SelectedIconFormat.SelectedValue), saveFileDialog.FileName, barcodePngOptions, barcodeSvgOptions);
                if (result)
                {
                    IsGenerating = false;
                    ResultSeverity = InfoBarSeverity.Success;
                    ResultMessage = BarCodeSaveSuccessfullyString;
                }
                else
                {
                    IsGenerating = false;
                    ResultSeverity = InfoBarSeverity.Error;
                    ResultMessage = exception is not null && exception.Message is not null ? string.Format(BarCodeSaveFailedString, exception.Message.Replace("\r", "").Replace("\n", "")) : string.Format(BarCodeCreateFailedString, UnknownString);
                }
            }
            saveFileDialog.Dispose();
        }

        #endregion 第四部分：挂载事件处理

        #region 第五部分：数据操作与业务逻辑

        /// <summary>
        /// 初始化数据
        /// </summary>
        private void InitializeData()
        {
            BarCodeTypeList.Add(new() { DisplayMember = Code39String, SelectedValue = BarcodeType.Code39 });
            BarCodeTypeList.Add(new() { DisplayMember = Code93String, SelectedValue = BarcodeType.Code93 });
            BarCodeTypeList.Add(new() { DisplayMember = Code128String, SelectedValue = BarcodeType.Code128 });
            BarCodeTypeList.Add(new() { DisplayMember = Ean8String, SelectedValue = BarcodeType.Ean8 });
            BarCodeTypeList.Add(new() { DisplayMember = Ean13String, SelectedValue = BarcodeType.Ean13 });
            BarCodeTypeList.Add(new() { DisplayMember = UpcAString, SelectedValue = BarcodeType.UpcA });
            BarCodeTypeList.Add(new() { DisplayMember = CodabarString, SelectedValue = BarcodeType.Codabar });
            BarCodeTypeList.Add(new() { DisplayMember = ItfString, SelectedValue = BarcodeType.Itf });
            CharacterList.Add('A');
            CharacterList.Add('B');
            CharacterList.Add('C');
            CharacterList.Add('D');
            IconFormatList.Add(new() { DisplayMember = PngString, SelectedValue = ".png" });
            IconFormatList.Add(new() { DisplayMember = SvgString, SelectedValue = ".svg" });
            SelectedBarCodeType = BarCodeTypeList[0];
            SelectedIconFormat = IconFormatList[0];
            BarCodeText = string.Empty;
            ResultSeverity = InfoBarSeverity.Informational;
            ResultMessage = BarCodeWelcomeString;
            IsGenerating = false;
            IncludeCheckSum = false;
            SupplementCode = string.Empty;
            SelectedStartCharacter = CharacterList[0];
            SelectedEndCharacter = CharacterList[1];
            ModuleWidth = 2;
            ModuleHeight = 80;
            QuietZoneModule = 10;
            DarkColor = Colors.Black;
            LightColor = Colors.White;
            ImageSource = null;
            IsImageEmpty = true;
        }

        /// <summary>
        /// 创建条形码
        /// </summary>
        private async Task<(Barcode, Exception)> CreateBarCodeAsync(BarcodeType barcodeType, string data, bool includeCheckSum, string extension, char startCharacter, char stopCharacter)
        {
            return await Task.Run(() =>
            {
                try
                {
                    if (string.IsNullOrEmpty(data))
                    {
                        throw new ArgumentNullException(nameof(data));
                    }

                    switch (barcodeType)
                    {
                        case BarcodeType.Code39:
                            {
                                return ValueTuple.Create<Barcode, Exception>(Barcode.CreateCode39(data, includeCheckSum), null);
                            }
                        case BarcodeType.Code93:
                            {
                                return ValueTuple.Create<Barcode, Exception>(Barcode.CreateCode93(data), null);
                            }
                        case BarcodeType.Code128:
                            {
                                return ValueTuple.Create<Barcode, Exception>(Barcode.CreateCode128(data), null);
                            }
                        case BarcodeType.Ean8:
                            {
                                return ValueTuple.Create<Barcode, Exception>(Barcode.CreateEan8(data, extension), null);
                            }
                        case BarcodeType.Ean13:
                            {
                                return ValueTuple.Create<Barcode, Exception>(Barcode.CreateEan13(data, extension), null);
                            }
                        case BarcodeType.UpcA:
                            {
                                return ValueTuple.Create<Barcode, Exception>(Barcode.CreateUpcA(data, extension), null);
                            }
                        case BarcodeType.Codabar:
                            {
                                return ValueTuple.Create<Barcode, Exception>(Barcode.CreateCodabar(data, startCharacter, stopCharacter), null);
                            }
                        case BarcodeType.Itf:
                            {
                                return ValueTuple.Create<Barcode, Exception>(Barcode.CreateItf(data), null);
                            }
                        default:
                            {
                                return ValueTuple.Create<Barcode, Exception>(null, null);
                            }
                    }
                }
                catch (Exception e)
                {
                    LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(BarCodePage), nameof(CreateBarCodeAsync), 1, e);
                    return ValueTuple.Create<Barcode, Exception>(null, e);
                }
            });
        }

        /// <summary>
        /// 获取条形码图片
        /// </summary>
        private async Task<(BitmapImage, Exception)> GetBarCodeImageAsync(Barcode barcode, BarcodePngOptions barCodePngOptions = null)
        {
            if (barcode is null)
            {
                return default;
            }

            (MemoryStream barcodeMemoryStream, Exception exception) = await Task.Run(() =>
            {
                MemoryStream barcodeMemoryStream = null;

                try
                {
                    if (barCodePngOptions is null)
                    {
                        byte[] imageBytes = barcode.ToPng();
                        barcodeMemoryStream = new(imageBytes, 0, imageBytes.Length, true, true);
                    }
                    else
                    {
                        byte[] imageBytes = barcode.ToPng(barCodePngOptions);
                        barcodeMemoryStream = new(imageBytes, 0, imageBytes.Length, true, true);
                    }
                    return ValueTuple.Create<MemoryStream, Exception>(barcodeMemoryStream, null);
                }
                catch (Exception e)
                {
                    LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(BarCodePage), nameof(GetBarCodeImageAsync), 1, e);
                    return ValueTuple.Create<MemoryStream, Exception>(null, e);
                }
            });

            if (barcodeMemoryStream is not null)
            {
                try
                {
                    BitmapImage barcodeImage = new();
                    IRandomAccessStream randomAccessStream = barcodeMemoryStream.AsRandomAccessStream();
                    randomAccessStream.Seek(0);
                    await barcodeImage.SetSourceAsync(randomAccessStream);
                    barcodeMemoryStream.Dispose();
                    randomAccessStream.Dispose();
                    return ValueTuple.Create<BitmapImage, Exception>(barcodeImage, null);
                }
                catch (Exception e)
                {
                    LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(BarCodePage), nameof(GetBarCodeImageAsync), 2, e);
                    return ValueTuple.Create<BitmapImage, Exception>(null, e);
                }
            }
            else
            {
                return ValueTuple.Create<BitmapImage, Exception>(null, exception);
            }
        }

        /// <summary>
        /// 保存条形码
        /// </summary>
        private async Task<(bool, Exception)> SaveBarCodeAsync(Barcode barcode, string iconFormat, string filePath, BarcodePngOptions barcodePngOptions = null, BarcodeSvgOptions barcodeSvgOptions = null)
        {
            if (barcode is null || string.IsNullOrEmpty(iconFormat) || string.IsNullOrEmpty(filePath))
            {
                return default;
            }

            return await Task.Run(() =>
            {
                try
                {
                    if (iconFormat is ".png")
                    {
                        if (barcodePngOptions is null)
                        {
                            File.WriteAllBytes(filePath, barcode.ToPng());
                        }
                        else
                        {
                            File.WriteAllBytes(filePath, barcode.ToPng(barcodePngOptions));
                        }
                        return ValueTuple.Create<bool, Exception>(true, null);
                    }
                    else if (iconFormat is ".svg")
                    {
                        string barcodeSvg = barcodeSvgOptions is null ? barcode.ToSvg() : barcode.ToSvg(barcodeSvgOptions);
                        File.WriteAllText(filePath, barcodeSvg, Encoding.UTF8);
                        return ValueTuple.Create<bool, Exception>(true, null);
                    }
                    else
                    {
                        return ValueTuple.Create<bool, Exception>(false, null);
                    }
                }
                catch (Exception e)
                {
                    LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(BarCodePage), nameof(SaveBarCodeAsync), 1, e);
                    return ValueTuple.Create(false, e);
                }
            });
        }

        /// <summary>
        /// 获取选中的条形码类型
        /// </summary>
        private Visibility GetSelectedBarCodeTypeVisibility(ComboBoxItemModel selectedBarCodeType, string generationOptions)
        {
            if (string.IsNullOrEmpty(generationOptions))
            {
                return Visibility.Collapsed;
            }

            if (generationOptions is "IncludeCheckSum")
            {
                return Equals(selectedBarCodeType, BarCodeTypeList[0]) ? Visibility.Visible : Visibility.Collapsed;
            }
            else if (generationOptions is "SupplementCode")
            {
                return Equals(selectedBarCodeType, BarCodeTypeList[3]) || Equals(selectedBarCodeType, BarCodeTypeList[4]) || Equals(selectedBarCodeType, BarCodeTypeList[5]) ? Visibility.Visible : Visibility.Collapsed;
            }
            else if (generationOptions is "StartCharacter")
            {
                return Equals(selectedBarCodeType, BarCodeTypeList[6]) ? Visibility.Visible : Visibility.Collapsed;
            }
            else if (generationOptions is "EndCharacter")
            {
                return Equals(selectedBarCodeType, BarCodeTypeList[6]) ? Visibility.Visible : Visibility.Collapsed;
            }
            else
            {
                return Visibility.Collapsed;
            }
        }

        #endregion 第五部分：数据操作与业务逻辑
    }
}
