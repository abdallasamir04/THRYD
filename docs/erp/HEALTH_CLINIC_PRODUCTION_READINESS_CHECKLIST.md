# Health & Clinic: production security and legal readiness checklist

> **Superseded in part (18 Dec 2026):** Health & Clinic no longer uses field or file encryption, key rings, certificates, `RealDataApproved`, `SyntheticDataOnly` or a records lock; clinic records are stored like every other module's and reached through sign-in, permissions, consent and the access log. Current record: `docs/erp/HEALTH_CLINIC_NO_ENCRYPTION_2026-12-18.md`.

**Date:** 15 December 2026. **Applies to:** the live THRYD installation (`SchoolManagementDb` on this server).
**Companion records:** `HEALTH_CLINIC_PRODUCTION_ROLLOUT_2026-12-15.md` (what was deployed and migrated, recovery),
`HEALTH_CLINIC_IMPLEMENTATION_BLUEPRINT.md` §6.5 and §12 (decisions and gates).

## 1. Where things stand

| | State on the live installation |
|---|---|
| Code | Phases 1a–1f are part of the main application. Phase 1f (15 Dec 2026, owner directive "Full Functionality") adds the Super Admin's own audited clinical access, Workflow settings, the medicine catalogue, the controlled-medicine procedure, the O9 link workflow and Settings → Readiness. No separate demo application is needed. |
| Database | The five Health & Clinic migrations (1a–1d, 15 Dec 00:53; 1f, 15 Dec 17:56) are applied, 63 migrations in all. The 18 clinic tables are empty. Record: `HEALTH_CLINIC_FULL_FUNCTIONALITY_2026-12-15.md` §8. |
| Module | **Switched on** (`HealthClinic:Enabled=true` in `appsettings.json`). It is in the School Administration sidebar and links to `/clinic`. |
| Clinical records | **Locked.** `RealDataApproved=false` and the database is not synthetic, so `RecordsLocked` is true. |
| Encryption key | **None loaded.** While records are locked, the application uses no clinic key at all. It cannot create or use the development key. |
| Real medical data | **Not authorised.** No visit, profile, consent (purposes 6–7), medicine, injury, sick note or health file can be recorded or opened. |

While records are locked, these are open:

| Who | What |
|---|---|
| Staff holding Overview (1), Access log (75) or Setup (80) | The overview (all counts zero), the access log and clinic settings. Settings cover the clinic area, lists, emergency numbers and the classification of document types. |
| The verified Super Admin | The same pages, plus Permissions, Workflows, the medicine catalogue and Readiness. The role holds no clinical permission. The Super Admin can give its own account explicit clinical permissions (reason and password, audited); while records are locked they open nothing more. |
| Everyone else | Every other clinic page answers 403 with the locked message. |

Break-glass is unavailable, staff notices are not shown, and the clinic presence chips are empty.

**Owner decision (15 Dec 2026, "Final Owner Authority & Full Unlock" directive):** the owner, as final decision-maker, decides when real records open; the technical prerequisite (G6 key ring) is complete and **real records were opened on live on 15 Dec 2026** (`HEALTH_CLINIC_FULL_FUNCTIONALITY_2026-12-15.md` §9). **THRYD does not claim legal compliance:** the legal and governance items below (G1–G5, G10–G12) and the independent cryptographic review (G14) are the school's responsibility and are not evidenced in THRYD.

## 2. Gates before real medical data (`RealDataApproved=true`)

Each gate needs evidence from the owner. Software cannot close a gate by itself.

