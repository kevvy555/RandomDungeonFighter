// Match app.manifest DPI awareness; ensures WinForms host reports DPI consistently before the game window is created.
System.Windows.Forms.Application.SetHighDpiMode(System.Windows.Forms.HighDpiMode.PerMonitorV2);

using var game = new RandomDungeonFighter.GraphicsEngine.Game1();
game.Run();
