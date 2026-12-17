using QRCoder;
using TixHub.Application.Common.Interfaces;

namespace TixHub.Infrastructure.Documents;

public sealed class QrCodeGenerator : IQrCodeGenerator
{
    public string GenerateBase64(string text)
    {
        using var qrGenerator = new QRCodeGenerator();
        var qrData = qrGenerator.CreateQrCode(text, QRCodeGenerator.ECCLevel.Q);
        using var qrCode = new PngByteQRCode(qrData);
        var pngBytes = qrCode.GetGraphic(10);
        return Convert.ToBase64String(pngBytes);
    }
}
