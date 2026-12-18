using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.HealthClinic;
using SchoolManagement.Web.Services.StudentAffairs;

namespace SchoolManagement.Tests;

/// <summary>
/// Health &amp; Clinic Phase 1a without a database: development-only encryption (D14 part 2: AES-256-GCM values and chunked
/// files, key versions, tampering, safe failure, no leakage), the development key's location and its refusal with real data,
/// the consent scope codes (O4) and the purpose ownership map (D2). In-memory keys only; synthetic text only.
/// </summary>
public sealed class HealthClinicCryptoTests
{
    private static readonly ClinicFieldContext Place = new("HealthConditions", "ClinicalDetail", "42");
    private const string Secret = "Synthetic: peanut allergy, carries an auto-injector";

    // ------------------------------------------------------------------ field values

    [Fact]
    public void A_value_round_trips_with_the_versioned_format_and_a_fresh_nonce_each_time()
    {
        var cipher = new ClinicFieldCipher(InMemoryClinicKeyRing.Random());
        var a = cipher.Encrypt(Secret, Place);
        var b = cipher.Encrypt(Secret, Place);
        Assert.StartsWith("v1:", a);
        Assert.NotEqual(a, b);                                                              // a new random nonce every time
        var bytes = Convert.FromBase64String(a[3..]);
        Assert.Equal(12 + Encoding.UTF8.GetByteCount(Secret) + 16, bytes.Length);           // 96-bit nonce, ciphertext, 128-bit tag
        Assert.NotEqual(Convert.FromBase64String(a[3..])[..12], Convert.FromBase64String(b[3..])[..12]);
        Assert.DoesNotContain("peanut", a, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(Secret, cipher.Decrypt(a, Place));
        Assert.Equal(Secret, cipher.Decrypt(b, Place));
        Assert.Equal("", cipher.Decrypt(cipher.Encrypt("", Place), Place));
        Assert.Equal(1, ClinicFieldCipher.VersionOf(a));
    }

    [Fact]
    public void Tampering_a_wrong_key_or_the_wrong_place_fails_safely()
    {
        var keys = InMemoryClinicKeyRing.Random();
        var cipher = new ClinicFieldCipher(keys);
        var stored = cipher.Encrypt(Secret, Place);
        var raw = Convert.FromBase64String(stored[3..]);

        foreach (var index in new[] { 0, 11, 12, raw.Length - 17, raw.Length - 1 })          // nonce, ciphertext, tag
        {
            var flipped = raw.ToArray();
            flipped[index] ^= 0x01;
            AssertSafeFailure(() => cipher.Decrypt("v1:" + Convert.ToBase64String(flipped), Place));
        }
        AssertSafeFailure(() => cipher.Decrypt("v1:" + Convert.ToBase64String(raw[..^1]), Place));          // truncated tag
        AssertSafeFailure(() => new ClinicFieldCipher(InMemoryClinicKeyRing.Random()).Decrypt(stored, Place)); // wrong key
        AssertSafeFailure(() => cipher.Decrypt(stored, Place with { RowKey = "43" }));                  // another row
        AssertSafeFailure(() => cipher.Decrypt(stored, Place with { Column = "StaffNotice" }));         // another column
        AssertSafeFailure(() => cipher.Decrypt(stored, Place with { Table = "ClinicVisits" }));         // another table
        AssertSafeFailure(() => cipher.Decrypt("v2:" + stored[3..], Place));                            // unknown version
        foreach (var bad in new[] { "", "v1", "v:abc", "x1:" + stored[3..], "v1:not base64!", "v-1:" + stored[3..], "v01x:" + stored[3..] })
            AssertSafeFailure(() => cipher.Decrypt(bad, Place));
        Assert.Throws<ArgumentException>(() => cipher.Encrypt(Secret, Place with { RowKey = "" }));
    }

    [Fact]
    public void Decryption_follows_the_key_version_and_new_values_use_the_current_key()
    {
        var k1 = RandomNumberGenerator.GetBytes(32);
        var k2 = RandomNumberGenerator.GetBytes(32);
        var old = new ClinicFieldCipher(new InMemoryClinicKeyRing(1, new Dictionary<int, byte[]> { [1] = k1 })).Encrypt(Secret, Place);
        var ring = new InMemoryClinicKeyRing(2, new Dictionary<int, byte[]> { [1] = k1, [2] = k2 });
        var cipher = new ClinicFieldCipher(ring);
        Assert.Equal(Secret, cipher.Decrypt(old, Place));                                   // an older version still reads
        var fresh = cipher.Encrypt(Secret, Place);
        Assert.StartsWith("v2:", fresh);
        Assert.Equal(Secret, cipher.Decrypt(fresh, Place));
        // A value cannot be relabelled to another version (the version is bound into the associated data).
        AssertSafeFailure(() => cipher.Decrypt("v1:" + fresh[3..], Place));
        AssertSafeFailure(() => new ClinicFieldCipher(new InMemoryClinicKeyRing(1, new Dictionary<int, byte[]> { [1] = k1 })).Decrypt(fresh, Place));
    }

    [Fact]
    public void Keys_and_failures_never_reveal_key_material_or_plaintext()
    {
        var material = RandomNumberGenerator.GetBytes(32);
        var ring = new InMemoryClinicKeyRing(1, new Dictionary<int, byte[]> { [1] = material });
        var key = ring.Current();
        Assert.Equal("Clinic key v1", key.ToString());
        Assert.DoesNotContain(Convert.ToBase64String(material), key.ToString());
        // The key type exposes no public member carrying the material.
        Assert.DoesNotContain(typeof(ClinicKey).GetProperties(), p => p.PropertyType == typeof(byte[]) && p.GetMethod?.IsPublic == true);

        var cipher = new ClinicFieldCipher(ring);
        var stored = cipher.Encrypt(Secret, Place);
        var ex = Assert.Throws<ClinicCryptoException>(() => cipher.Decrypt(stored, Place with { RowKey = "SyntheticRow-999" }));
        foreach (var leak in new[] { Secret, "peanut", stored, stored[3..], Convert.ToBase64String(material), Convert.ToHexString(material), "SyntheticRow-999", "ClinicalDetail" })
        {
            Assert.DoesNotContain(leak, ex.Message, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(leak, ex.ToString(), StringComparison.OrdinalIgnoreCase);
        }
        Assert.Equal(ClinicCryptoException.Generic, ex.Message);
        // The crypto classes take no logger: nothing they handle can be written to a log.
        foreach (var type in new[] { typeof(ClinicFieldCipher), typeof(ClinicFileCipher), typeof(EncryptedClinicFileStore), typeof(DevelopmentClinicKeyRing) })
            Assert.DoesNotContain(type.GetConstructors().SelectMany(c => c.GetParameters()), p => p.ParameterType.Name.Contains("Logger", StringComparison.Ordinal));
    }

    private static void AssertSafeFailure(Action action)
    {
        var ex = Assert.Throws<ClinicCryptoException>(action);
        Assert.Equal(ClinicCryptoException.Generic, ex.Message);
        Assert.DoesNotContain("peanut", ex.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    // ------------------------------------------------------------------ files

    private static async Task<(byte[] Encrypted, ClinicFileSeal Seal)> EncryptAsync(ClinicFileCipher cipher, byte[] plain, int chunk = 1024)
    {
        using var output = new MemoryStream();
        var seal = await cipher.EncryptAsync(new MemoryStream(plain), output, chunk);
        return (output.ToArray(), seal);
    }

    private static async Task<byte[]> DecryptAsync(ClinicFileCipher cipher, byte[] encrypted, string? sha = null)
    {
        await using var plain = await cipher.DecryptAsync(new MemoryStream(encrypted), sha);
        return plain.ToArray();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(1023)]
    [InlineData(1024)]      // exactly one full chunk
    [InlineData(4096)]      // a whole number of chunks
    [InlineData(5000)]
    public async Task A_file_round_trips_in_authenticated_chunks_with_its_plaintext_hash(int size)
    {
        var cipher = new ClinicFileCipher(InMemoryClinicKeyRing.Random());
        var plain = RandomNumberGenerator.GetBytes(size);
        var (encrypted, seal) = await EncryptAsync(cipher, plain);
        Assert.Equal(1, seal.KeyVersion);
        Assert.Equal(size, seal.Length);
        Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(plain)), seal.Sha256);
        Assert.Equal(plain, await DecryptAsync(cipher, encrypted, seal.Sha256));
        Assert.Equal(plain, await DecryptAsync(cipher, encrypted));
        var (again, _) = await EncryptAsync(cipher, plain);
        Assert.NotEqual(encrypted, again);                                                  // fresh file id and nonces
    }

    [Fact]
    public async Task Changed_reordered_dropped_or_appended_chunks_and_a_wrong_hash_or_key_are_detected()
    {
        var cipher = new ClinicFileCipher(InMemoryClinicKeyRing.Random());
        var plain = Encoding.UTF8.GetBytes(string.Concat(Enumerable.Repeat("Synthetic clinic letter line. ", 150)));   // > 4 chunks of 1 KB
        var (encrypted, seal) = await EncryptAsync(cipher, plain);
        const int header = 29, record = 4 + 12 + 1024 + 16;

        async Task Fails(byte[] bytes, string? sha = null) =>
            Assert.Equal(ClinicCryptoException.Generic, (await Assert.ThrowsAsync<ClinicCryptoException>(() => DecryptAsync(cipher, bytes, sha))).Message);

        foreach (var at in new[] { 5, 13, header + 2, header + 4 + 3, header + 20, header + record + 100, encrypted.Length - 1 })
        {
            var t = encrypted.ToArray();
            t[at] ^= 0x01;
            await Fails(t);                                                                 // header, length, nonce, ciphertext, tag
        }
        var swapped = encrypted.ToArray();                                                  // chunks 0 and 1 exchanged
        Array.Copy(encrypted, header + record, swapped, header, record);
        Array.Copy(encrypted, header, swapped, header + record, record);
        await Fails(swapped);
        await Fails(encrypted[..(header + 2 * record)]);                                    // truncated at a chunk boundary
        await Fails(encrypted[..^5]);                                                       // truncated inside the last chunk
        await Fails([.. encrypted, .. encrypted[header..(header + record)]]);               // a chunk appended (replayed)
        await Fails([.. encrypted, 0]);                                                     // data after the last chunk
        await Fails(encrypted[..10]);
        await Fails(encrypted, new string('0', 64));                                        // integrity: not the uploaded file
        await Assert.ThrowsAsync<ClinicCryptoException>(() => DecryptAsync(new ClinicFileCipher(InMemoryClinicKeyRing.Random()), encrypted, seal.Sha256));
    }

    [Fact]
    public async Task The_encrypted_store_keeps_only_ciphertext_on_disk_and_verifies_before_returning()
    {
        var root = Path.Combine(Path.GetTempPath(), "thryd-tests", "clinic-files", Guid.NewGuid().ToString("N"));
        try
        {
            var store = new EncryptedClinicFileStore(root, InMemoryClinicKeyRing.Random());
            var plain = Encoding.UTF8.GetBytes("Synthetic sick note for a test student " + new string('x', 3000));
            var saved = await store.SaveAsync(new MemoryStream(plain));
            Assert.Matches("^[0-9a-f]{32}$", saved.StoredName);
            var onDisk = await File.ReadAllBytesAsync(Path.Combine(root, saved.StoredName));
            Assert.DoesNotContain("Synthetic sick note", Encoding.UTF8.GetString(onDisk));
            await using (var opened = await store.OpenAsync(saved.StoredName, saved.Sha256))
            {
                using var copy = new MemoryStream();
                await opened!.CopyToAsync(copy);
                Assert.Equal(plain, copy.ToArray());
            }
            Assert.Null(await store.OpenAsync(Guid.NewGuid().ToString("N"), saved.Sha256));
            await Assert.ThrowsAsync<ArgumentException>(() => store.OpenAsync("..\\..\\appsettings.json", saved.Sha256));
            onDisk[onDisk.Length / 2] ^= 0x01;
            await File.WriteAllBytesAsync(Path.Combine(root, saved.StoredName), onDisk);
            await Assert.ThrowsAsync<ClinicCryptoException>(() => store.OpenAsync(saved.StoredName, saved.Sha256));
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
        }
    }

    // ------------------------------------------------------------------ development key

    [Fact]
    public void The_development_key_lives_outside_the_application_and_is_created_only_when_used()
    {
        var contentRoot = Path.Combine(Path.GetTempPath(), "thryd-tests", "app-" + Guid.NewGuid().ToString("N"), "src", "SchoolManagement.Web");
        var inside = new DevelopmentClinicKeyRing(Path.Combine(contentRoot, "App_Data", "keys"), contentRoot);
        Assert.True(inside.IsDevelopmentKey);
        Assert.Throws<ClinicCryptoException>(() => inside.Current());
        var inRepo = new DevelopmentClinicKeyRing(Path.Combine(contentRoot, "..", "..", "keys"), contentRoot);
        Assert.Throws<ClinicCryptoException>(() => inRepo.Current());
        Assert.False(Directory.Exists(Path.Combine(contentRoot, "App_Data", "keys")));

        var outside = Path.Combine(Path.GetTempPath(), "thryd-tests", "dev-keys-" + Guid.NewGuid().ToString("N"));
        try
        {
            var ring = new DevelopmentClinicKeyRing(outside, contentRoot);
            Assert.False(Directory.Exists(outside));                                        // nothing until encryption is used
            var cipher = new ClinicFieldCipher(ring);
            var stored = cipher.Encrypt(Secret, Place);
            var file = Path.Combine(outside, DevelopmentClinicKeyRing.FileName);
            Assert.True(File.Exists(file));
            Assert.StartsWith("THRYD HEALTH CLINIC DEVELOPMENT KEY", File.ReadAllLines(file)[0]);
            Assert.Equal(Secret, new ClinicFieldCipher(new DevelopmentClinicKeyRing(outside, contentRoot)).Decrypt(stored, Place));   // same key reloaded
            File.WriteAllText(file, "THRYD HEALTH CLINIC DEVELOPMENT KEY v1 - NOT FOR REAL MEDICAL DATA\nnot-a-key\n");
            var broken = Assert.Throws<ClinicCryptoException>(() => new DevelopmentClinicKeyRing(outside, contentRoot).Current());
            Assert.DoesNotContain("not-a-key", broken.Message);
        }
        finally
        {
            if (Directory.Exists(outside)) Directory.Delete(outside, recursive: true);
        }
        Assert.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), HealthClinicOptions.DefaultDevelopmentKeyDirectory());
    }

