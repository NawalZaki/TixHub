namespace TixHub.Application.Common.Interfaces;

public interface IQrCodeGenerator
{
    /// <summary>Returns a base64-encoded PNG of the QR code for the given text.</summary>
    string GenerateBase64(string text);
}
