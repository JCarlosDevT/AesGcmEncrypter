using System.Security.Cryptography;
using System.Text;

namespace AesGcmEncrypter.Tests;

public class AesGcmEncryptTests {
    private readonly AesGcmEncrypt crypto = new();

    [Fact]
    public void GenerateKey_ReturnsBase64Encoded32ByteKey() {
        string key = crypto.GenerateKey();

        Assert.Equal(32, Convert.FromBase64String(key).Length);
    }

    [Fact]
    public void GenerateKey_ReturnsDifferentKeys() {
        Assert.NotEqual(crypto.GenerateKey(), crypto.GenerateKey());
    }

    [Theory]
    [InlineData("")]
    [InlineData("Hello, 世界 🌍")]
    [InlineData("first line\nsecond line")]
    public void EncryptAndDecrypt_RoundTripsPlaintext(string plainText) {
        string key = crypto.GenerateKey();

        string encrypted = crypto.Encrypt(plainText, key);

        Assert.Equal(plainText, crypto.Decrypt(encrypted, key));
    }

    [Fact]
    public void Encrypt_UsesDifferentIvForEachEncryption() {
        string key = crypto.GenerateKey();

        string first = crypto.Encrypt("same text", key);
        string second = crypto.Encrypt("same text", key);

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void Encrypt_UsesIvTagAndUtf8CiphertextFormat() {
        string plainText = "héllo 🌍";
        string encrypted = crypto.Encrypt(plainText, crypto.GenerateKey());

        Assert.Equal(12 + 16 + Encoding.UTF8.GetByteCount(plainText), Convert.FromBase64String(encrypted).Length);
    }

    [Fact]
    public void Decrypt_WithWrongKey_ThrowsCryptographicException() {
        string encrypted = crypto.Encrypt("secret", crypto.GenerateKey());

        Assert.ThrowsAny<CryptographicException>(() => crypto.Decrypt(encrypted, crypto.GenerateKey()));
    }

    [Fact]
    public void Decrypt_WithTamperedCiphertext_ThrowsCryptographicException() {
        string key = crypto.GenerateKey();
        byte[] encrypted = Convert.FromBase64String(crypto.Encrypt("secret", key));
        encrypted[^1] ^= 0x01;

        Assert.ThrowsAny<CryptographicException>(() => crypto.Decrypt(Convert.ToBase64String(encrypted), key));
    }

    [Fact]
    public void Decrypt_WithInvalidBase64_ThrowsFormatException() {
        Assert.Throws<FormatException>(() => crypto.Decrypt("not-base64", crypto.GenerateKey()));
    }

    [Fact]
    public void Encrypt_WithWrongKeySize_ThrowsArgumentException() {
        string invalidKey = Convert.ToBase64String(new byte[16]);

        Assert.Throws<ArgumentException>(() => crypto.Encrypt("secret", invalidKey));
    }
}