    [Fact]
    public void The_application_refuses_a_development_key_when_real_data_is_approved()
    {
        static IServiceProvider Services(bool realData) => new ServiceCollection()
            .AddSingleton(Options.Create(new HealthClinicOptions { Enabled = true, RealDataApproved = realData }))
            .AddSingleton<IClinicKeyRing>(InMemoryClinicKeyRing.Random())
            .BuildServiceProvider();
        HealthClinicStartup.Validate(Services(false));                                      // development data: allowed
        var ex = Assert.Throws<InvalidOperationException>(() => HealthClinicStartup.Validate(Services(true)));
        Assert.Contains("development key", ex.Message);

        var production = new ServiceCollection()
            .AddSingleton(Options.Create(new HealthClinicOptions { RealDataApproved = true }))
            .AddSingleton<IClinicKeyRing>(new InMemoryClinicKeyRing(1, new Dictionary<int, byte[]> { [1] = RandomNumberGenerator.GetBytes(32) }, isDevelopmentKey: false))
            .BuildServiceProvider();
        HealthClinicStartup.Validate(production);                                           // only a non-development ring passes
    }

    [Fact]
    public void The_switches_default_to_off_and_a_session_lasts_thirty_minutes()
    {
        var o = new HealthClinicOptions();
        Assert.False(o.Enabled);
        Assert.False(o.RealDataApproved);
        Assert.Equal(TimeSpan.FromMinutes(30), o.BreakGlassDuration);
        Assert.Equal(TimeSpan.FromMinutes(5), new HealthClinicOptions { BreakGlassMinutes = 0 }.BreakGlassDuration);
        Assert.Equal(TimeSpan.FromMinutes(120), new HealthClinicOptions { BreakGlassMinutes = 100_000 }.BreakGlassDuration);
    }

