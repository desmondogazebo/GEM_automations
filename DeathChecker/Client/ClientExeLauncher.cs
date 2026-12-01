using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;

internal static class ClientExeLauncher
{
    private const string BundleResourceName = "DeathCheckerClient.Bundle.zip";
    private const string DefaultConfigJson =
        "{\r\n" +
        "  \"monitorIntervalMinutes\": 30,\r\n" +
        "  \"discordId\": \"\",\r\n" +
        "  \"gameExecutable\": \"\"\r\n" +
        "}\r\n";

    private static int Main()
    {
        try
        {
            string localAppData = Environment.GetEnvironmentVariable("LOCALAPPDATA");
            if (String.IsNullOrEmpty(localAppData))
                localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (String.IsNullOrEmpty(localAppData))
                throw new InvalidOperationException("The local application data folder is unavailable.");

            string executableDirectory = Path.GetDirectoryName(
                Assembly.GetExecutingAssembly().Location);
            if (String.IsNullOrEmpty(executableDirectory))
                throw new InvalidOperationException("The executable folder is unavailable.");

            string clientDirectory = Path.Combine(localAppData, "EchelonDeathMonitor", "ClientApp");
            Directory.CreateDirectory(clientDirectory);
            ExtractBundle(clientDirectory);

            string pwshPath = EnsurePwsh();
            if (pwshPath == null)
            {
                Console.Error.WriteLine("PowerShell 7 could not be installed.");
                Console.Error.WriteLine("Install PowerShell 7, then launch DeathChecker again.");
                WaitForKey();
                return 1;
            }

            string configPath = Path.Combine(executableDirectory, "config.json");
            RemoveLegacyConfiguration(clientDirectory, localAppData, configPath);
            if (!File.Exists(configPath))
            {
                File.WriteAllText(configPath, DefaultConfigJson, new UTF8Encoding(false));
                Console.WriteLine("Created config.json beside the executable:");
                Console.WriteLine(configPath);
                Console.WriteLine("Set discordId and monitorIntervalMinutes, then launch this executable again.");
                WaitForKey();
                return 0;
            }

            string runtimePath = Path.Combine(clientDirectory, "ClientRuntime.ps1");
            ProcessStartInfo startInfo = new ProcessStartInfo();
            startInfo.FileName = pwshPath;
            startInfo.Arguments = "-NoLogo -NoProfile -ExecutionPolicy Bypass -NoExit -File " +
                QuoteArgument(runtimePath) + " -ConfigPath " + QuoteArgument(configPath);
            startInfo.WorkingDirectory = clientDirectory;
            startInfo.UseShellExecute = false;

            using (Process process = Process.Start(startInfo))
            {
                process.WaitForExit();
                return process.ExitCode;
            }
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine("DeathChecker could not start: " + exception.Message);
            WaitForKey();
            return 1;
        }
    }

    private static void RemoveLegacyConfiguration(
        string clientDirectory,
        string localAppData,
        string currentConfigPath)
    {
        string[] legacyFiles = new string[] {
            Path.Combine(clientDirectory, "config.json"),
            Path.Combine(clientDirectory, "config.example.json"),
            Path.Combine(localAppData, "EchelonDeathMonitor", "discord-id.txt")
        };
        foreach (string path in legacyFiles)
        {
            if (String.Equals(
                Path.GetFullPath(path),
                Path.GetFullPath(currentConfigPath),
                StringComparison.OrdinalIgnoreCase))
                continue;

            if (File.Exists(path))
                File.Delete(path);
        }
    }

