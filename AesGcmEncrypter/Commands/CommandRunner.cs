using System.Security.Cryptography;
using System.Text.Json;

namespace AesGcmEncrypter.Commands;

internal static class CommandRunner {
    internal static int Run(Func<int> action) {
        try {
            return action();
        }
        catch (Exception exception) when (exception is FormatException
                                          or CommandErrorException
                                          or CryptographicException
                                          or JsonException
                                          or IOException
                                          or UnauthorizedAccessException
                                          or ArgumentException
                                          or OverflowException)
        {
            string message = exception switch {
                CommandErrorException => exception.Message,
                FormatException => "The key or the encrypted content is not valid base64.",
                CryptographicException => "Could not decrypt the content. Check the key and the integrity of the data.",
                JsonException => "The JSON content is not valid.",
                UnauthorizedAccessException => "Access to the file was denied.",
                IOException => "An error occurred while reading or writing a file.",
                ArgumentException => "One of the arguments is not valid.",
                OverflowException => "The encrypted content is incomplete or not valid.",
                _ => "An unexpected error occurred."
            };

            Console.Error.WriteLine($"Error: {message} No file was created.");
            return 1;
        }
    }
}

internal sealed class CommandErrorException(string message, Exception innerException) : Exception(message, innerException);