    // ------------------------------------------------------------------ consent scopes (O4) and ownership (D2)

    [Fact]
    public void Consent_purpose_numbers_are_unchanged_and_the_new_ones_are_appended()
    {
        Assert.Equal(
            [(1, "PersonalData"), (2, "Photography"), (3, "TripsActivities"), (4, "EmergencyMedical"), (5, "ElectronicCommunication"),
             (6, "HealthDataProcessing"), (7, "StandingMedication"), (8, "Vaccination")],
            Enum.GetValues<ConsentPurpose>().Select(p => ((int)p, p.ToString())).ToArray());
    }

    [Fact]
    public void Each_purpose_has_one_owner_and_student_affairs_keeps_one_to_five()
    {
        Assert.Equal([ConsentPurpose.PersonalData, ConsentPurpose.Photography, ConsentPurpose.TripsActivities, ConsentPurpose.EmergencyMedical, ConsentPurpose.ElectronicCommunication],
            ConsentPurposeOwnership.StudentAffairs);
        Assert.Equal([ConsentPurpose.HealthDataProcessing, ConsentPurpose.StandingMedication, ConsentPurpose.Vaccination], ConsentPurposeOwnership.HealthClinic);
        Assert.Equal(ConsentPurposeOwnership.StudentAffairs, ConsentLabels.Purposes);          // Student Affairs pages show 1–5 only
        Assert.All(Enum.GetValues<ConsentPurpose>(), p => Assert.NotNull(ConsentPurposeOwnership.OwnerOf(p)));
        Assert.Equal(ErpModule.StudentAffairs, ConsentPurposeOwnership.OwnerOf(ConsentPurpose.EmergencyMedical));
        Assert.True(ConsentPurposeOwnership.Recordable(ErpModule.HealthClinic, ConsentPurpose.HealthDataProcessing));
        Assert.False(ConsentPurposeOwnership.Recordable(ErpModule.HealthClinic, ConsentPurpose.Vaccination));   // reserved
        Assert.False(ConsentPurposeOwnership.Recordable(ErpModule.StudentAffairs, ConsentPurpose.HealthDataProcessing));
        Assert.False(ConsentPurposeOwnership.Recordable(ErpModule.HealthClinic, ConsentPurpose.Photography));
        Assert.Null(ConsentPurposeOwnership.OwnerOf((ConsentPurpose)9));
        Assert.False(ConsentLabels.IsOwn(ConsentPurpose.StandingMedication));
        // Student Affairs labels for 1–5 are unchanged.
        Assert.Equal("Electronic communication", ConsentLabels.Purpose(ConsentPurpose.ElectronicCommunication));
        Assert.Equal("E-comms", ConsentLabels.Short(ConsentPurpose.ElectronicCommunication));
        Assert.NotEqual("Electronic communication", ConsentLabels.Purpose(ConsentPurpose.HealthDataProcessing));
    }

