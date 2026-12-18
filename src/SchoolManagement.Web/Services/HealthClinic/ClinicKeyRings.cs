using System.Globalization;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace SchoolManagement.Web.Services.HealthClinic;

// ============================================================================ choosing the key ring

/// <summary>
/// Which clinic key ring the application uses (blueprint D14 Part 2):
/// <list type="number">
/// <item>On a synthetic database (<see cref="HealthClinicOptions.SyntheticDataOnly"/>): the development key, even when the
/// production key ring is configured (synthetic records never use production keys).</item>
/// <item>Real data approved and <c>HealthClinic:KeyRing</c> configured with keys on disk: the production key ring
/// (certificate-wrapped keys), checked at startup.</item>
/// <item>Otherwise (records locked): no key at all. Every encryption or decryption fails and no key file is read or created, so
/// the development key can never touch a real database. That includes real data approved on a server with no production key
/// (<see cref="HealthClinicOptions.ProductionKeysMissing"/>): no certificate is loaded and records stay locked.</item>
/// </list>
/// </summary>
public static class ClinicKeyRings
{
    public static IClinicKeyRing Create(IServiceProvider services)
    {
        var options = services.GetRequiredService<IOptions<HealthClinicOptions>>();
        var env = services.GetRequiredService<IWebHostEnvironment>();
        // A synthetic database never touches the production keys, and the production keys load only once real data is approved:
        // locked (not approved, not synthetic) means no key at all, even when the key ring is configured.
        if (options.Value.SyntheticDataOnly) return new DevelopmentClinicKeyRing(options, env);
        if (options.Value.RealDataApproved && !options.Value.ProductionKeysMissing && options.Value.KeyRing.IsConfigured)
            return ProductionClinicKeyRing.FromOptions(options.Value.KeyRing, env.ContentRootPath);
        return new UnavailableClinicKeyRing();
    }
}

/// <summary>
/// Sets <see cref="HealthClinicOptions.ProductionKeysMissing"/> from what is on disk, whenever the options are built: real data is
/// approved, the database is not synthetic, and this server certainly has no production key
/// (<see cref="ProductionClinicKeyRing.KeysAbsent"/>). Only lists file names: no certificate, password or key is read.
/// </summary>
public sealed class ClinicKeyRingPresence(IWebHostEnvironment env) : IPostConfigureOptions<HealthClinicOptions>
{
    public void PostConfigure(string? name, HealthClinicOptions options) =>
        options.ProductionKeysMissing = options.RealDataApproved && !options.SyntheticDataOnly
                                        && ProductionClinicKeyRing.KeysAbsent(options.KeyRing, env.ContentRootPath);
}

/// <summary>
/// No clinic key: clinical records are locked on this database (real medical data not approved, database not synthetic). Every
/// use fails with a generic <see cref="ClinicCryptoException"/>; nothing is read or created on disk.
/// </summary>
public sealed class UnavailableClinicKeyRing : IClinicKeyRing
{
    public const string Message = "Clinical records are locked on this server: no Health & Clinic encryption key is available.";

    public bool IsDevelopmentKey => false;
    public ClinicKey Current() => throw new ClinicCryptoException(Message);
    public ClinicKey? Find(int version) => throw new ClinicCryptoException(Message);
}

// ============================================================================ production key ring

/// <summary>
/// The production clinic key ring: versioned AES-256 data keys, each stored <b>wrapped</b> (RSA-OAEP-SHA256) by a certificate's
/// public key in its own file (<c>clinic-key-v{N}.json</c>) in a folder outside the application, its repository, wwwroot and
/// App_Data. Keys are unwrapped in memory with the certificate's private key; raw key material is never written anywhere. The
/// highest version encrypts; every version kept decrypts. A key check value (HMAC-SHA256 of a fixed label under the key) detects a
/// wrong certificate or a damaged file. Files are created only by the <c>clinic-keyring</c> command, never by the application.
/// <para>Not reviewed yet: the independent cryptographic review (O18, gate G14) covers this class and its procedures.</para>
/// </summary>
public sealed class ProductionClinicKeyRing : IClinicKeyRing
{
    public const string Format = "THRYD-HC-KEY/1";
    public const string Algorithm = "RSA-OAEP-SHA256/AES-256";
    public const int MinimumRsaBits = 3072;
    private const string FilePrefix = "clinic-key-v";
    private const string FileSuffix = ".json";

