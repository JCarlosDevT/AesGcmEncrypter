using System.Diagnostics;

namespace AesGcmEncrypter.Tests.EndToEnd;

internal static class CliRunner {
    private static readonly string ApplicationPath = GetApplicationPath();

    internal static async Task<CliResult> RunAsync(string workingDirectory, params string[] arguments) {
        ProcessStartInfo startInfo = new("dotnet") {
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        startInfo.ArgumentList.Add(ApplicationPath);
        foreach (string argument in arguments) {
            startInfo.ArgumentList.Add(argument);
        }

        using Process process = Process.Start(startInfo) ?? throw new InvalidOperationException("Could not start the CLI process.");
        Task<string> standardOutput = process.StandardOutput.ReadToEndAsync();
        Task<string> standardError = process.StandardError.ReadToEndAsync();
        using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(30));

        try {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException) {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException("The CLI process did not finish within 30 seconds.");
        }

        return new CliResult(process.ExitCode, await standardOutput, await standardError);
    }

    private static string GetApplicationPath() {
        string configuration = new DirectoryInfo(Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory)).Parent?.Name ?? "Debug";
        string repositoryRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../"));
        string applicationPath = Path.Combine(repositoryRoot, "AesGcmEncrypter", "bin", configuration, "net10.0", "AesGcmEncrypter.dll");

        if (!File.Exists(applicationPath)) {
            throw new FileNotFoundException("The application assembly was not built for end-to-end testing.", applicationPath);
        }

        return applicationPath;
    }
}

internal sealed record CliResult(int ExitCode, string StandardOutput, string StandardError) {
    internal string CombinedOutput => StandardOutput + StandardError;
}