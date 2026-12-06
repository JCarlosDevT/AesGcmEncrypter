using System.CommandLine;
using AesGcmEncrypter.IO;
using AesGcmEncrypter.Interfaces;
using AesGcmEncrypter.Validation;

namespace AesGcmEncrypter.Commands;

internal static class EncryptFileCommand {
    internal static Command Create(IAesGcmEncrypt crypto) {
        Argument<string> fileArgument = new("file") {
            Description = "The .txt or .json file to encrypt."
        };
        fileArgument.Validators.Add(InputValidators.PlainFileExtension);

        Option<string> keyOption = CommonOptions.CreateKeyOption();
        Option<string> outputOption = CommonOptions.CreateOutputOption();
        Command command = new("encrypt", "Encrypts a .txt or .json file.");
        command.Arguments.Add(fileArgument);
        command.Options.Add(keyOption);
        command.Options.Add(outputOption);
        command.SetAction(parseResult => CommandRunner.Run(() => {
            string filePath = parseResult.GetValue(fileArgument)!;
            string key = parseResult.GetValue(keyOption)!;
            string? outputPath = parseResult.GetValue(outputOption);
            string[] plainLines = File.ReadAllLines(filePath);

            if (string.Equals(Path.GetExtension(filePath), ".json", StringComparison.OrdinalIgnoreCase)) {
                InputValidators.EnsureValidJson(plainLines);
            }

            List<string> encryptedLines = new(plainLines.Length);
            foreach (string line in plainLines) {
                encryptedLines.Add(crypto.Encrypt(line, key));
            }

            if (outputPath is not null) {
                SafeFileWriter.WriteAllLines(outputPath, encryptedLines);
                Console.WriteLine($"Encrypted file written to: {outputPath}");
            }
            else {
                foreach (string line in encryptedLines) {
                    Console.WriteLine(line);
                }
            }

            return 0;
        }));

        return command;
    }
}