    private readonly string _directory;
    private readonly Func<X509Certificate2?> _certificate;
    private readonly Lock _gate = new();
    private Dictionary<int, ClinicKey>? _keys;

    public ProductionClinicKeyRing(string directory, string contentRoot, Func<X509Certificate2?> certificate, bool allowInsideApplicationData = false)
    {
        _directory = CheckDirectory(directory, contentRoot, allowInsideApplicationData);
        _certificate = certificate;
    }

    public static ProductionClinicKeyRing FromOptions(ClinicKeyRingOptions o, string contentRoot)
    {
        if (string.IsNullOrWhiteSpace(o.Directory) || string.IsNullOrWhiteSpace(o.CertificateThumbprint))
            throw new InvalidOperationException("HealthClinic:KeyRing needs both Directory and CertificateThumbprint.");
        var thumbprint = NormaliseThumbprint(o.CertificateThumbprint);
        if (!string.IsNullOrWhiteSpace(o.CertificateFile))
        {
            // Shared hosting: the certificate comes from a .pfx file (same location rule as the key folder), pinned by thumbprint.
            var file = CheckLocation(o.CertificateFile, contentRoot, o.AllowInsideApplicationData, "HealthClinic:KeyRing:CertificateFile");
            var password = o.CertificatePassword;
            return new ProductionClinicKeyRing(o.Directory, contentRoot, () => LoadCertificateFile(file, password, thumbprint), o.AllowInsideApplicationData);
        }
        var location = StoreLocationOf(o.CertificateStore);
        return new ProductionClinicKeyRing(o.Directory, contentRoot, () => FindCertificate(thumbprint, location), o.AllowInsideApplicationData);
    }

    public bool IsDevelopmentKey => false;
    public string Directory => _directory;

    public ClinicKey Current()
    {
        var keys = Load();
        return keys[keys.Keys.Max()];
    }

    public ClinicKey? Find(int version) => Load().GetValueOrDefault(version);

    /// <summary>Loads and verifies every key now (startup check). Throws a generic error if any key cannot be unwrapped.</summary>
    public IReadOnlyList<int> Verify() => [.. Load().Keys.Order()];

    /// <summary>
    /// True only when this server certainly has no production key: <c>HealthClinic:KeyRing</c> is not configured, or its folder (at
    /// a permitted location) does not exist or holds no <c>clinic-key-v*.json</c>. Lists file names only. Half a configuration, a
    /// refused location or a folder that cannot be listed is NOT absent: the key ring is then built and checked at startup as before,
    /// and the application refuses to start with the reason.
    /// </summary>
    public static bool KeysAbsent(ClinicKeyRingOptions o, string contentRoot)
    {
        if (!o.IsConfigured) return true;
        if (string.IsNullOrWhiteSpace(o.Directory) || string.IsNullOrWhiteSpace(o.CertificateThumbprint)) return false;
        try
        {
            var directory = CheckDirectory(o.Directory, contentRoot, o.AllowInsideApplicationData);
            return !System.IO.Directory.Exists(directory)
                   || !System.IO.Directory.EnumerateFiles(directory, FilePrefix + "*" + FileSuffix).Any(f => VersionOfPath(f) > 0);
        }
        catch (Exception e) when (e is InvalidOperationException or IOException or UnauthorizedAccessException or ArgumentException
                                       or NotSupportedException or System.Security.SecurityException)
        {
            return false;
        }
    }

    /// <summary>The versions on disk, without unwrapping anything.</summary>
    public IReadOnlyList<int> VersionsOnDisk() =>
        System.IO.Directory.Exists(_directory)
            ? [.. System.IO.Directory.EnumerateFiles(_directory, FilePrefix + "*" + FileSuffix).Select(VersionOfPath).Where(v => v > 0).Order()]
            : [];

