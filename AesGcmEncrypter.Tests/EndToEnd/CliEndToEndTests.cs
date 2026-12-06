using AesGcmEncrypter;

namespace AesGcmEncrypter.Tests.EndToEnd;

public class CliEndToEndTests {
    [Fact]
    public async Task GenkeyAndHelp_WorkThroughTheCliProcess() {
        using TempDirectory tempDirectory = new();

        CliResult keyResult = await CliRunner.RunAsync(tempDirectory.Root, "genkey");
        Assert.Equal(0, keyResult.ExitCode);
        Assert.Equal(32, Convert.FromBase64String(keyResult.StandardOutput.Trim()).Length);

        CliResult helpResult = await CliRunner.RunAsync(tempDirectory.Root, "--help");
        Assert.Equal(0, helpResult.ExitCode);
        Assert.Contains("genkey", helpResult.CombinedOutput);
        Assert.Contains("encrypt", helpResult.CombinedOutput);
        Assert.Contains("decrypt", helpResult.CombinedOutput);
        Assert.Contains("text", helpResult.CombinedOutput);
    }

    [Fact]
    public async Task FileCommands_RoundTripToTerminalAndTxtAndJsonFiles() {
        using TempDirectory tempDirectory = new();
        string key = new AesGcmEncrypt().GenerateKey();
        string plainTextPath = Path.Combine(tempDirectory.Root, "plain.txt");
        File.WriteAllLines(plainTextPath, ["first line", "second line"]);

        CliResult terminalEncryption = await CliRunner.RunAsync(tempDirectory.Root, "encrypt", "-k", key, "plain.txt");
        Assert.Equal(0, terminalEncryption.ExitCode);
        string[] terminalEncryptedLines = GetLines(terminalEncryption.StandardOutput);
        Assert.Equal(2, terminalEncryptedLines.Length);
        File.WriteAllLines(Path.Combine(tempDirectory.Root, "terminal-encrypted.txt"), terminalEncryptedLines);

        CliResult terminalDecryption = await CliRunner.RunAsync(tempDirectory.Root, "decrypt", "-k", key, "terminal-encrypted.txt");
        Assert.Equal(new[] { "first line", "second line" }, GetLines(terminalDecryption.StandardOutput));

        CliResult fileEncryption = await CliRunner.RunAsync(tempDirectory.Root, "encrypt", "-k", key, "plain.txt", "-o", "encrypted.txt");
        Assert.Equal(0, fileEncryption.ExitCode);
        CliResult fileDecryption = await CliRunner.RunAsync(tempDirectory.Root, "decrypt", "-k", key, "encrypted.txt", "-o", "decrypted.txt");
        Assert.Equal(0, fileDecryption.ExitCode);
        Assert.Equal(new[] { "first line", "second line" }, File.ReadAllLines(Path.Combine(tempDirectory.Root, "decrypted.txt")));

        string plainJson = "{\"name\":\"Ada\",\"items\":[1,2]}";
        File.WriteAllText(Path.Combine(tempDirectory.Root, "plain.json"), plainJson);
        CliResult jsonEncryption = await CliRunner.RunAsync(tempDirectory.Root, "encrypt", "-k", key, "plain.json", "-o", "encrypted.json");
        Assert.Equal(0, jsonEncryption.ExitCode);
        CliResult jsonDecryption = await CliRunner.RunAsync(tempDirectory.Root, "decrypt", "-k", key, "encrypted.json", "-o", "decrypted.json");
        Assert.Equal(0, jsonDecryption.ExitCode);
        Assert.Equal(plainJson, File.ReadAllText(Path.Combine(tempDirectory.Root, "decrypted.json")).TrimEnd('\r', '\n'));
    }

    [Fact]
    public async Task FileCommandValidationFailures_ReturnErrorsWithoutCreatingOutput() {
        using TempDirectory tempDirectory = new();
        string key = new AesGcmEncrypt().GenerateKey();
        File.WriteAllText(Path.Combine(tempDirectory.Root, "unsupported.enc"), "not encrypted");
        File.WriteAllText(Path.Combine(tempDirectory.Root, "input.csv"), "not supported");
        File.WriteAllText(Path.Combine(tempDirectory.Root, "input.txt"), "content");

        CliResult wrongExtension = await CliRunner.RunAsync(tempDirectory.Root, "encrypt", "-k", key, "unsupported.enc", "-o", "unsupported-output.txt");
        Assert.Equal(1, wrongExtension.ExitCode);
        Assert.False(File.Exists(Path.Combine(tempDirectory.Root, "unsupported-output.txt")));

        CliResult csvExtension = await CliRunner.RunAsync(tempDirectory.Root, "encrypt", "-k", key, "input.csv", "-o", "csv-output.txt");
        Assert.Equal(1, csvExtension.ExitCode);
        Assert.False(File.Exists(Path.Combine(tempDirectory.Root, "csv-output.txt")));

        CliResult missingFile = await CliRunner.RunAsync(tempDirectory.Root, "encrypt", "-k", key, "missing.txt", "-o", "missing-output.txt");
        Assert.Equal(1, missingFile.ExitCode);
        Assert.False(File.Exists(Path.Combine(tempDirectory.Root, "missing-output.txt")));

        CliResult invalidKey = await CliRunner.RunAsync(tempDirectory.Root, "encrypt", "-k", "not-base64", "input.txt", "-o", "invalid-key-output.txt");
        Assert.Equal(1, invalidKey.ExitCode);
        Assert.False(File.Exists(Path.Combine(tempDirectory.Root, "invalid-key-output.txt")));

        CliResult missingKey = await CliRunner.RunAsync(tempDirectory.Root, "encrypt", "input.txt", "-o", "missing-key-output.txt");
        Assert.Equal(1, missingKey.ExitCode);
        Assert.False(File.Exists(Path.Combine(tempDirectory.Root, "missing-key-output.txt")));

        CliResult invalidOutputExtension = await CliRunner.RunAsync(tempDirectory.Root, "encrypt", "-k", key, "input.txt", "-o", "invalid-output.xml");
        Assert.Equal(1, invalidOutputExtension.ExitCode);
        Assert.False(File.Exists(Path.Combine(tempDirectory.Root, "invalid-output.xml")));
    }

