using System.IO;
using System.Security.Cryptography;
using System.Text;
using AIInterviewCopilot.Application.Interfaces;

namespace AIInterviewCopilot.Infrastructure.Security;

public class DpapiSecureStorageService : ISecureStorageService
{
    private readonly string _storageDirectory;
    private readonly object _lock = new();

    public DpapiSecureStorageService(string? customDirectory = null)
    {
        _storageDirectory = customDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AIInterviewCopilot",
            "Vault");

        if (!Directory.Exists(_storageDirectory))
        {
            Directory.CreateDirectory(_storageDirectory);
        }
    }

    public void SaveSecret(string key, string secret)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(secret);

        lock (_lock)
        {
            var plainBytes = Encoding.UTF8.GetBytes(secret);
            var entropy = Encoding.UTF8.GetBytes(key.PadRight(16).Substring(0, 16));
            var cipherBytes = ProtectedData.Protect(plainBytes, entropy, DataProtectionScope.CurrentUser);

            var safeKey = GetSafeFileName(key);
            var filePath = Path.Combine(_storageDirectory, $"{safeKey}.dat");
            File.WriteAllBytes(filePath, cipherBytes);
        }
    }

    public string? GetSecret(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        lock (_lock)
        {
            var safeKey = GetSafeFileName(key);
            var filePath = Path.Combine(_storageDirectory, $"{safeKey}.dat");
            if (!File.Exists(filePath))
            {
                return null;
            }

            try
            {
                var cipherBytes = File.ReadAllBytes(filePath);
                var entropy = Encoding.UTF8.GetBytes(key.PadRight(16).Substring(0, 16));
                var plainBytes = ProtectedData.Unprotect(cipherBytes, entropy, DataProtectionScope.CurrentUser);
                return Encoding.UTF8.GetString(plainBytes);
            }
            catch (CryptographicException)
            {
                return null;
            }
        }
    }

    public void DeleteSecret(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        lock (_lock)
        {
            var safeKey = GetSafeFileName(key);
            var filePath = Path.Combine(_storageDirectory, $"{safeKey}.dat");
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }
        }
    }

    public bool HasSecret(string key)
    {
        var safeKey = GetSafeFileName(key);
        var filePath = Path.Combine(_storageDirectory, $"{safeKey}.dat");
        return File.Exists(filePath);
    }

    private static string GetSafeFileName(string key)
    {
        foreach (char c in Path.GetInvalidFileNameChars())
        {
            key = key.Replace(c, '_');
        }
        return key;
    }
}
