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
    /// 二维码页面
    /// </summary>
    internal sealed partial class QRCodePage : Page, INotifyPropertyChanged
    {
        #region 第一部分：常量、资源与状态字段

        private readonly string ContentEmptyString = ResourceService.QRCodeResource.GetString("ContentEmpty");
        private readonly string GeneratingString = ResourceService.QRCodeResource.GetString("Generating");
        private readonly string HighString = ResourceService.QRCodeResource.GetString("High");
        private readonly string LowString = ResourceService.QRCodeResource.GetString("Low");
        private readonly string MediumString = ResourceService.QRCodeResource.GetString("Medium");
        private readonly string MicroQRString = ResourceService.QRCodeResource.GetString("MicroQR");
        private readonly string PngFileString = ResourceService.QRCodeResource.GetString("PngFile");
        private readonly string PngString = ResourceService.QRCodeResource.GetString("Png");
        private readonly string QRCodeCreateFailedString = ResourceService.QRCodeResource.GetString("QRCodeCreateFailed");
        private readonly string QRCodeCreateSuccessfullyString = ResourceService.QRCodeResource.GetString("QRCodeCreateSuccessfully");
        private readonly string QRCodeSaveFailedString = ResourceService.QRCodeResource.GetString("QRCodeSaveFailed");
        private readonly string QRCodeSaveSuccessfullyString = ResourceService.QRCodeResource.GetString("QRCodeSaveSuccessfully");
        private readonly string QRCodeWelcomeString = ResourceService.QRCodeResource.GetString("QRCodeWelcome");
        private readonly string QuartileString = ResourceService.QRCodeResource.GetString("Quartile");
        private readonly string RMQRString = ResourceService.QRCodeResource.GetString("RMQR");
        private readonly string SaveString = ResourceService.QRCodeResource.GetString("Save");
        private readonly string SavingString = ResourceService.QRCodeResource.GetString("Saving");
        private readonly string StandardString = ResourceService.QRCodeResource.GetString("Standard");
        private readonly string SvgFileString = ResourceService.QRCodeResource.GetString("SvgFile");
        private readonly string SvgString = ResourceService.QRCodeResource.GetString("Svg");
        private readonly string UnknownString = ResourceService.QRCodeResource.GetString("Unknown");

        #endregion 第一部分：常量、资源与状态字段

        #region 第二部分：属性、列表与事件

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

        private int ModuleSize
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(ModuleSize)));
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

        private string LogoImageHref
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(LogoImageHref)));
                }
            }
        }

        private int LogoSizePercent
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(LogoSizePercent)));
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

        #endregion 第二部分：属性、列表与事件

        #region 第三部分：构造函数

        internal QRCodePage()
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
                QRCodeText = textBox.Text;
            }
        }

        /// <summary>
        /// 二维码生成类型选中项发生变化时触发的事件
        /// </summary>
        private void OnQRCodeTypeSelectionChanged(object sender, SelectionChangedEventArgs args)
        {
            if (sender is Microsoft.UI.Xaml.Controls.ComboBox comboBox && !Equals(SelectedQRCodeType, comboBox.SelectedItem))
            {
                SelectedQRCodeType = comboBox.SelectedItem is ComboBoxItemModel qrCodeType ? qrCodeType : null;

                if (Equals(SelectedQRCodeType, QRCodeTypeList[0]))
                {
                    SelectedErrorCorrectionLevel = ErrorCorrectionLevelList[1];
                }
                else if (Equals(SelectedQRCodeType, QRCodeTypeList[1]))
                {
                    SelectedErrorCorrectionLevel = ErrorCorrectionLevelList[0];
                }
                else if (Equals(SelectedQRCodeType, QRCodeTypeList[2]))
                {
                    SelectedErrorCorrectionLevel = ErrorCorrectionLevelList[1];
                }
            }
        }

        /// <summary>
        /// 二维码生成纠错级别选中项发生变化时触发的事件
        /// </summary>
        private void OnErrorCorrectionLevelSelectionChanged(object sender, SelectionChangedEventArgs args)
        {
            if (sender is Microsoft.UI.Xaml.Controls.ComboBox comboBox && !Equals(SelectedErrorCorrectionLevel, comboBox.SelectedItem))
            {
                SelectedErrorCorrectionLevel = comboBox.SelectedItem is ComboBoxItemModel qrCodeType ? qrCodeType : null;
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
                ModuleSize = 10;
                QuietZoneModule = 4;
                DarkColor = Colors.Black;
                LightColor = Colors.White;

                if (Equals(SelectedIconFormat, IconFormatList[1]))
                {
                    LogoImageHref = string.Empty;
                    LogoSizePercent = 20;
                }
            }
        }

        /// <summary>
        /// 模块大小发生变化后触发的事件
        /// </summary>
        private void OnModuleSizeValueChanged(NumberBox sender, NumberBoxValueChangedEventArgs args)
        {
            if (double.IsNaN(sender.Value))
            {
                ModuleSize = 10;
            }
            else
            {
                int value = Convert.ToInt32(sender.Value);
                if (!Equals(ModuleSize, value))
                {
                    ModuleSize = value;
                    ModuleSize = value <= 0 ? 1 : value;
                }
            }
        }

        /// <summary>
        /// 二维码周围静区模块的数量发生变化后触发的事件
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
        /// 居中徽标图像源内容发生变化后触发的事件
        /// </summary>
        private void OnLogoImageHrefTextChanged(object sender, TextChangedEventArgs args)
        {
            if (sender is Microsoft.UI.Xaml.Controls.TextBox textBox)
            {
                LogoImageHref = textBox.Text;
            }
        }

        /// <summary>
        /// 居中徽标大小发生变化后触发的事件
        /// </summary>
        private void OnLogoSizePercentValueChanged(NumberBox sender, NumberBoxValueChangedEventArgs args)
        {
            if (double.IsNaN(sender.Value))
            {
                LogoSizePercent = 20;
            }
            else
            {
                int value = Convert.ToInt32(sender.Value);
                if (!Equals(LogoSizePercent, value))
                {
                    LogoSizePercent = value;
                    if (value <= 0)
                    {
                        LogoSizePercent = 1;
                    }
                    else if (value > 100)
                    {
                        LogoSizePercent = 100;
                    }
                    else
                    {
                        LogoSizePercent = value;
                    }
                }
            }
        }

        /// <summary>
        ///  生成二维码
        /// </summary>
        private async void OnGenerateQRCodeClicked(object sender, RoutedEventArgs args)
        {
            if (string.IsNullOrEmpty(QRCodeText))
            {
                ResultMessage = ContentEmptyString;
                return;
            }

            IsGenerating = true;
            ResultSeverity = InfoBarSeverity.Informational;
            ResultMessage = GeneratingString;
            (QRCode qrcode, Exception exception) = await CreateQRCodeAsync((QRCodeType)SelectedQRCodeType.SelectedValue, (ErrorCorrectionLevel)SelectedErrorCorrectionLevel.SelectedValue, QRCodeText);

            if (qrcode is not null)
            {
                (BitmapImage qrcodeImage, exception) = await GetQRCodeImageAsync(qrcode, new()
                {
                    DarkColor = System.Drawing.Color.FromArgb(DarkColor.A, DarkColor.R, DarkColor.G, DarkColor.B),
                    LightColor = System.Drawing.Color.FromArgb(LightColor.A, LightColor.R, LightColor.G, LightColor.B),
                    ModuleSize = ModuleSize,
                    QuietZoneModules = QuietZoneModule
                });

                if (qrcodeImage is not null)
                {
                    ImageSource = qrcodeImage;
                    IsImageEmpty = false;
                    IsGenerating = false;
                    ResultSeverity = InfoBarSeverity.Success;
                    ResultMessage = QRCodeCreateSuccessfullyString;
                }
                else
                {
                    ImageSource = null;
                    IsImageEmpty = true;
                    IsGenerating = false;
                    ResultSeverity = InfoBarSeverity.Error;
                    ResultMessage = exception is not null && exception.Message is not null ? string.Format(QRCodeCreateFailedString, exception.Message.Replace("\r", "").Replace("\n", "")) : string.Format(QRCodeCreateFailedString, UnknownString);
                }
            }
            else
            {
                ImageSource = null;
                IsImageEmpty = true;
                IsGenerating = false;
                ResultSeverity = InfoBarSeverity.Error;
                ResultMessage = exception is not null && exception.Message is not null ? string.Format(QRCodeCreateFailedString, exception.Message.Replace("\r", "").Replace("\n", "")) : string.Format(QRCodeCreateFailedString, UnknownString);
            }
        }

        /// <summary>
        /// 保存二维码
        /// </summary>
        private async void OnSaveQRCodeClicked(object sender, RoutedEventArgs args)
        {
            if (string.IsNullOrEmpty(QRCodeText))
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
                (QRCode qrcode, _) = await CreateQRCodeAsync((QRCodeType)SelectedQRCodeType.SelectedValue, (ErrorCorrectionLevel)SelectedErrorCorrectionLevel.SelectedValue, QRCodeText);

                if (qrcode is not null)
                {
                    (BitmapImage qrcodeImage, _) = await GetQRCodeImageAsync(qrcode, new()
                    {
                        DarkColor = System.Drawing.Color.FromArgb(DarkColor.A, DarkColor.R, DarkColor.G, DarkColor.B),
                        LightColor = System.Drawing.Color.FromArgb(LightColor.A, LightColor.R, LightColor.G, LightColor.B),
                        ModuleSize = ModuleSize,
                        QuietZoneModules = QuietZoneModule
                    });

                    if (qrcodeImage is not null)
                    {
                        ImageSource = qrcodeImage;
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

                QRCodePngOptions qrcodePngOptions = new()
                {
                    DarkColor = System.Drawing.Color.FromArgb(DarkColor.A, DarkColor.R, DarkColor.G, DarkColor.B),
                    LightColor = System.Drawing.Color.FromArgb(LightColor.A, LightColor.R, LightColor.G, LightColor.B),
                    ModuleSize = ModuleSize,
                    QuietZoneModules = QuietZoneModule
                };
                QRCodeSvgOptions qrcodeSvgOptions = new()
                {
                    DarkColor = System.Drawing.Color.FromArgb(DarkColor.A, DarkColor.R, DarkColor.G, DarkColor.B),
                    LightColor = System.Drawing.Color.FromArgb(LightColor.A, LightColor.R, LightColor.G, LightColor.B),
                    ModuleSize = ModuleSize,
                    QuietZoneModules = QuietZoneModule,
                    LogoImageHref = LogoImageHref,
                    LogoSizePercent = LogoSizePercent
                };

                (bool result, Exception exception) = await SaveQRCodeAsync(qrcode, Convert.ToString(SelectedIconFormat.SelectedValue), saveFileDialog.FileName, qrcodePngOptions, qrcodeSvgOptions);
                if (result)
                {
                    IsGenerating = false;
                    ResultSeverity = InfoBarSeverity.Success;
                    ResultMessage = QRCodeSaveSuccessfullyString;
                }
                else
                {
                    IsGenerating = false;
                    ResultSeverity = InfoBarSeverity.Error;
                    ResultMessage = exception is not null && exception.Message is not null ? string.Format(QRCodeSaveFailedString, exception.Message.Replace("\r", "").Replace("\n", "")) : string.Format(QRCodeCreateFailedString, UnknownString);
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
            QRCodeTypeList.Add(new() { DisplayMember = StandardString, SelectedValue = QRCodeType.Standard });
            QRCodeTypeList.Add(new() { DisplayMember = MicroQRString, SelectedValue = QRCodeType.MicroQR });
            QRCodeTypeList.Add(new() { DisplayMember = RMQRString, SelectedValue = QRCodeType.RMQR });
            ErrorCorrectionLevelList.Add(new() { DisplayMember = LowString, SelectedValue = ErrorCorrectionLevel.Low });
            ErrorCorrectionLevelList.Add(new() { DisplayMember = MediumString, SelectedValue = ErrorCorrectionLevel.Medium });
            ErrorCorrectionLevelList.Add(new() { DisplayMember = QuartileString, SelectedValue = ErrorCorrectionLevel.Quartile });
            ErrorCorrectionLevelList.Add(new() { DisplayMember = HighString, SelectedValue = ErrorCorrectionLevel.High });
            IconFormatList.Add(new() { DisplayMember = PngString, SelectedValue = ".png" });
            IconFormatList.Add(new() { DisplayMember = SvgString, SelectedValue = ".svg" });
            SelectedQRCodeType = QRCodeTypeList[0];
            SelectedErrorCorrectionLevel = ErrorCorrectionLevelList[1];
            SelectedIconFormat = IconFormatList[0];
            QRCodeText = string.Empty;
            ResultSeverity = InfoBarSeverity.Informational;
            ResultMessage = QRCodeWelcomeString;
            IsGenerating = false;
            ModuleSize = 10;
            QuietZoneModule = 4;
            DarkColor = Colors.Black;
            LightColor = Colors.White;
            ImageSource = null;
            IsImageEmpty = true;
        }

        /// <summary>
        /// 创建二维码
        /// </summary>
        private async Task<(QRCode, Exception)> CreateQRCodeAsync(QRCodeType qrcodeType, ErrorCorrectionLevel errorCorrectionLevel, string data)
        {
            return await Task.Run(() =>
            {
                try
                {
                    if (string.IsNullOrEmpty(data))
                    {
                        throw new ArgumentNullException(nameof(data));
                    }

                    switch (qrcodeType)
                    {
                        case QRCodeType.Standard:
                            {
                                return ValueTuple.Create<QRCode, Exception>(QRCode.Create(data, errorCorrectionLevel), null);
                            }
                        case QRCodeType.MicroQR:
                            {
                                return ValueTuple.Create<QRCode, Exception>(QRCode.CreateMicroQR(data, errorCorrectionLevel), null);
                            }
                        case QRCodeType.RMQR:
                            {
                                return ValueTuple.Create<QRCode, Exception>(QRCode.CreateRMQR(data, errorCorrectionLevel), null);
                            }
                        default:
                            {
                                return ValueTuple.Create<QRCode, Exception>(null, null);
                            }
                    }
                }
                catch (Exception e)
                {
                    LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(QRCodePage), nameof(CreateQRCodeAsync), 1, e);
                    return ValueTuple.Create<QRCode, Exception>(null, e);
                }
            });
        }

        /// <summary>
        /// 获取二维码图片
        /// </summary>
        private async Task<(BitmapImage, Exception)> GetQRCodeImageAsync(QRCode qrcode, QRCodePngOptions qrCodePngOptions = null)
        {
            if (qrcode is null)
            {
                return default;
            }

            (MemoryStream qrcodeMemoryStream, Exception exception) = await Task.Run(() =>
            {
                MemoryStream qrcodeMemoryStream = null;

                try
                {
                    if (qrCodePngOptions is null)
                    {
                        byte[] imageBytes = qrcode.ToPng();
                        qrcodeMemoryStream = new(imageBytes, 0, imageBytes.Length, true, true);
                    }
                    else
                    {
                        byte[] imageBytes = qrcode.ToPng(qrCodePngOptions);
                        qrcodeMemoryStream = new(imageBytes, 0, imageBytes.Length, true, true);
                    }
                    return ValueTuple.Create<MemoryStream, Exception>(qrcodeMemoryStream, null);
                }
                catch (Exception e)
                {
                    LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(QRCodePage), nameof(GetQRCodeImageAsync), 1, e);
                    return ValueTuple.Create<MemoryStream, Exception>(null, e);
                }
            });

            if (qrcodeMemoryStream is not null)
            {
                try
                {
                    BitmapImage qrcodeImage = new();
                    IRandomAccessStream randomAccessStream = qrcodeMemoryStream.AsRandomAccessStream();
                    randomAccessStream.Seek(0);
                    await qrcodeImage.SetSourceAsync(randomAccessStream);
                    qrcodeMemoryStream.Dispose();
                    randomAccessStream.Dispose();
                    return ValueTuple.Create<BitmapImage, Exception>(qrcodeImage, null);
                }
                catch (Exception e)
                {
                    LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(QRCodePage), nameof(GetQRCodeImageAsync), 2, e);
                    return ValueTuple.Create<BitmapImage, Exception>(null, e);
                }
            }
            else
            {
                return ValueTuple.Create<BitmapImage, Exception>(null, exception);
            }
        }

        /// <summary>
        /// 保存二维码
        /// </summary>
        private async Task<(bool, Exception)> SaveQRCodeAsync(QRCode qrcode, string iconFormat, string filePath, QRCodePngOptions qrcodePngOptions = null, QRCodeSvgOptions qrcodeSvgOptions = null)
        {
            if (qrcode is null || string.IsNullOrEmpty(iconFormat) || string.IsNullOrEmpty(filePath))
            {
                return default;
            }

            return await Task.Run(() =>
            {
                try
                {
                    if (iconFormat is ".png")
                    {
                        if (qrcodePngOptions is null)
                        {
                            File.WriteAllBytes(filePath, qrcode.ToPng());
                        }
                        else
                        {
                            File.WriteAllBytes(filePath, qrcode.ToPng(qrcodePngOptions));
                        }
                        return ValueTuple.Create<bool, Exception>(true, null);
                    }
                    else if (iconFormat is ".svg")
                    {
                        string qrcodeSvg = qrcodeSvgOptions is null ? qrcode.ToSvg() : qrcode.ToSvg(qrcodeSvgOptions);
                        File.WriteAllText(filePath, qrcodeSvg, Encoding.UTF8);
                        return ValueTuple.Create<bool, Exception>(true, null);
                    }
                    else
                    {
                        return ValueTuple.Create<bool, Exception>(false, null);
                    }
                }
                catch (Exception e)
                {
                    LogService.WriteLog(TraceEventType.Error, nameof(PowerToolbox), nameof(QRCodePage), nameof(SaveQRCodeAsync), 1, e);
                    return ValueTuple.Create(false, e);
                }
            });
        }

        /// <summary>
        /// 获取选中的图标格式
        /// </summary>
        private Visibility GetSelectedIconFormatVisibility(ComboBoxItemModel selectedIconFormat, ComboBoxItemModel comparedIconFormat)
        {
            return Equals(selectedIconFormat, comparedIconFormat) ? Visibility.Visible : Visibility.Collapsed;
        }

        #endregion 第五部分：数据操作与业务逻辑
    }
}
