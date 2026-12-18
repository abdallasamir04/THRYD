using System.Security.Cryptography;
using System.Text;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.HealthClinic;
using SchoolManagement.Web.Services.StudentAffairs;

namespace SchoolManagement.Tests;

/// <summary>
/// Health &amp; Clinic without a database: the module's switches, clinic file storage (on disk like the other modules' files,
/// checked against the SHA-256 recorded at upload), the consent scope codes (O4) and the purpose ownership map (D2). Synthetic
/// content only.
/// </summary>
public sealed class HealthClinicFoundationTests
{
    private static string NewRoot() => Path.Combine(Path.GetTempPath(), "thryd-tests", "clinic-store-" + Guid.NewGuid().ToString("N"));

    // ------------------------------------------------------------------ clinic file storage

    [Fact]
    public async Task A_clinic_file_is_stored_as_uploaded_under_a_random_name_and_opens_with_its_hash()
    {
        var root = NewRoot();
        try
        {
            var store = new ClinicFileStore(root);
            var content = Encoding.UTF8.GetBytes("%PDF-1.4 synthetic sick note");
            var saved = await store.SaveAsync(new MemoryStream(content));
            Assert.Matches("^[0-9a-f]{32}$", saved.StoredName);
            Assert.Equal(content.Length, saved.Length);
            Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(content)), saved.Sha256);
            Assert.Equal(content, await File.ReadAllBytesAsync(Path.Combine(root, saved.StoredName)));   // on disk exactly as uploaded

            await using var opened = await store.OpenAsync(saved.StoredName, saved.Sha256);
            Assert.NotNull(opened);
            Assert.Equal(content, ((MemoryStream)opened!).ToArray());
            Assert.Null(await store.OpenAsync(Guid.NewGuid().ToString("N"), saved.Sha256));          // no such file
            Assert.Throws<ArgumentException>(() => store.DeleteUnsaved("..\\escape"));                // a stored name never chooses a path
            await Assert.ThrowsAsync<ArgumentException>(() => store.OpenAsync("../x", saved.Sha256));
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    [Fact]
    public async Task A_changed_or_replaced_file_is_not_returned()
    {
        var root = NewRoot();
        try
        {
            var store = new ClinicFileStore(root);
            var saved = await store.SaveAsync(new MemoryStream(Encoding.UTF8.GetBytes("synthetic scan")));
            await File.WriteAllTextAsync(Path.Combine(root, saved.StoredName), "changed afterwards");
            Assert.Null(await store.OpenAsync(saved.StoredName, saved.Sha256));
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    [Fact]
    public async Task Destroying_a_file_after_retention_overwrites_then_removes_it_and_an_unsaved_upload_can_be_removed()
    {
        var root = NewRoot();
        try
        {
            var store = new ClinicFileStore(root);
            var photo = await store.SaveAsync(new MemoryStream(RandomNumberGenerator.GetBytes(200_000)));
            Assert.True(await store.DestroyAsync(photo.StoredName));
            Assert.False(File.Exists(Path.Combine(root, photo.StoredName)));
            Assert.False(await store.DestroyAsync(photo.StoredName));                                  // already gone
            var unsaved = await store.SaveAsync(new MemoryStream([1, 2, 3]));
            store.DeleteUnsaved(unsaved.StoredName);
            Assert.False(File.Exists(Path.Combine(root, unsaved.StoredName)));
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    // ------------------------------------------------------------------ switches

    [Fact]
    public void The_switches_default_to_off_and_a_session_lasts_thirty_minutes()
    {
        var o = new HealthClinicOptions();
        Assert.False(o.Enabled);
        Assert.Equal(TimeSpan.FromMinutes(30), o.BreakGlassDuration);
        // Only the switch and the session length exist: no key ring, approval or synthetic mode to configure on any server.
        Assert.Equal([nameof(HealthClinicOptions.BreakGlassDuration), nameof(HealthClinicOptions.BreakGlassMinutes), nameof(HealthClinicOptions.Enabled)],
            typeof(HealthClinicOptions).GetProperties().Select(p => p.Name).Order().ToArray());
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
