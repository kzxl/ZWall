using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ZWall.Services;

/// <summary>Encrypts secrets with Windows DPAPI so only the current Windows user can read them back.</summary>
public static class SecretProtector
{
    internal const string Prefix = "dpapi:";

    public static string Protect(string? value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;

        var cipher = ProtectedData.Protect(Encoding.UTF8.GetBytes(value), null, DataProtectionScope.CurrentUser);
        return Prefix + Convert.ToBase64String(cipher);
    }

    /// <summary>Decrypts a stored secret; values without the prefix are legacy plain text and pass through.</summary>
    public static string Unprotect(string? stored)
    {
        if (string.IsNullOrEmpty(stored)) return string.Empty;
        if (!stored.StartsWith(Prefix, StringComparison.Ordinal)) return stored;

        try
        {
            var plain = ProtectedData.Unprotect(Convert.FromBase64String(stored[Prefix.Length..]), null, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(plain);
        }
        catch (Exception ex) when (ex is CryptographicException or FormatException)
        {
            // Settings copied from another user or machine cannot be decrypted; the user must re-enter the key.
            Debug.WriteLine($"[SecretProtector] Could not decrypt a stored secret: {ex.Message}");
            return string.Empty;
        }
    }
}

/// <summary>Stores a string property DPAPI-encrypted in JSON.</summary>
public sealed class ProtectedStringConverter : JsonConverter<string>
{
    public override string Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        SecretProtector.Unprotect(reader.GetString());

    public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options) =>
        writer.WriteStringValue(SecretProtector.Protect(value));
}