    [Fact]
    public void Exactly_three_scope_codes_exist_and_their_stored_form_is_canonical()
    {
        Assert.Equal(["ClinicRecords", "EmergencyCard", "MedicalPhotographs", "StaffSafetyNotices"], ConsentScopes.All);
        Assert.Equal("ClinicRecords;EmergencyCard;StaffSafetyNotices", ConsentScopes.Validate(["StaffSafetyNotices", "ClinicRecords", "EmergencyCard"]).Canonical);
        Assert.Equal("ClinicRecords;StaffSafetyNotices", ConsentScopes.Validate(["StaffSafetyNotices", "ClinicRecords"]).Canonical);
        Assert.Equal(ConsentScopes.Validate(["EmergencyCard", "ClinicRecords"]).Canonical, ConsentScopes.Validate(["ClinicRecords", "EmergencyCard"]).Canonical);
        Assert.Equal("ClinicRecords;EmergencyCard", ConsentScopes.Serialize(["EmergencyCard", "ClinicRecords", "EmergencyCard"]));
        var none = ConsentScopes.Validate([]);
        Assert.True(none.Valid);
        Assert.Null(none.Canonical);
        Assert.Null(ConsentScopes.Validate(null).Canonical);
        Assert.Null(ConsentScopes.Serialize([]));
    }

