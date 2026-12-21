using System;

namespace grzyClothTool;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        if (args is ["--portable-check"])
        {
            // Load the same application resources without entering the UI message loop.
            try
            {
                var probe = new App();
                probe.InitializeComponent();
                Helpers.PortableCheck.Run();
                Console.WriteLine("Portable resources and PNG/DDS checks passed.");
                return 0;
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error);
                return 1;
            }
        }

        var app = new App();
        app.InitializeComponent();
        return app.Run();
    }
}
