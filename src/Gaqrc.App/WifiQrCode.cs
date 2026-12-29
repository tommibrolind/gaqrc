using System.Text;
using QRCoder;

namespace Gaqrc.App;

internal static class WifiQrCode
{
    private const int MinimumImageSize = 960;

    public static byte[] CreatePng(string ssid, string password, bool isOpen, bool isHidden)
    {
        var type = isOpen ? "nopass" : "WPA";
        var payload = new StringBuilder($"WIFI:T:{type};S:{Escape(ssid)};");
        if (!isOpen)
            payload.Append($"P:{Escape(password)};");
        if (isHidden)
            payload.Append("H:true;");
        payload.Append(';');

        using var qrData = QRCodeGenerator.GenerateQrCode(payload.ToString(), QRCodeGenerator.ECCLevel.M, forceUtf8: true);
        using var renderer = new PngByteQRCode(qrData);
        var pixelsPerModule = (int)Math.Ceiling((double)MinimumImageSize / qrData.ModuleMatrix.Count);
        return renderer.GetGraphic(pixelsPerModule, drawQuietZones: true);
    }

    private static string Escape(string value)
    {
        var escaped = new StringBuilder(value.Length);
        foreach (var character in value)
        {
            if (character is '\\' or ';' or ':' or ',' or '"')
                escaped.Append('\\');
            escaped.Append(character);
        }

        return escaped.ToString();
    }
}