    [Theory]
    [InlineData("clinicrecords")]                    // case matters: only the exact codes
    [InlineData("ClinicRecords ")]
    [InlineData("Clinic records")]
    [InlineData("Everything")]
    [InlineData("ClinicRecords;EmergencyCard")]      // a joined string is not a code
    [InlineData("Share with all teachers please")]   // free text
    [InlineData("")]
    [InlineData(" ")]
    public void Unknown_empty_and_free_text_scopes_are_refused(string code)
    {
        var result = ConsentScopes.Validate([code]);
        Assert.False(result.Valid);
        Assert.Null(result.Canonical);
        Assert.Throws<ArgumentException>(() => ConsentScopes.Serialize([code]));
    }

    [Fact]
    public void Duplicates_are_refused_and_null_or_unknown_stored_codes_grant_nothing()
    {
        Assert.False(ConsentScopes.Validate(["ClinicRecords", "ClinicRecords"]).Valid);
        Assert.False(ConsentScopes.Validate(["ClinicRecords", null]).Valid);

        Assert.False(ConsentScopes.Covers(null, ConsentScopes.StaffSafetyNotices));        // null grants nothing
        Assert.False(ConsentScopes.Covers("", ConsentScopes.ClinicRecords));
        Assert.Empty(ConsentScopes.Parse(null).Codes);
        var parsed = ConsentScopes.Parse("ClinicRecords;FutureCode;staffsafetynotices");
        Assert.Equal(["ClinicRecords"], parsed.Codes);
        Assert.Equal(["FutureCode", "staffsafetynotices"], parsed.Unknown);
        Assert.True(parsed.HasUnknown);
        Assert.True(ConsentScopes.Covers("ClinicRecords;FutureCode", ConsentScopes.ClinicRecords));
        Assert.False(ConsentScopes.Covers("ClinicRecords;FutureCode", "FutureCode"));        // an unknown stored code grants nothing
        Assert.False(ConsentScopes.Covers("ClinicRecords;EmergencyCard", ConsentScopes.StaffSafetyNotices));
        Assert.False(ConsentScopes.Covers("StaffSafetyNotices", "staffsafetynotices"));
        Assert.Equal("Not recorded", ConsentScopes.Label("FutureCode"));
    }
}