    private static void ExtractBundle(string destination)
    {
        string destinationRoot = Path.GetFullPath(destination).TrimEnd(
            Path.DirectorySeparatorChar,
            Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;

        using (Stream bundle = Assembly.GetExecutingAssembly().GetManifestResourceStream(BundleResourceName))
        {
            if (bundle == null)
                throw new InvalidOperationException("The embedded client bundle is missing.");

            using (ZipArchive archive = new ZipArchive(bundle, ZipArchiveMode.Read))
            {
                foreach (ZipArchiveEntry entry in archive.Entries)
                {
                    string relativePath = entry.FullName.Replace('/', Path.DirectorySeparatorChar);
                    string filePath = Path.GetFullPath(Path.Combine(destinationRoot, relativePath));
                    if (!filePath.StartsWith(destinationRoot, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("The embedded client bundle contains an invalid path.");

                    if (entry.FullName.EndsWith("/", StringComparison.Ordinal) ||
                        entry.FullName.EndsWith("\\", StringComparison.Ordinal))
                    {
                        Directory.CreateDirectory(filePath);
                        continue;
                    }

                    Directory.CreateDirectory(Path.GetDirectoryName(filePath));
                    using (Stream source = entry.Open())
                    using (FileStream target = File.Create(filePath))
                        source.CopyTo(target);
                }
            }
        }
    }

    private static string FindPwsh()
    {
        string path = Environment.GetEnvironmentVariable("PATH") ?? String.Empty;
        foreach (string directory in path.Split(Path.PathSeparator))
        {
            string candidate = Path.Combine(directory.Trim('"'), "pwsh.exe");
            if (File.Exists(candidate))
                return candidate;
        }

        string[] candidates = new string[] {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                "PowerShell", "7", "pwsh.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                "PowerShell", "7", "pwsh.exe")
        };
        foreach (string candidate in candidates)
        {
            if (candidate != null && File.Exists(candidate))
                return candidate;
        }
        return null;
    }

    private static string EnsurePwsh()
    {
        string pwshPath = FindPwsh();
        if (pwshPath != null)
            return pwshPath;

        Console.WriteLine("PowerShell 7 was not found. Installing it...");

        string wingetPath = FindWinGet();
        if (wingetPath == null)
        {
            Console.WriteLine("WinGet was not found. Installing WinGet/App Installer...");
            InstallWinGet();
            wingetPath = FindWinGet();
        }

        if (wingetPath == null)
        {
            Console.Error.WriteLine("WinGet is unavailable on this system.");
            return null;
        }

        int wingetExitCode = RunProcess(
            wingetPath,
            "install --exact --id Microsoft.PowerShell --source winget --scope machine " +
            "--accept-package-agreements --accept-source-agreements --disable-interactivity",
            null);
        if (wingetExitCode != 0)
        {
            Console.Error.WriteLine("WinGet could not install PowerShell 7 (exit code " +
                wingetExitCode + ").");
            return null;
        }

        pwshPath = FindPwsh();
        if (pwshPath == null)
        {
            for (int attempt = 0; attempt < 10 && pwshPath == null; attempt++)
            {
                System.Threading.Thread.Sleep(1000);
                pwshPath = FindPwsh();
            }
        }
        return pwshPath;
    }

    private static string FindWinGet()
    {
        string localAppData = Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData);
        string[] candidates = new string[] {
            Path.Combine(localAppData, "Microsoft", "WindowsApps", "winget.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                "System32", "winget.exe")
        };
        foreach (string candidate in candidates)
        {
            if (candidate != null && File.Exists(candidate))
                return candidate;
        }

        string path = Environment.GetEnvironmentVariable("PATH") ?? String.Empty;
        foreach (string directory in path.Split(Path.PathSeparator))
        {
            string candidate = Path.Combine(directory.Trim('"'), "winget.exe");
            if (File.Exists(candidate))
                return candidate;
        }
        return null;
    }

    private static bool InstallWinGet()
    {
        string windowsPowerShell = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Windows),
            "System32", "WindowsPowerShell", "v1.0", "powershell.exe");
        if (!File.Exists(windowsPowerShell))
            return false;

        string command =
            "$ErrorActionPreference='Stop'; " +
            "[Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12; " +
            "$package=Join-Path $env:TEMP 'Microsoft.DesktopAppInstaller.msixbundle'; " +
            "Invoke-WebRequest 'https://aka.ms/getwinget' -OutFile $package; " +
            "Add-AppxPackage -Path $package; " +
            "Remove-Item $package -Force";
        RunProcess(windowsPowerShell,
            "-NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -Command " +
            "\"" + command.Replace("\"", "\\\"") + "\"",
            null);

        for (int attempt = 0; attempt < 10; attempt++)
        {
            System.Threading.Thread.Sleep(1000);
            if (FindWinGet() != null)
                return true;
        }
        return false;
    }

    private static int RunProcess(string fileName, string arguments, string workingDirectory)
    {
        ProcessStartInfo startInfo = new ProcessStartInfo();
        startInfo.FileName = fileName;
        startInfo.Arguments = arguments;
        if (!String.IsNullOrEmpty(workingDirectory))
            startInfo.WorkingDirectory = workingDirectory;
        startInfo.UseShellExecute = false;
        using (Process process = Process.Start(startInfo))
        {
            process.WaitForExit();
            return process.ExitCode;
        }
    }

    private static string QuoteArgument(string value)
    {
        return "\"" + value.Replace("\"", "\\\"") + "\"";
    }

    private static void WaitForKey()
    {
        Console.WriteLine();
        Console.WriteLine("Press any key to close.");
        if (!Console.IsInputRedirected)
            Console.ReadKey(true);
    }
}