    /// <summary>
    /// Creates the next key version (1 for a new ring), wrapped by the certificate's public key, in a new file (never overwrites).
    /// Used only by the <c>clinic-keyring</c> command. Returns the new version.
    /// </summary>
    public int AddVersion(DateTime utcNow)
    {
        using var certificate = _certificate() ?? throw new ClinicCryptoException("The key-ring certificate was not found.");
        using var rsa = certificate.GetRSAPublicKey() ?? throw new ClinicCryptoException("The key-ring certificate has no RSA key.");
        if (rsa.KeySize < MinimumRsaBits) throw new ClinicCryptoException($"The key-ring certificate's RSA key must be at least {MinimumRsaBits} bits.");
        if (!certificate.HasPrivateKey) throw new ClinicCryptoException("The key-ring certificate's private key is not available to this account.");
        var existing = VersionsOnDisk();
        if (existing.Count > 0) Load();                               // never add to a ring this certificate cannot read
        var version = existing.Count == 0 ? 1 : existing[^1] + 1;
        var material = RandomNumberGenerator.GetBytes(ClinicKey.SizeBytes);
        try
        {
            var file = new KeyFile
            {
                Format = Format, Version = version, CreatedAtUtc = utcNow.ToString("O", CultureInfo.InvariantCulture),
                CertificateThumbprint = certificate.Thumbprint, Algorithm = Algorithm,
                WrappedKey = Convert.ToBase64String(rsa.Encrypt(material, RSAEncryptionPadding.OaepSHA256)),
                KeyCheck = Convert.ToBase64String(KeyCheck(material, version)),
            };
            System.IO.Directory.CreateDirectory(_directory);
            using (var stream = new FileStream(PathOf(version), FileMode.CreateNew, FileAccess.Write, FileShare.None))
                JsonSerializer.Serialize(stream, file, JsonOptions);
            lock (_gate) _keys = null;                                // reload with the new version next time
            return version;
        }
        finally { CryptographicOperations.ZeroMemory(material); }
    }

    private Dictionary<int, ClinicKey> Load()
    {
        lock (_gate)
        {
            if (_keys is not null) return _keys;
            var versions = VersionsOnDisk();
            if (versions.Count == 0) throw new ClinicCryptoException("The production key ring has no key yet.");
            using var certificate = _certificate() ?? throw new ClinicCryptoException("The key-ring certificate was not found.");
            using var rsa = certificate.GetRSAPrivateKey() ?? throw new ClinicCryptoException("The key-ring certificate's private key is not available to this account.");
            var keys = new Dictionary<int, ClinicKey>();
            foreach (var version in versions)
            {
                KeyFile? file;
                try { file = JsonSerializer.Deserialize<KeyFile>(File.ReadAllText(PathOf(version)), JsonOptions); }
                catch (JsonException) { throw new ClinicCryptoException(); }
                if (file is null || file.Format != Format || file.Version != version || file.Algorithm != Algorithm) throw new ClinicCryptoException();
                if (!string.Equals(file.CertificateThumbprint, certificate.Thumbprint, StringComparison.OrdinalIgnoreCase))
                    throw new ClinicCryptoException($"Key version {version} is wrapped by another certificate.");
                byte[] material;
                try { material = rsa.Decrypt(Convert.FromBase64String(file.WrappedKey ?? ""), RSAEncryptionPadding.OaepSHA256); }
                catch (Exception e) when (e is CryptographicException or FormatException) { throw new ClinicCryptoException(); }
                byte[] check;
                try { check = Convert.FromBase64String(file.KeyCheck ?? ""); }
                catch (FormatException) { check = []; }
                if (material.Length != ClinicKey.SizeBytes || !CryptographicOperations.FixedTimeEquals(KeyCheck(material, version), check))
                {
                    CryptographicOperations.ZeroMemory(material);
                    throw new ClinicCryptoException();
                }
                keys[version] = new ClinicKey(version, material);
            }
            return _keys = keys;
        }
    }

    private static byte[] KeyCheck(byte[] material, int version) =>
        HMACSHA256.HashData(material, Encoding.UTF8.GetBytes("THRYD-HC-KEY-CHECK|v" + version.ToString(CultureInfo.InvariantCulture)));

