using Microsoft.AspNetCore.DataProtection;

namespace SchoolManagement.Web.Services;

/// <summary>
/// The persistent ASP.NET Core Data Protection key ring (blueprint D14 Part 1): the keys behind sign-in cookies, anti-forgery
/// tokens and PTC links. <b>Off unless <c>DataProtection:KeyDirectory</c> is set</b>, so the default key store stays in use until the
/// hosting checks H-1 to H-5 are answered (blueprint §6.5). When set:
/// <list type="bullet">
/// <item>keys persist in that absolute folder, which must be outside the application and its repository (so outside wwwroot and
/// App_Data);</item>
/// <item>the application name is <c>THRYD</c> (<c>DataProtection:ApplicationName</c> may name another), so every instance shares the
/// ring. Changing it from the default (the content root path) signs everyone out once and voids open forms and issued PTC links;</item>
/// <item>new keys are protected at rest by the certificate named in <c>DataProtection:CertificateThumbprint</c> (CurrentUser or
/// LocalMachine "My" store), otherwise on Windows by DPAPI (<c>DataProtection:DpapiLocalMachine</c> true = machine scope, else the
/// account's own).</item>
/// </list>
/// Existing keys copied into the folder keep working for the account that created them.
/// </summary>
public static class DataProtectionSetup
{
    public const string Section = "DataProtection";
    public const string DefaultApplicationName = "THRYD";

    /// <summary>Configures the persistent key ring when <c>DataProtection:KeyDirectory</c> is set; returns whether it did.</summary>
    public static bool Configure(IServiceCollection services, IConfiguration configuration, string contentRoot)
    {
        var section = configuration.GetSection(Section);
        var directory = section["KeyDirectory"];
        if (string.IsNullOrWhiteSpace(directory)) return false;
        var folder = CheckDirectory(directory, contentRoot);
        var builder = services.AddDataProtection()
            .SetApplicationName(section["ApplicationName"] is { Length: > 0 } name ? name : DefaultApplicationName)
            .PersistKeysToFileSystem(new DirectoryInfo(folder));
        if (section["CertificateThumbprint"] is { Length: > 0 } thumbprint)
            builder.ProtectKeysWithCertificate(NormaliseThumbprint(thumbprint));
        else if (OperatingSystem.IsWindows())
            builder.ProtectKeysWithDpapi(protectToLocalMachine: section.GetValue<bool>("DpapiLocalMachine"));
        return true;
    }

    /// <summary>An absolute folder outside the application and its repository; otherwise refused (the application does not start).</summary>
    public static string CheckDirectory(string directory, string contentRoot)
    {
        if (!Path.IsPathFullyQualified(directory)) throw new InvalidOperationException("DataProtection:KeyDirectory must be an absolute folder.");
        var full = Path.GetFullPath(directory);
        var root = Path.GetFullPath(contentRoot);
        var repository = Directory.GetParent(root)?.Parent?.FullName ?? root;
        if (Inside(full, root) || Inside(full, repository))
            throw new InvalidOperationException("DataProtection:KeyDirectory must be outside the application and its repository (never wwwroot or App_Data).");
        return full;

        static bool Inside(string path, string parent) =>
            (Path.TrimEndingDirectorySeparator(path) + Path.DirectorySeparatorChar)
            .StartsWith(Path.TrimEndingDirectorySeparator(parent) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>A certificate thumbprint without spaces or colons, in upper case; refused unless it is 40 hexadecimal characters.</summary>
    public static string NormaliseThumbprint(string thumbprint)
    {
        var t = new string(thumbprint.Where(c => !char.IsWhiteSpace(c) && c != ':').ToArray()).ToUpperInvariant();
        if (t.Length != 40 || !t.All(Uri.IsHexDigit)) throw new InvalidOperationException("DataProtection:CertificateThumbprint must be 40 hexadecimal characters.");
        return t;
    }

    /// <summary>Where ASP.NET Core keeps keys by default for an account with a loaded profile on Windows (for the H-4 copy).</summary>
    public static string DefaultWindowsKeyDirectory() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ASP.NET", "DataProtection-Keys");
}
