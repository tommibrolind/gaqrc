# gaqrc – Generate A QR-Code

Skapa en QR-kod som låter gäster ansluta till ditt Wi-Fi utan att skriva in lösenordet på mobilen. gaqrc är en offlineapp med ett Windows 3.11-inspirerat gränssnitt.

![gaqrc i Windows med en QR-kod för det påhittade nätverket gaqrc-demo](docs/gaqrc-windows.png)

## Skrivbordsappen för Windows

Starta `gaqrc.exe` på Windows x64. Appen är byggd med Avalonia, innehåller .NET och kan köras direkt. Om du bygger appen själv hittar du exe-filen i `artifacts/gaqrc-win-x64/`.

1. Skriv in nätverksnamnet (SSID) och lösenordet. Välj **Öppet nätverk** om nätverket saknar lösenord och kryssa i **Dolt nätverk** om nätverket inte visar sitt namn.
2. Skanna QR-koden med kameran på en iPhone eller Android-mobil och bekräfta anslutningen. På vissa Android-mobiler finns en QR-läsare i Wi-Fi-inställningarna.
3. Välj **Spara som PNG…** och ange var bilden ska sparas.

Appen stöder WPA/WPA2 Personal samt öppna och dolda nätverk. Nätverksuppgifterna behandlas lokalt. Den som har QR-koden eller PNG-bilden kan läsa nätverksnamnet och eventuellt lösenordet.

| Kortkommando | Funktion |
| --- | --- |
| Ctrl+O eller Ctrl+S | Spara som PNG |
| Ctrl+X | Stäng gaqrc |
| Ctrl+G | Visa hjälp |
| Ctrl+K | Rensa det aktiva inmatningsfältet |

I raden längst ned betyder `^` Ctrl, som i GNU nano.

## Utveckling

Öppna `gaqrc.slnx` i Visual Studio eller kör projektet med .NET 10 SDK.

```powershell
dotnet run --project src/Gaqrc.App
```

Bygg en fristående exe-fil för Windows x64.

```powershell
dotnet publish src/Gaqrc.App -c Release -p:PublishProfile=Windows-x64 -o artifacts/gaqrc-win-x64
```

Skrivbordsappen använder [QRCoder](https://www.nuget.org/packages/QRCoder/1.6.0). Båda versionerna använder [ZXings Wi-Fi-format](https://github.com/zxing/zxing/wiki/Barcode-Contents#wi-fi-network-config-android-ios-11).

## Webbversionen

Öppna `index.html` i en modern webbläsare och håll programfilerna tillsammans. Webbversionen fungerar offline. `vendor/qrcodegen.js` är [Nayukis QR Code Generator 1.8.0](https://cdn.jsdelivr.net/npm/nayuki-qr-code-generator@1.8.0/index.js) med modulens exportsats borttagen så att den kan läsas in från en lokal HTML-fil. MIT-licensen finns i filen.

## Licens

gaqrcs egen kod ges ut under [MIT-licensen](LICENSE).