    private string PathOf(int version) => Path.Combine(_directory, FilePrefix + version.ToString(CultureInfo.InvariantCulture) + FileSuffix);

    private static int VersionOfPath(string path)
    {
        var name = Path.GetFileName(path);
        var digits = name[FilePrefix.Length..^FileSuffix.Length];
        return digits.Length is > 0 and < 10 && digits.All(char.IsAsciiDigit) && int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var v) ? v : 0;
    }

    /// <summary>
    /// An absolute folder outside the application, its repository, wwwroot and App_Data; otherwise refused. With
    /// <paramref name="allowInsideApplicationData"/> (HealthClinic:KeyRing:AllowInsideApplicationData, for hosts where the
    /// application folder is the only writable place) a folder strictly inside the application's App_Data is accepted too.
    /// </summary>
    public static string CheckDirectory(string directory, string contentRoot, bool allowInsideApplicationData = false) =>
        CheckLocation(directory, contentRoot, allowInsideApplicationData, "HealthClinic:KeyRing:Directory");

    private static string CheckLocation(string path, string contentRoot, bool allowInsideApplicationData, string setting)
    {
        var root = Path.GetFullPath(contentRoot);
        // With the opt-in, a relative path (e.g. App_Data/clinic-keyring) is read from the application folder: a shared host's
        // absolute site path is often not known. It must still end up strictly inside App_Data (checked below).
        if (allowInsideApplicationData && !string.IsNullOrWhiteSpace(path) && !Path.IsPathRooted(path)) path = Path.Combine(root, path);
        if (string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path))
            throw new InvalidOperationException($"{setting} must be an absolute path.");
        var full = Path.GetFullPath(path);
        if (allowInsideApplicationData)
        {
            var appData = Path.Combine(root, "App_Data");
            if (IsInside(full, appData) && !string.Equals(Path.TrimEndingDirectorySeparator(full), appData, StringComparison.OrdinalIgnoreCase))
                return full;                                       // never served, never committed, never packaged
        }
        var repository = System.IO.Directory.GetParent(root)?.Parent?.FullName ?? root;
        if (IsInside(full, root) || IsInside(full, repository))
            throw new InvalidOperationException(allowInsideApplicationData
                ? $"{setting} must be inside the application's App_Data folder, or outside the application and its repository."
                : $"{setting} must be outside the application and its repository.");
        return full;
    }

    /// <summary>The certificate from a .pfx file, private key in memory only; refused unless it has the configured thumbprint.</summary>
    private static X509Certificate2 LoadCertificateFile(string path, string? password, string thumbprint)
    {
        if (!File.Exists(path)) throw new ClinicCryptoException("The key-ring certificate file was not found.");
        X509Certificate2 certificate;
        try { certificate = X509CertificateLoader.LoadPkcs12FromFile(path, password, X509KeyStorageFlags.EphemeralKeySet); }
        catch (CryptographicException) { throw new ClinicCryptoException("The key-ring certificate file could not be opened (wrong password or damaged file)."); }
        if (!string.Equals(certificate.Thumbprint, thumbprint, StringComparison.OrdinalIgnoreCase))
        {
            certificate.Dispose();
            throw new ClinicCryptoException("The key-ring certificate file does not have the configured CertificateThumbprint.");
        }
        return certificate;
    }

    public static string NormaliseThumbprint(string thumbprint)
    {
        var t = new string(thumbprint.Where(c => !char.IsWhiteSpace(c) && c != ':').ToArray()).ToUpperInvariant();
        if (t.Length != 40 || !t.All(Uri.IsHexDigit)) throw new InvalidOperationException("HealthClinic:KeyRing:CertificateThumbprint must be 40 hexadecimal characters.");
        return t;
    }

    public static StoreLocation StoreLocationOf(string? store) => store?.Trim() switch
    {
        null or "" or "CurrentUser" => StoreLocation.CurrentUser,
        "LocalMachine" => StoreLocation.LocalMachine,
        _ => throw new InvalidOperationException("HealthClinic:KeyRing:CertificateStore must be CurrentUser or LocalMachine."),
    };

    private static X509Certificate2? FindCertificate(string thumbprint, StoreLocation location)
    {
        using var store = new X509Store(StoreName.My, location);
        store.Open(OpenFlags.ReadOnly | OpenFlags.OpenExistingOnly);
        var found = store.Certificates.Find(X509FindType.FindByThumbprint, thumbprint, validOnly: false);
        // The store's own collection: dispose every certificate except the one returned.
        X509Certificate2? result = null;
        foreach (var c in found)
            if (result is null) result = c; else c.Dispose();
        return result;
    }

    private static bool IsInside(string path, string root)
    {
        var p = Path.TrimEndingDirectorySeparator(path) + Path.DirectorySeparatorChar;
        var r = Path.TrimEndingDirectorySeparator(root) + Path.DirectorySeparatorChar;
        return p.StartsWith(r, StringComparison.OrdinalIgnoreCase);
    }

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private sealed class KeyFile
    {
        public string? Format { get; set; }
        public int Version { get; set; }
        public string? CreatedAtUtc { get; set; }
        public string? CertificateThumbprint { get; set; }
        public string? Algorithm { get; set; }
        public string? WrappedKey { get; set; }
        public string? KeyCheck { get; set; }
    }
}

