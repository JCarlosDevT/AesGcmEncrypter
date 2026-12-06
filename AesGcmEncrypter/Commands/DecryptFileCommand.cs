using System.CommandLine;
using System.Security.Cryptography;
using AesGcmEncrypter.IO;
using AesGcmEncrypter.Interfaces;
using AesGcmEncrypter.Validation;

namespace AesGcmEncrypter.Commands;

internal static class DecryptFileCommand {
    internal static Command Create(IAesGcmEncrypt crypto) {
        Argument<string> fileArgument = new("file") {
            Description = "The encrypted .txt or .json file to decrypt."
        };
        fileArgument.Validators.Add(InputValidators.PlainFileExtension);

        Option<string> keyOption = CommonOptions.CreateKeyOption();
        Option<string> outputOption = CommonOptions.CreateOutputOption();
        Command command = new("decrypt", "Decrypts an encrypted .txt or .json file.");
        command.Arguments.Add(fileArgument);
        command.Options.Add(keyOption);
        command.Options.Add(outputOption);
        command.SetAction(parseResult => CommandRunner.Run(() => {
            string filePath = parseResult.GetValue(fileArgument)!;
            string key = parseResult.GetValue(keyOption)!;
            string? outputPath = parseResult.GetValue(outputOption);
            string[] encryptedLines = File.ReadAllLines(filePath);
            int lineCount = encryptedLines.Length;
            while (lineCount > 0 && string.IsNullOrWhiteSpace(encryptedLines[lineCount - 1])) {
                lineCount--;
            }

            List<string> decryptedLines = new(lineCount);
            for (int index = 0; index < lineCount; index++) {
                try {
                    decryptedLines.Add(crypto.Decrypt(encryptedLines[index], key));
                }
                catch (Exception exception) when (exception is FormatException or CryptographicException or ArgumentException or OverflowException) {
                    throw new CommandErrorException($"Could not decrypt line {index + 1}. Check the key and the integrity of the file.", exception);
                }
            }

            if (outputPath is not null) {
                if (string.Equals(Path.GetExtension(outputPath), ".json", StringComparison.OrdinalIgnoreCase)) {
                    InputValidators.EnsureValidJson(decryptedLines);
                }

                SafeFileWriter.WriteAllLines(outputPath, decryptedLines);
                Console.WriteLine($"Decrypted file written to: {outputPath}");
            }
            else {
                foreach (string line in decryptedLines) {
                    Console.WriteLine(line);
                }
            }

            return 0;
        }));

        return command;
    }
}