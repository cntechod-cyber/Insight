using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

const string generateKeyPairCommand = "generate-keypair";
const string signCommand = "sign";

if (args.Length == 0)
{
    WriteUsage();
    return 1;
}

string command = args[0].Trim().ToLowerInvariant();
Dictionary<string, string> options = ParseOptions(args.Skip(1).ToArray());

try
{
    switch (command)
    {
        case generateKeyPairCommand:
            GenerateKeyPair(options);
            return 0;
        case signCommand:
            SignLicenseCertificate(options);
            return 0;
        default:
            Console.Error.WriteLine($"未知命令: {command}");
            WriteUsage();
            return 1;
    }
}
catch (Exception ex)
{
    Console.Error.WriteLine(ex.Message);
    return 1;
}

static void GenerateKeyPair(IReadOnlyDictionary<string, string> options)
{
    string privateKeyOut = GetRequiredOption(options, "private-key-out");
    string publicKeyOut = GetRequiredOption(options, "public-key-out");
    int keySize = GetIntOption(options, "key-size") ?? 2048;
    if (keySize < 2048)
    {
        throw new InvalidOperationException("key-size 不能小于 2048。");
    }

    using RSA rsa = RSA.Create(keySize);
    WriteTextFile(privateKeyOut, rsa.ExportPkcs8PrivateKeyPem());
    WriteTextFile(publicKeyOut, rsa.ExportRSAPublicKeyPem());

    Console.WriteLine(JsonSerializer.Serialize(new
    {
        privateKeyPath = Path.GetFullPath(privateKeyOut),
        publicKeyPath = Path.GetFullPath(publicKeyOut),
        keySize
    }, CreateJsonOptions()));
}

static void SignLicenseCertificate(IReadOnlyDictionary<string, string> options)
{
    string privateKeyPath = GetRequiredOption(options, "private-key");
    string licenseKey = GetRequiredOption(options, "license-key");
    DateTime expiresAtUtc = GetDateTimeOption(options, "expires-at")
        ?? throw new InvalidOperationException("expires-at 必须是有效的 UTC 时间，例如 2026-12-31T00:00:00Z。");
    string output = options.TryGetValue("output", out string? outputPath) ? outputPath : "signed-license.json";

    string privateKeyPem = File.ReadAllText(privateKeyPath, Encoding.UTF8);
    using RSA rsa = RSA.Create();
    rsa.ImportFromPem(privateKeyPem);

    var payloadObject = new
    {
        licenseKey,
        expiresAtUtc,
        modules = GetOptionalOption(options, "modules"),
        features = GetOptionalOption(options, "features"),
        maxNodes = GetIntOption(options, "max-nodes"),
        maxDailyRequests = GetIntOption(options, "max-daily-requests"),
        maxConcurrentSessions = GetIntOption(options, "max-concurrent-sessions")
    };
    string certificatePayload = JsonSerializer.Serialize(payloadObject, CreateJsonOptions());
    byte[] signatureBytes = rsa.SignData(
        Encoding.UTF8.GetBytes(certificatePayload),
        HashAlgorithmName.SHA256,
        RSASignaturePadding.Pkcs1);
    string certificateSignature = Convert.ToBase64String(signatureBytes);
    string outputJson = JsonSerializer.Serialize(new
    {
        certificatePayload,
        certificateSignature
    }, CreateJsonOptions());

    WriteTextFile(output, outputJson);
    Console.WriteLine(outputJson);
}

static Dictionary<string, string> ParseOptions(string[] args)
{
    Dictionary<string, string> result = new(StringComparer.OrdinalIgnoreCase);
    for (int index = 0; index < args.Length; index++)
    {
        string arg = args[index];
        if (!arg.StartsWith("--", StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"无效参数: {arg}");
        }

        string key = arg[2..];
        if (index + 1 >= args.Length || args[index + 1].StartsWith("--", StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"参数 {arg} 缺少值。");
        }

        result[key] = args[index + 1];
        index++;
    }

    return result;
}

static string GetRequiredOption(IReadOnlyDictionary<string, string> options, string key)
{
    if (!options.TryGetValue(key, out string? value) || string.IsNullOrWhiteSpace(value))
    {
        throw new InvalidOperationException($"缺少必需参数 --{key}。");
    }

    return value.Trim();
}

static string? GetOptionalOption(IReadOnlyDictionary<string, string> options, string key)
{
    if (!options.TryGetValue(key, out string? value) || string.IsNullOrWhiteSpace(value))
    {
        return null;
    }

    return value.Trim();
}

static int? GetIntOption(IReadOnlyDictionary<string, string> options, string key)
{
    if (!options.TryGetValue(key, out string? value) || string.IsNullOrWhiteSpace(value))
    {
        return null;
    }

    if (!int.TryParse(value, out int result))
    {
        throw new InvalidOperationException($"参数 --{key} 必须是整数。");
    }

    return result;
}

static DateTime? GetDateTimeOption(IReadOnlyDictionary<string, string> options, string key)
{
    if (!options.TryGetValue(key, out string? value) || string.IsNullOrWhiteSpace(value))
    {
        return null;
    }

    if (!DateTime.TryParse(value, null, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out DateTime result))
    {
        throw new InvalidOperationException($"参数 --{key} 必须是有效时间。");
    }

    return result.ToUniversalTime();
}

static JsonSerializerOptions CreateJsonOptions()
{
    return new JsonSerializerOptions
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = true
    };
}

static void WriteTextFile(string path, string content)
{
    string fullPath = Path.GetFullPath(path);
    string? directory = Path.GetDirectoryName(fullPath);
    if (!string.IsNullOrWhiteSpace(directory))
    {
        Directory.CreateDirectory(directory);
    }

    File.WriteAllText(fullPath, content, new UTF8Encoding(false));
}

static void WriteUsage()
{
    Console.WriteLine("用法:");
    Console.WriteLine("  generate-keypair --private-key-out <path> --public-key-out <path> [--key-size 2048]");
    Console.WriteLine("  sign --private-key <path> --license-key <value> --expires-at <utc> [--modules <csv>] [--features <csv>] [--max-nodes <n>] [--max-daily-requests <n>] [--max-concurrent-sessions <n>] [--output <path>]");
}