// ============================================================================ the clinic-keyring command

/// <summary>
/// "clinic-keyring status|init|rotate": manages the production clinic key ring configured in <c>HealthClinic:KeyRing</c>
/// (appsettings or environment variables). <c>status</c> lists the versions and checks that each one unwraps (prints no key
/// material); <c>init</c> creates version 1 in an empty folder; <c>rotate</c> adds the next version (older versions keep
/// decrypting; re-encrypting old values is a separate, not yet built job). Never touches the database.
/// </summary>
public static class ClinicKeyRingCommand
{
    public const string Name = "clinic-keyring";

    public static int Run(IConfiguration configuration, string contentRoot, string[] args, TextWriter output)
    {
        var action = args.Length > 1 ? args[1] : "status";
        var options = configuration.GetSection(HealthClinicOptions.Section).Get<HealthClinicOptions>() ?? new HealthClinicOptions();
        if (!options.KeyRing.IsConfigured)
        {
            output.WriteLine("HealthClinic:KeyRing is not configured (Directory and CertificateThumbprint). Nothing to do.");
            return 2;
        }
        try
        {
            var ring = ProductionClinicKeyRing.FromOptions(options.KeyRing, contentRoot);
            output.WriteLine($"Key folder: {ring.Directory}");
            switch (action)
            {
                case "status":
                    var onDisk = ring.VersionsOnDisk();
                    output.WriteLine(onDisk.Count == 0 ? "No key yet (run 'clinic-keyring init')." : $"Versions on disk: {string.Join(", ", onDisk)}");
                    if (onDisk.Count > 0) output.WriteLine($"All versions unwrap and pass their key check: {string.Join(", ", ring.Verify())}; current v{ring.Current().Version}.");
                    return 0;
                case "init":
                    if (ring.VersionsOnDisk().Count > 0) { output.WriteLine("Refused: the key ring already has keys. Use 'rotate' to add a version."); return 3; }
                    output.WriteLine($"Created key version {ring.AddVersion(DateTime.UtcNow)}. Back up the key folder and the certificate (with its private key) now, separately from the database.");
                    return 0;
                case "rotate":
                    if (ring.VersionsOnDisk().Count == 0) { output.WriteLine("Refused: no key yet. Use 'init' first."); return 3; }
                    output.WriteLine($"Created key version {ring.AddVersion(DateTime.UtcNow)}; it encrypts from the next start. Older versions keep decrypting. Back up the key folder now.");
                    return 0;
                default:
                    output.WriteLine("Usage: clinic-keyring status|init|rotate");
                    return 1;
            }
        }
        catch (Exception e) when (e is ClinicCryptoException or InvalidOperationException or CryptographicException or IOException or UnauthorizedAccessException)
        {
            output.WriteLine("Refused: " + e.Message);
            return 4;
        }
    }
}
