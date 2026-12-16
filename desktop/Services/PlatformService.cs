using System.Diagnostics;

namespace UniversalSamsungDebloater.Services;

public static class PlatformService
{
    public static void OpenDirectory(string path)
    {
        Directory.CreateDirectory(path);
        string command;
        string[] arguments;
        if (OperatingSystem.IsWindows())
        {
            command = "explorer.exe";
            arguments = [path];
        }
        else if (OperatingSystem.IsMacOS())
        {
            command = "open";
            arguments = [path];
        }
        else
        {
            command = "xdg-open";
            arguments = [path];
        }

        var startInfo = new ProcessStartInfo { FileName = command, UseShellExecute = false };
        foreach (var argument in arguments) startInfo.ArgumentList.Add(argument);
        Process.Start(startInfo);
    }
}
