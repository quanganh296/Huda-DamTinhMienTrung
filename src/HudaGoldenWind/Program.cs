namespace HudaGoldenWind;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        // Keep ALL runtime temporary data strictly inside this app's directory on Drive D:
        // Never touch Drive C: temp/AppData folders.
        string baseDir = AppContext.BaseDirectory;
        string runtimeRoot = Path.Combine(baseDir, ".runtime_data");
        string tempDir = Path.Combine(runtimeRoot, "Temp");
        Directory.CreateDirectory(tempDir);

        Environment.SetEnvironmentVariable("TEMP", tempDir);
        Environment.SetEnvironmentVariable("TMP", tempDir);
        Environment.SetEnvironmentVariable("TMPDIR", tempDir);

        bool autoPlay = false;
        int? overrideDurationSeconds = null;
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i].Equals("--autoplay", StringComparison.OrdinalIgnoreCase))
            {
                autoPlay = true;
            }
            else if (args[i].Equals("--duration", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length &&
                     int.TryParse(args[i + 1], out int sec))
            {
                overrideDurationSeconds = Math.Clamp(sec, AppSettings.MinDurationSeconds, AppSettings.MaxDurationSeconds);
                i++;
            }
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm(runtimeRoot, autoPlay, overrideDurationSeconds));
    }
}