    [Fact]
    public async Task FailedDecrypt_PreservesExistingOutputAndLeavesNoTemporaryFile() {
        using TempDirectory tempDirectory = new();
        string key = new AesGcmEncrypt().GenerateKey();
        string wrongKey = new AesGcmEncrypt().GenerateKey();
        File.WriteAllText(Path.Combine(tempDirectory.Root, "plain.txt"), "secret");
        CliResult encryption = await CliRunner.RunAsync(tempDirectory.Root, "encrypt", "-k", key, "plain.txt", "-o", "encrypted.txt");
        Assert.Equal(0, encryption.ExitCode);

        string existingOutputPath = Path.Combine(tempDirectory.Root, "existing.txt");
        File.WriteAllText(existingOutputPath, "keep this content");

        CliResult decryption = await CliRunner.RunAsync(tempDirectory.Root, "decrypt", "-k", wrongKey, "encrypted.txt", "-o", "existing.txt");

        Assert.Equal(1, decryption.ExitCode);
        Assert.Equal("keep this content", File.ReadAllText(existingOutputPath));
        Assert.Empty(Directory.GetFiles(tempDirectory.Root, ".existing.txt.*.tmp"));
    }

    [Fact]
    public async Task InvalidJsonInputAndInvalidJsonOutput_DoNotCreateFiles() {
        using TempDirectory tempDirectory = new();
        string key = new AesGcmEncrypt().GenerateKey();
        File.WriteAllText(Path.Combine(tempDirectory.Root, "invalid.json"), "{ invalid }");

        CliResult invalidInput = await CliRunner.RunAsync(tempDirectory.Root, "encrypt", "-k", key, "invalid.json", "-o", "invalid-encrypted.txt");
        Assert.Equal(1, invalidInput.ExitCode);
        Assert.False(File.Exists(Path.Combine(tempDirectory.Root, "invalid-encrypted.txt")));

        File.WriteAllText(Path.Combine(tempDirectory.Root, "not-json.txt"), "not json");
        CliResult encryption = await CliRunner.RunAsync(tempDirectory.Root, "encrypt", "-k", key, "not-json.txt", "-o", "not-json-encrypted.txt");
        Assert.Equal(0, encryption.ExitCode);
        CliResult invalidOutput = await CliRunner.RunAsync(tempDirectory.Root, "decrypt", "-k", key, "not-json-encrypted.txt", "-o", "invalid-decrypted.json");

        Assert.Equal(1, invalidOutput.ExitCode);
        Assert.False(File.Exists(Path.Combine(tempDirectory.Root, "invalid-decrypted.json")));
    }

    [Fact]
    public async Task TextCommands_RoundTripAndReportFailingTextWithoutPartialOutput() {
        using TempDirectory tempDirectory = new();
        string key = new AesGcmEncrypt().GenerateKey();

        CliResult encryption = await CliRunner.RunAsync(tempDirectory.Root, "text", "encrypt", "-k", key, "hello", "second text");
        Assert.Equal(0, encryption.ExitCode);
        string[] encryptedTexts = GetLines(encryption.StandardOutput);
        Assert.Equal(2, encryptedTexts.Length);

        CliResult decryption = await CliRunner.RunAsync(tempDirectory.Root, ["text", "decrypt", "-k", key, .. encryptedTexts]);
        Assert.Equal(0, decryption.ExitCode);
        Assert.Equal(new[] { "hello", "second text" }, GetLines(decryption.StandardOutput));

        CliResult failedDecryption = await CliRunner.RunAsync(tempDirectory.Root, "text", "decrypt", "-k", key, encryptedTexts[0], "not-base64");
        Assert.Equal(1, failedDecryption.ExitCode);
        Assert.Empty(GetLines(failedDecryption.StandardOutput));
        Assert.Contains("Could not decrypt text 2", failedDecryption.CombinedOutput);

        CliResult missingText = await CliRunner.RunAsync(tempDirectory.Root, "text", "encrypt", "-k", key);
        Assert.Equal(1, missingText.ExitCode);
    }

    private static string[] GetLines(string output) => output.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
}