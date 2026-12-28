using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using LicenseGenerator.Models;
using Newtonsoft.Json;

namespace LicenseGenerator.Services;

public sealed class LicenseGeneratorService
{
    private const string EncryptionSecret = "ReportTool.Enterprise.LocalLicense.2026";
    private static readonly byte[] Key = SHA256.HashData(Encoding.UTF8.GetBytes(EncryptionSecret));

    public string GenerateLicense(string machineCode, DateTime expireDate, string customer, IEnumerable<string> features)
    {
        var normalizedMachineCode = NormalizeMachineCode(machineCode);
        var selectedFeatures = features
            .Where(feature => !string.IsNullOrWhiteSpace(feature))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        Validate(normalizedMachineCode, expireDate, customer, selectedFeatures);

        var localOffset = DateTimeOffset.Now.Offset;
        var expiresAt = new DateTimeOffset(expireDate.Date.AddDays(1).AddTicks(-1), localOffset);
        var model = new LicenseModel
        {
            MachineCode = normalizedMachineCode,
            ExpireDate = expiresAt,
            Customer = customer.Trim(),
            Features = selectedFeatures,
            LicenseNo = $"RTL-{DateTimeOffset.Now:yyyyMMddHHmmss}"
        };

        var json = JsonConvert.SerializeObject(model, Formatting.None);
        return EncryptString(json);
    }

    public string NormalizeMachineCode(string machineCode)
    {
        if (string.IsNullOrWhiteSpace(machineCode))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(machineCode.Length);
        foreach (var character in machineCode)
        {
            if (char.IsLetterOrDigit(character))
            {
                builder.Append(char.ToUpperInvariant(character));
            }
        }

        return builder.ToString();
    }

    public LicenseModel DecryptForVerification(string license)
    {
        var json = DecryptString(license);
        return JsonConvert.DeserializeObject<LicenseModel>(json)
            ?? throw new InvalidDataException("授权码内容无法解析。");
    }

    private static void Validate(string machineCode, DateTime expireDate, string customer, IReadOnlyCollection<string> features)
    {
        if (string.IsNullOrWhiteSpace(machineCode))
        {
            throw new InvalidOperationException("请输入机器码。");
        }

        if (machineCode.Length < 16)
        {
            throw new InvalidOperationException("机器码长度异常，请确认来自 ReportTool 授权页面。");
        }

        if (expireDate.Date < DateTime.Today)
        {
            throw new InvalidOperationException("到期时间不能早于今天。");
        }

        if (string.IsNullOrWhiteSpace(customer))
        {
            throw new InvalidOperationException("请输入客户名称。");
        }

        if (features.Count == 0)
        {
            throw new InvalidOperationException("请至少选择一个功能权限。");
        }
    }

    private static string EncryptString(string plainText)
    {
        if (plainText is null)
        {
            throw new ArgumentNullException(nameof(plainText));
        }

        using var aes = Aes.Create();
        aes.Key = Key;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;
        aes.GenerateIV();

        using var encryptor = aes.CreateEncryptor();
        var plainBytes = Encoding.UTF8.GetBytes(plainText);
        var cipherBytes = encryptor.TransformFinalBlock(plainBytes, 0, plainBytes.Length);

        var payload = new byte[aes.IV.Length + cipherBytes.Length];
        Buffer.BlockCopy(aes.IV, 0, payload, 0, aes.IV.Length);
        Buffer.BlockCopy(cipherBytes, 0, payload, aes.IV.Length, cipherBytes.Length);

        return Convert.ToBase64String(payload);
    }

    private static string DecryptString(string encryptedText)
    {
        if (string.IsNullOrWhiteSpace(encryptedText))
        {
            throw new ArgumentException("授权码不能为空。", nameof(encryptedText));
        }

        var payload = Convert.FromBase64String(
            encryptedText.Replace("\r", string.Empty).Replace("\n", string.Empty).Replace(" ", string.Empty).Trim());
        if (payload.Length <= 16)
        {
            throw new InvalidDataException("授权码载荷无效。");
        }

        var iv = new byte[16];
        var cipherBytes = new byte[payload.Length - iv.Length];
        Buffer.BlockCopy(payload, 0, iv, 0, iv.Length);
        Buffer.BlockCopy(payload, iv.Length, cipherBytes, 0, cipherBytes.Length);

        using var aes = Aes.Create();
        aes.Key = Key;
        aes.IV = iv;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;

        using var decryptor = aes.CreateDecryptor();
        var plainBytes = decryptor.TransformFinalBlock(cipherBytes, 0, cipherBytes.Length);
        return Encoding.UTF8.GetString(plainBytes);
    }
}
