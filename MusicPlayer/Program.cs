using MusicPlayer_66130613;

namespace Musicplayer_66130613

{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // To customize application configuration such as set high DPI settings or default font,
            // see https://aka.ms/applicationconfiguration.
            ApplicationConfiguration.Initialize();
            AppPaths.EnsureDirectories();
            Application.Run(new TrangChu());
        }
    }
}