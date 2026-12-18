# Health & Clinic without field encryption (18 Dec 2026)

**Owner decision (18 Dec 2026):** Health & Clinic works like every other THRYD module. Clinic records are stored in the database and
clinic files on disk the normal way; there is no encryption key, certificate, PFX, password, key folder, records lock or startup
key check, and no difference between this PC and MonsterASP. The only clinic setting is `HealthClinic:Enabled`.

This record supersedes, for everything about keys, encryption, `RealDataApproved`, `SyntheticDataOnly` and the records lock:
`HEALTH_CLINIC_KEYRING_MONSTERASP_2026-12-18.md` (deleted with this change), the key-ring parts of
`HEALTH_CLINIC_FULL_FUNCTIONALITY_2026-12-15.md` (§9.4), `HEALTH_CLINIC_PRODUCTION_ROLLOUT_2026-12-15.md`,
`HEALTH_CLINIC_PRODUCTION_READINESS_CHECKLIST.md` (§3.2, §3.3, G6, G14), D14 Part 2 of `HEALTH_CLINIC_IMPLEMENTATION_BLUEPRINT.md`
and the handover notes in `docs/project-knowledge/handover/`. Those files stay as history.

## 1. What stays exactly as before

- Sign-in: every clinic request needs a verified account ("Working as" and anonymous requests get nothing).
- Clinic permissions: the verified Super Admin holds every clinic permission; every other account holds only what the Super Admin
  grants on Health & Clinic → Permissions. Switched-off features (Settings → Workflows) still apply to everyone.
- Guardian consent: clinical text is saved and shown only with a valid health-data consent covering clinic records (and the
  emergency-card, photo and staff-notice scopes for those uses). The emergency basis on a visit is unchanged.
- The access log (every opening, print and export), the activity log and field history (`HealthRecordChanges`,
  `ClinicVisitEvents`, consultation revisions).
- Break-glass: verified Super Admin only, reason and acknowledgement, fixed duration, logged and reviewed. It always needs an
  **individual** Super Admin account (a staff member's own account in the Super Admin role), which is what live already required.
- File rules: PDF/PNG/JPG checks, random stored names, files outside wwwroot (`Storage:ClinicFiles`, default
  `App_Data/clinic-files`), SHA-256 checked on every opening, photos overwritten then removed after retention.

## 2. What changed

| Area | Before | Now |
|---|---|---|
| Clinical text | AES-256-GCM per field (`ClinicFieldCipher`), stored as `v{n}:base64` | Stored as entered, in the same columns |
| Clinic files | Chunked AES-GCM on disk (`EncryptedClinicFileStore`) | Stored as uploaded (`ClinicFileStore`), SHA-256 checked on opening |
| Keys | Production key ring (certificate in the Windows store or a .pfx + JSON keys) or the development key | None |
| Settings | `Enabled`, `RealDataApproved`, `SyntheticDataOnly`, `KeyRing:*`, `DevelopmentKeyDirectory`, `BreakGlassMinutes` | `Enabled`, `BreakGlassMinutes` |
| Records lock | Clinical pages 403 unless real data approved with keys, or a synthetic database | Removed: clinical pages follow the permissions |
| Startup | `HealthClinicStartup.Validate` (synthetic-name check, key checks) | Removed; only the schema check (`EnsureSchemaAsync`) stays |
| Banners | "Records locked", "Development / test data only" (pages and PDFs) | Removed |
| Readiness | G6 key ring and G14 cryptographic review rows | Removed; sign-in, Data Protection, individual Super Admin, document types, clinic area and the legal items stay |
| Command | `clinic-keyring status|init|rotate` | Removed |

Removed code: `ClinicCrypto.cs` (field cipher, file cipher, encrypted store, development and in-memory key rings),
`ClinicKeyRings.cs` (production key ring, presence check, `clinic-keyring` command), the `Seal`/`Open` helpers in
`ClinicHistory`, `ClinicDayKit`, `ClinicVisitService` and `HealthProfileService` (125 call sites now read and write the values
directly), `HealthClinicOptions.RealDataApproved/SyntheticDataOnly/RecordsLocked/ProductionKeysMissing/KeyRing/DevelopmentKeyDirectory`,
`ClinicKeyRingOptions`, `IClinicAccess.RecordsLocked`, `ClinicAccess.AvailableWhileRecordsLocked`. `appsettings.json` keeps only
`HealthClinic:Enabled=true`; the `clinic-dev` launch profile no longer sets synthetic mode.

Not removed: ASP.NET Core **Data Protection** (`DataProtectionSetup`, sign-in cookies and anti-forgery tokens for all of THRYD,
off unless `DataProtection:KeyDirectory` is set). It is not a Health & Clinic feature; it now has its own thumbprint helper.

## 3. Database: no migration

No schema change and no migration. The columns stay:

- `RecordKey` (unique Guid per row, formerly bound into the ciphertext) is still filled and indexed; nothing reads it now.
- `ClinicFiles.KeyVersion` has a check constraint `KeyVersion >= 1`, so new files are saved with
  `ClinicFile.UnencryptedKeyVersion = 1`; nothing reads it.

Dropping them is a later migration that needs the owner's approval.

**Existing data (checked read-only on 18 Dec 2026 with `docs/erp/sql/HealthClinic_encrypted_values_scan.sql`):**

| Database | Values written by the old cipher | Clinic files |
|---|---|---|
| `SchoolManagementDb` (live) | 0 | 0 (`App_Data/clinic-files` empty) |
| `SchoolManagementDb_ClinicDev` (synthetic) | 197 in 30 columns (development key) | 9 in `App_Data/clinic-dev` |

Live loses nothing. On ClinicDev those 197 synthetic values now show as unreadable `v1:…` text and its 9 files no longer match
their recorded hash (not returned). It is synthetic test data; it was not modified. Before the first deploy to any other database
(MonsterASP), run the scan there: a non-zero count means values written with a key this build can no longer read.

## 4. Running it

Locally and on MonsterASP the same: `HealthClinic:Enabled=true` from `appsettings.json`; nothing else for the clinic. MonsterASP
still needs its own `ConnectionStrings__SchoolDb`, `Database__MigrateOnStartup=false` and a database at the Baseline migration
(`docs/erp/sql/Baseline_check_database_state.sql`, verdict B).

## 5. Privacy note

Clinical records are now protected by sign-in, permissions, consent and logging, not by field encryption: anyone with direct
access to the database or its backups (`.bak`) can read clinic text. Database and backup protection is part of the school's
hosting decision (readiness item G1). Legal gates G1–G5, G10–G12 and G14 remain the school's responsibility and are not claimed.

## 6. Tests

- Removed: `HealthClinicCryptoTests` crypto and key tests, the key-ring and records-lock tests in `HealthClinicProductionTests`.
- Kept and moved: the consent scope and purpose tests (`HealthClinicFoundationTests`).
- New: clinic file store (stored as uploaded under a random name, changed file not returned, destroy and unsaved removal), the
  options hold only `Enabled` and the break-glass length, a running host where every clinic page opens to the Super Admin and is
  refused to a staff account without grants, leftover key-ring settings ignored, break-glass refused to the shared Super Admin and
  allowed to an individual one over HTTP.
- Updated: stored values asserted as entered (profiles, conditions, visits, corrections, medication errors, overrides, injuries,
  clinic files on disk).

Result (18 Dec 2026, test database `SchoolManagementDb_TestsErp`): build 0 errors; full suite **1,212 passed, 0 failed**
(1,234 before: the removed crypto and key-ring tests are not replaced one for one).
