using System.Runtime.Versioning;
using MonoGame.Runtime.Browser.WebGL2;

[assembly: SupportedOSPlatform("browser")]

await BrowserGame.RunAsync(new ChessGame.ChessGame());
