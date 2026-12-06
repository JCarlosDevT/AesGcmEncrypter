using System.CommandLine;
using System.CommandLine.Parsing;
using AesGcmEncrypter.Validation;

namespace AesGcmEncrypter.Tests;

public class InputValidatorsTests {
    [Theory]
    [InlineData(".txt")]
    [InlineData(".json")]
    [InlineData(".TXT")]
    [InlineData(".JSON")]
    public void PlainFileExtension_AcceptsExistingSupportedFiles(string extension) {
        using TempDirectory tempDirectory = new();
        string path = Path.Combine(tempDirectory.Root, $"input{extension}");
        File.WriteAllText(path, "content");

        ParseResult result = ParsePlainFile(path);

        Assert.Empty(result.Errors);
    }

    [Theory]
    [InlineData(".csv")]
    [InlineData(".enc")]
    [InlineData("")]
    public void PlainFileExtension_RejectsUnsupportedExtensions(string extension) {
        using TempDirectory tempDirectory = new();
        string path = Path.Combine(tempDirectory.Root, $"input{extension}");
        File.WriteAllText(path, "content");

        ParseResult result = ParsePlainFile(path);

        Assert.NotEmpty(result.Errors);
    }

    [Fact]
    public void PlainFileExtension_RejectsMissingFile() {
        using TempDirectory tempDirectory = new();
        string missingPath = Path.Combine(tempDirectory.Root, "missing.txt");

        ParseResult result = ParsePlainFile(missingPath);

        Assert.NotEmpty(result.Errors);
    }

    [Theory]
    [InlineData("result.txt")]
    [InlineData("result.json")]
    [InlineData("result.TXT")]
    [InlineData("result.JSON")]
    public void OutputExtension_AcceptsSupportedExtensions(string outputPath) {
        ParseResult result = ParseOption(InputValidators.OutputExtension, "--output", "-o", outputPath);

        Assert.Empty(result.Errors);
    }

    [Fact]
    public void OutputExtension_RejectsUnsupportedExtension() {
        ParseResult result = ParseOption(InputValidators.OutputExtension, "--output", "-o", "result.xml");

        Assert.NotEmpty(result.Errors);
    }

    [Fact]
    public void Base64Key_Accepts32ByteKey() {
        string key = Convert.ToBase64String(new byte[32]);

        ParseResult result = ParseOption(InputValidators.Base64Key, "--key", "-k", key);

        Assert.Empty(result.Errors);
    }

    [Theory]
    [InlineData("not-base64")]
    [InlineData("AQIDBA==")]
    public void Base64Key_RejectsInvalidOrWrongLengthKey(string key) {
        ParseResult result = ParseOption(InputValidators.Base64Key, "--key", "-k", key);

        Assert.NotEmpty(result.Errors);
    }

    [Fact]
    public void EnsureValidJson_AcceptsMultilineJson() {
        string[] lines = ["{", "  \"name\": \"Ada\"", "}"];

        InputValidators.EnsureValidJson(lines);
    }

    [Fact]
    public void EnsureValidJson_RejectsInvalidJson() {
        Assert.ThrowsAny<System.Text.Json.JsonException>(() => InputValidators.EnsureValidJson(["{ invalid }"]));
    }

    private static ParseResult ParsePlainFile(string path) {
        Argument<string> argument = new("file");
        argument.Validators.Add(InputValidators.PlainFileExtension);
        RootCommand root = new();
        root.Arguments.Add(argument);

        return root.Parse([path]);
    }

    private static ParseResult ParseOption(Action<OptionResult> validator, string alias, string shortAlias, string value) {
        Option<string> option = new(alias, shortAlias);
        option.Validators.Add(validator);
        RootCommand root = new();
        root.Options.Add(option);

        return root.Parse([alias, value]);
    }
}