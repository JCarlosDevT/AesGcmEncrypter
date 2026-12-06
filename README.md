# AesGcmEncrypter

A .NET 10 command-line tool that generates keys and encrypts or decrypts files and texts with **AES-256-GCM**.

## Features

- Generate a random 256-bit key encoded in base64.
- Encrypt and decrypt `.txt` and `.json` files line by line.
- Encrypt and decrypt one or more texts passed directly in the terminal.
- Write the result to a `.txt` or `.json` file with `-o`, or print it to the terminal.
- Validate inputs before running: file extension, file existence, key format and JSON content.
- Safe failures: if anything goes wrong, no output file is created and an existing file is never overwritten or left half-written.

## Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download) (see `global.json`).
- NuGet package [`System.CommandLine`](https://www.nuget.org/packages/System.CommandLine) 2.0.0, which is restored automatically.

## Build

```bash
dotnet build AesGcmEncrypter.slnx
```

Run the tool from the repository root with `dotnet run`:

```bash
dotnet run --project AesGcmEncrypter -- <command> [options]
```

You can also publish a standalone executable:

```bash
dotnet publish AesGcmEncrypter -c Release -o ./publish
./publish/AesGcmEncrypter --help
```

## Tests

Run the unit and end-to-end CLI test suites with:

```bash
dotnet test AesGcmEncrypter.slnx
```

The examples below use `AesGcmEncrypter` as the executable name. Replace it with `dotnet run --project AesGcmEncrypter --` if you have not published the tool.

## Usage

```text
AesGcmEncrypter [command] [options]

Commands:
  genkey     Generates a base64 encryption key.
  encrypt    Encrypts a .txt or .json file.
  decrypt    Decrypts an encrypted .txt or .json file.
  text       Encrypts or decrypts one or more texts passed as arguments.
```

Add `--help` to any command to see its arguments and options, for example `AesGcmEncrypter encrypt --help`.

### Common options

| Option | Description |
|---|---|
| `-k`, `--key <key>` | **Required** for `encrypt`, `decrypt` and `text`. A base64 string that decodes to exactly 32 bytes. |
| `-o`, `--output <path>` | Optional for `encrypt` and `decrypt`. The output path must end in `.txt` or `.json`. If you omit it, the result is printed to the terminal and no file is created. |

### Generate a key

```bash
AesGcmEncrypter genkey
# e.g. 3q2+7w0xN2M0ZkRtV1ZQb3JtR3l6QkJ2c0x6b1h4Z2k=
```

Store the key somewhere safe. You need the same key to decrypt your data, and data cannot be recovered without it.

### Encrypt a file

```bash
# Print the encrypted lines to the terminal
AesGcmEncrypter encrypt -k "$KEY" notes.txt

# Write the encrypted lines to a file
AesGcmEncrypter encrypt -k "$KEY" notes.txt -o notes.encrypted.txt
AesGcmEncrypter encrypt -k "$KEY" config.json -o config.encrypted.json
```

- The input file must exist and have a `.txt` or `.json` extension (case-insensitive).
- A `.json` input must contain valid JSON.
- Each line is encrypted separately, so the output has one base64 line per input line.

### Decrypt a file

```bash
# Print the decrypted content to the terminal
AesGcmEncrypter decrypt -k "$KEY" notes.encrypted.txt

# Write the decrypted content to a file
AesGcmEncrypter decrypt -k "$KEY" notes.encrypted.txt -o notes.txt
AesGcmEncrypter decrypt -k "$KEY" config.encrypted.json -o config.json
```

- The input must be an existing encrypted `.txt` or `.json` file created by `encrypt`.
- When `-o` ends in `.json`, the decrypted content must be valid JSON, otherwise nothing is written.
- If a line cannot be decrypted, the error names the line number (e.g. `Could not decrypt line 3...`).

### Encrypt and decrypt texts

```bash
AesGcmEncrypter text encrypt -k "$KEY" "hello world" "second text"
# one base64 line per text, in the same order

AesGcmEncrypter text decrypt -k "$KEY" "<base64 text 1>" "<base64 text 2>"
# hello world
# second text
```

- At least one text is required.
- Results are printed only when every text succeeds. If one fails, the error names it (e.g. `Could not decrypt text 2...`) and nothing else is printed.

### Full example

```bash
KEY=$(AesGcmEncrypter genkey)
printf 'hello\nworld\n' > plain.txt

AesGcmEncrypter encrypt -k "$KEY" plain.txt -o secret.txt
AesGcmEncrypter decrypt -k "$KEY" secret.txt
# hello
# world
```

## Error handling

| Situation | Result |
|---|---|
| Missing `-k`, invalid base64 key or a key that is not 32 bytes | Validation error, exit code `1` |
| Missing file or an extension other than `.txt`/`.json` | Validation error, exit code `1` |
| Missing texts for `text encrypt` / `text decrypt` | Parse error, exit code `1` |
| Wrong key, tampered data, invalid base64 line, invalid JSON or an IO error | `Error: <reason> No file was created.`, exit code `1` |
| Success | Exit code `0` |

Output files are written to a temporary file first and then moved to the target path. A failed run never creates a file and never corrupts an existing one.

## Encryption format

- Algorithm: AES-GCM with a 256-bit key, a random 12-byte IV (nonce) per encryption and a 16-byte authentication tag.
- Each encrypted value is `base64(IV || tag || ciphertext)`.
- Files are processed line by line, and plaintext is UTF-8 encoded.
- Because a new random IV is used every time, encrypting the same text twice gives different results.
- The authentication tag detects a wrong key or modified data, and decryption fails instead of returning corrupted output.

## Security notes

- Keep your key secret. Anyone with the key can decrypt your data.
- The key is passed as a command-line argument, so other users on the same machine may see it in the process list while the tool runs. Using a variable (`-k "$KEY"`) keeps the literal key out of your shell history.
- Decrypted output written with `-o` is stored as plain text on disk.