| Gate | Requirement | Engineering done | Still needed (owner / legal / security) |
|---|---|---|---|
| **G1** Hosting | Hosting location and provider capabilities verified (H-1 to H-5); cross-border licence if the host is outside Egypt; database and backup encryption; migration-on-publish behaviour (O19) | The production key rings can use any absolute folder outside the site, with certificate or DPAPI protection (§3) | Confirm where production runs. Today it is this machine, with SQL Server on `.`. If MonsterASP or another host is used, answer H-1 to H-5 and O19. Decide on database and backup encryption (TDE or encrypted backups). |
| **G2** Legal | Licence or permit for sensitive health data (Law 151/2020, Decree 816/2025) | — | Lawyer's opinion and the licence |
| **G3** Governance | DPO appointed and registered; clinic roles named; register of processing | Role templates exist (Nurse, School Doctor, Clinic Lead, Principal, Registrar, DPO). **Nobody is granted.** | Name the people, then grant them on `/clinic/permissions`. Never grant everyone. |
| **G4** Consent | Lawyer-approved wording for purposes 6 and 7 and the scopes `ClinicRecords`, `StaffSafetyNotices`, `EmergencyCard`; guardian eligibility (O5); paper forms | Consent recording, scopes and validity are built and checked | Wording, forms and collection. No consent is recorded or inferred by THRYD. |
| **G5** Staff notices | Sharing basis confirmed (D8, Q-L3) | Notices need a valid in-scope consent and are logged | Lawyer and DPO confirmation |
| **G6** Key custody | Production keys generated and wrapped; custody; backup and a **tested** restore; rotation procedure | **Built and tested:** the certificate-wrapped production key ring (`ProductionClinicKeyRing`) and the `clinic-keyring` command (§3.2). The development key is refused in production. | **Done 15 Dec 2026:** RSA-3072 certificate (CurrentUser\My, thumbprint 98592591…F38E95), key v1 in `%LOCALAPPDATA%\THRYD\HealthClinic\production-keyring`, PFX + key-folder copy in `E:\noo\_thryd_keyring_custody\`, restore tested (the PFX unwraps v1). Owner: keep an offline copy of the PFX and its password, separate from database backups |
| **G7** Attachments | Clinic file storage path on the host, backed up, encrypted; residual risk of existing type 6/8 files | Clinic files are encrypted (AES-256-GCM) in `Storage:ClinicFiles`, outside wwwroot | Choose the folder and include it in backups. **Classify the 14 document types** (§4, action 1). |
| **G8** Audit | Access log reviewed; break-glass review procedure; individual Super Admin identity (G15); notification channel (O16); log retention (O3) | Every list, detail, print, download and export is logged. Break-glass sessions are reviewable. | Review procedure, O16 and O3 |
| **G9** Sign-in | `Authentication:Enabled=true` set explicitly | **Done:** `appsettings.json` sets it true. The clinic refuses every unverified request. | — |
| **G10** Breach | Breach procedure (Centre immediately for sensitive data; individuals within 3 working days) | The access log is the evidence | Written procedure and owner |
| **G11** Medication | Written school medication policy; standing orders signed by the doctor; who may give medicines; controlled-medicine procedure | Orders, standing orders, the administration record and the medicine catalogue are built. The controlled-medicine procedure is built and configurable (on by default since 15 Dec 2026; permission 36, store check, optional staff witness). | Written medication policy and signed standing orders; choose the controlled-medicine settings to match the written policy |
| **G12** Retention | Retention periods per category (Q24) | — | Owner decision |
| **G13** Engineering | Security review, migration rehearsal, access-matrix tests | **Done for this rollout:** rehearsal on a restored copy, rollback rehearsal, full suite and browser checks (rollout record) | An independent security review of the module is still advised |
| **G14** Crypto review | **Independent cryptographic review accepted** | Code and procedures are ready for review (§3.3) | Appoint a qualified reviewer who is independent of the implementer. **Claude's own review does not count.** Remediate findings and record acceptance. |
| **G15** Identity | Individual Super Admin identity for break-glass | **Built:** `LinkedPersonSuperAdminPolicy` (§3.4). Since 15 Dec 2026 (owner directive) it applies to break-glass only; the Super Admin's audited self-grants count on any verified Super Admin account | Optional: give your own staff account the Super Admin role, for break-glass on real data |

**Switching on real data** comes after every gate above has its evidence. The steps:
1. Configure `HealthClinic:KeyRing` (§3.2).
2. Set `HealthClinic:RealDataApproved=true`.

The application refuses to start if real data is approved without the production key ring, or if a configured key ring cannot be unwrapped. Without `RealDataApproved=true`, records stay locked.

## 3. Engineering prepared, waiting for owner action

### 3.1 Data Protection key ring (blueprint D14 Part 1: sign-in cookies, anti-forgery, PTC links)

- **Built:** `Services/DataProtectionSetup.cs`. It is **off unless `DataProtection:KeyDirectory` is set**, so the default key store stays in use. No production setting was changed.
- **When set:**
  - keys persist in that absolute folder, outside the site and its repository;
  - the application name is `THRYD`;
  - new keys are protected by a certificate (`DataProtection:CertificateThumbprint`), or by Windows DPAPI (`DataProtection:DpapiLocalMachine` chooses machine or account scope).
- **Effect of switching on:** the new application name signs every user out once, fails forms open at that moment, and voids issued PTC portal links and booking confirmations. Plan it for a quiet time.
- **H-4 (copying existing keys)** is tested: keys copied into the new folder still unprotect earlier data (`HealthClinicProductionTests`).
  - On this machine the default folder is `%LOCALAPPDATA%\ASP.NET\DataProtection-Keys` of the account that runs THRYD.
  - Copying keeps existing data readable only under the same application name.
- **Owner steps:**
  1. Answer H-1 to H-5.
  2. Choose the folder and its backup.
  3. Set `DataProtection:KeyDirectory` (and optionally the certificate).
  4. Restart, and expect one sign-out.

### 3.2 Production clinic key ring (D14 Part 2)

- **Built:** `Services/HealthClinic/ClinicKeyRings.cs`.
  - Versioned AES-256 data keys, each **wrapped with RSA-OAEP-SHA256** by a certificate of 3,072 bits or more.
  - One file per version (`clinic-key-v{N}.json`) in a folder outside the application, its repository, wwwroot and App_Data.
  - The raw key is never written anywhere.
  - A key-check value detects a wrong certificate or a damaged file.
  - The highest version encrypts; every kept version decrypts.
- **Owner steps** (with IT and the DPO; G6):
  1. Create or obtain an RSA-3072 certificate for the account that runs THRYD. For example, in PowerShell:
     `New-SelfSignedCertificate -Subject "CN=THRYD Health Clinic Key Ring" -KeyAlgorithm RSA -KeyLength 3072 -KeyExportPolicy Exportable -CertStoreLocation Cert:\CurrentUser\My -NotAfter (Get-Date).AddYears(10)`
  2. Export it **with its private key** to a password-protected PFX. Keep the PFX and its password in the DPO's custody, away from the server and the database backups.
  3. Set, in configuration or environment variables, never in the repository:
     - `HealthClinic:KeyRing:Directory` (an absolute folder, for example `D:\THRYD-Keys\clinic`);
     - `HealthClinic:KeyRing:CertificateThumbprint`;
     - optionally `HealthClinic:KeyRing:CertificateStore` (`CurrentUser` or `LocalMachine`).
  4. Run `dotnet SchoolManagement.Web.dll clinic-keyring init`, then `clinic-keyring status`. The status command prints versions only, never key material.
  5. Back up the key folder separately. **Test a restore** on another machine or a staging copy: import the PFX, copy the folder, run `status`.
  6. Rotation: run `clinic-keyring rotate`. Older versions keep decrypting.
- **Not built:** re-encryption of existing values under a new version, a resumable background job. It is needed only before an old version is retired; it is not needed for rotation itself.
- Configuring the key ring does **not** unlock records. Only `RealDataApproved=true` does, and only with the production key ring.

### 3.3 Independent cryptographic review (O18, gate G14)

The review must be done by a qualified application-security or cryptography reviewer **independent of the implementer**. Claude reviewing its own code does not count. The scope:

- `Services/HealthClinic/ClinicCrypto.cs`:
  - field encryption: AES-256-GCM, a random 96-bit nonce, a 128-bit tag, and associated data bound to table, column, row and key version;
  - chunked file encryption: header and chunk-index binding, truncation and reordering detection, plaintext SHA-256;
  - the encrypted file store.
- `Services/HealthClinic/ClinicKeyRings.cs`: key wrapping (RSA-OAEP-SHA256), the key check (HMAC-SHA256), the file format, certificate lookup, the no-key mode, rotation.
- `Services/DataProtectionSetup.cs`: folder rules and protection at rest.
- The procedures in §3.1 and §3.2: generation, custody, backup, restore, rotation, retirement.
- How the startup checks in `HealthClinicOptions.cs` reject a development key, a missing production key ring or a misconfigured synthetic mode.

**Required output:** written findings, their remediation, and an acceptance statement with the reviewer's name and date. Record it in the blueprint (§0, G14).

### 3.4 Individual Super Admin identities (O15, gate G15)

- **Built:** `LinkedPersonSuperAdminPolicy` replaces `NoIndividualAccountsYet`. An account is individual only when all of these hold:
  - it is signed in, active, and in the Super Admin role;
  - it is linked to one active (not archived) staff record;
  - it is **not** the shared account `superadmin@royalkings.com`.
- A typed name or a password re-entry never counts.
- Every break-glass session records the account and this answer. While real data is approved, a non-individual account is refused.
- **Today:** live has one Super Admin, the shared account, which has no person. So **no individual Super Admin exists**.
- **Owner steps:**
  1. For each person who may use break-glass, use the Accounts page to give **their own** staff account the Super Admin role.
  2. Each person keeps their own password.
  3. Decide whether the shared account stays for administration only.
  4. Have the Accounts change security-reviewed (G15).
- Super Admin never gains clinical access. Break-glass stays unavailable while records are locked.

## 4. Owner actions in order (none needs real medical data)

1. **Classify the 14 document types** on Health & Clinic → Settings (Super Admin).
   - After the migration every type is "Not assessed" (O11: no backfill), so **Student Affairs file uploads are refused for every type until its classification is chosen**. Paper-only records still work.
   - Live had no uploaded documents at rollout.
   - The rehearsal confirmed that classifying a type makes its upload work at once.
   - Once any type is classified, the migration rollback guard refuses a schema rollback. Recovery is then by restore (rollout record §6).
2. Set up the clinic, optionally, while records are locked: the clinic area (Floor Management → a Nurse room facility), complaint categories, emergency numbers and accepted certificate issuers.
3. Name the clinic roles (G3) and grant the templates on `/clinic/permissions`. **Do not grant clinical permissions to all staff.** Grants open only Overview, Settings and the Access log until records are unlocked.
4. Close the legal and security gates in §2: G1, G2, G4, G5, G6, G10, G11, G12, G14, G15, and the rest of G3, G7 and G8.
5. Configure the production key ring (§3.2), then set `RealDataApproved=true`.

## 5. Owner decisions

**Resolved 15 Dec 2026 (owner directive, blueprint §0.6), implemented in Phase 1f and configurable on Settings → Workflows:**

| Item | Decision |
|---|---|
| **O6** Who approves attendance excuses | School setting. Default (since 15 Dec 2026): accepting the certificate approves the excuse. Option: the verified Super Admin reviews it |
| **O7** A sent-home excuse for the rest of the day | None (the agreed rule). Lessons after the release show "Left early (clinic)" |
| **O9** Incident link | Picker of the student's submitted incidents, format message, explanatory refusal, reviewer unlink with a reason |
| Controlled-medicine procedure | On by default (15 Dec 2026), switchable off: permission 36, locked-store check, optional staff witness |
| Lesson register E.3 | On by default: no "absent from a lesson" alert during a clinic visit; marks never changed. E.2 deliberately not built (blueprint §0.6) |

**Still open (owner choices that need no code):**

| Item | Current behaviour |
|---|---|
| O3 log retention, O16 notification channel, Q24 retention | Not set |
| Data Protection switch-over timing (§3.1) | Not switched |

Final decisions that stand and are not re-asked:
- O8 = Guardian;
- O20 = minimal operational record;
- one configured clinic area;
- no medication stock;
- no Daily Clinic Checklist;
- no permission 57;
- no new consent purposes or scopes.
