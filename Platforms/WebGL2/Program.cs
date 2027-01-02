using System.Runtime.Versioning;
using MonoGame.Runtime.Browser.WebGL2;
using Chess.game;

[assembly: SupportedOSPlatform("browser")]

await BrowserGame.RunAsync(new ChessGame());
