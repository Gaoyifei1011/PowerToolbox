namespace PowerToolbox.Extensions.BarCodeGenerator
{
    /// <summary>
    /// Specifies the type of QR code
    /// </summary>
    internal enum QRCodeType
    {
        /// <summary>
        /// Standard QR code (versions 1-40)
        /// </summary>
        Standard = 0,

        /// <summary>
        /// Micro QR code (versions M1-M4)
        /// </summary>
        MicroQR = 1,

        /// <summary>
        /// Rectangular Micro QR code (rMQR)
        /// </summary>
        RMQR = 2,
    }
}
