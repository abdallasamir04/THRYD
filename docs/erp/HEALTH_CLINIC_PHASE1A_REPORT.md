# Health & Clinic — Phase 1a (Security Foundation) — implementation record

> **Superseded in part (18 Dec 2026):** Health & Clinic no longer uses field or file encryption, key rings, certificates, `RealDataApproved`, `SyntheticDataOnly` or a records lock; clinic records are stored like every other module's and reached through sign-in, permissions, consent and the access log. Current record: `docs/erp/HEALTH_CLINIC_NO_ENCRYPTION_2026-12-18.md`.

Date: 2026-12-13. Source: `HEALTH_CLINIC_IMPLEMENTATION_BLUEPRINT.md` revision 3. Scope: Phase 1a only (A–E below). Phases 1b–1e not started.

**Migration `20261213205931_HealthClinicPhase1aFoundation`: generated in source, applied only to the isolated test database
`SchoolManagementDb_TestsErp` by the test fixture. NOT applied to the live `SchoolManagementDb`.** Review scripts:
`docs/erp/sql/HealthClinicPhase1aFoundation_Up_idempotent.sql` and `..._Down_idempotent.sql` (run any script with `sqlcmd -b`).

## Components

| Part | What | Where |
|---|---|---|
| A | `ClinicPermission` (25 values, blueprint numbers), `ClinicCatalog` (Nurse, School Doctor, Clinic Lead, Principal, Registrar, DPO templates), `IClinicAccess`/`ClinicAccess` | `Services/HealthClinic/ClinicAccess.cs` |
| A | Verified sign-in required (`AccountOptions.RequireAuthentication && ICurrentUser.IsVerified`); the Super Admin holds only OverviewView, AccessLogView (own sessions), SetupManage, the Permissions page and break-glass; staff hold whole-school grants only | same |
| A | `StaffAccessRule.HealthClinic = 8`; `StaffAccessSummary.HealthClinic`; sidebar entry (Super Admin: link when enabled and signed in, otherwise muted "Soon"; staff: only with a clinic permission) | `Services/Accounts/StaffAccess.cs`, `Views/Shared/_Layout.cshtml` |
| A | `HealthClinic:Enabled` / `HealthClinic:RealDataApproved` (defaults false in code; appsettings not changed); disabled = actions not selectable while routing (404; for anonymous visitors on a sign-in host, the same sign-in redirect as any unknown address); development banner while real data is not approved; `Cache-Control: no-store`, `Pragma: no-cache`, `X-Robots-Tag: noindex` | `HealthClinicOptions.cs`, `Controllers/HealthClinicControllers.cs` |
| B | `SensitiveAccessLogs`: nullable `Action` (1–6), `SubjectStudentId`, `Reason` (300), `BreakGlassSessionId`; no foreign keys; `CK_SensitiveAccessLogs_Action`; indexes `IX_SensitiveAccessLogs_Module_Subject_At`, `IX_SensitiveAccessLogs_BreakGlass` (filtered), `IX_SensitiveAccessLogs_Module_At` (INCLUDE Action, Actor) | `Entities/Erp.cs`, `Data/SchoolDbContext.Erp.cs` |
| B | Logger overload (8 arguments); the 4-argument method and every Student Affairs caller unchanged; `SaveChangesAsync` behaviour unchanged (O1) | `Services/Erp/ErpFoundation.cs` |
| B | `ClinicAccessRecorder`: refuses to log while unsaved changes are pending outside an explicit transaction | `Services/HealthClinic/BreakGlass.cs` |
| B | Read-only access log page `/clinic/access-log` (filters: student, user, action, dates, session; break-glass sessions with review) | `ClinicAccessLogService`, `Views/HealthClinic/AccessLog.cshtml` |
| C | `HealthBreakGlassSession` table; `/clinic/break-glass/{studentId}`, `/clinic/break-glass/sessions/{id}` (+ `/end`, `/review`) | `Entities/HealthClinic.cs`, `Data/SchoolDbContext.HealthClinic.cs`, `BreakGlass.cs` |
| D | `ClinicFieldCipher` (AES-256-GCM, `v{n}:` + base64(nonce‖ciphertext‖tag), associated data = table, column, row key and key version), `ClinicFileCipher` (chunked, per-chunk nonce and tag, header + index + last-chunk flag bound, SHA-256 verified), `EncryptedClinicFileStore` (`Storage:ClinicFiles`, default App_Data/clinic-files), `DevelopmentClinicKeyRing`, `InMemoryClinicKeyRing` (tests), `HealthClinicStartup.Validate` | `Services/HealthClinic/ClinicCrypto.cs`, `HealthClinicOptions.cs` |
| E | `ConsentPurpose` 6 HealthDataProcessing, 7 StandingMedication, 8 Vaccination (reserved); `ValidFrom`, `ValidUntil`, `Scope`; `CK_GuardianConsents_Purpose` 1–8, `_Scope`, `_ScopePurpose`, `_Validity`; `ConsentScopes` (exactly ClinicRecords, EmergencyCard, StaffSafetyNotices); `ConsentPurposeOwnership` | `Entities/StudentAffairsCompliance.cs`, `Services/HealthClinic/ConsentScopes.cs` |
| E | Student Affairs kept to purposes 1–5 (blueprint §4 C2/D2): `ConsentLabels.Purposes` = owned 1–5, queries filtered, record/form/revoke/open refuse 6–8 | `Services/StudentAffairs/ConsentService.cs` |

## Decisions taken during implementation (for review)

1. **Scope constraint strengthened.** The blueprint's `CK_GuardianConsents_Scope` accepted `''` and accented letters (`é`) under the
   database's case- and accent-insensitive collation (`SQL_Latin1_General_CP1_CI_AS`). Implemented as
   `[Scope] IS NULL OR ([Scope] <> N'' AND [Scope] COLLATE Latin1_General_BIN2 NOT LIKE '%[^A-Za-z;]%' AND [Scope] NOT LIKE ';%' AND [Scope] NOT LIKE '%;' AND [Scope] NOT LIKE '%;;%')`.
   Stricter only; same intent.
2. **Down migration** refuses (THROW 50001, nothing dropped) when any Phase 1a data exists: a break-glass session, any value in
   the four new log columns, a consent with purpose above 5, or any scope or validity date. Stricter than the blueprint's
   "restore 1–5 only if no purpose is above 5".
3. **Break-glass end at sign-out** (blueprint §6.2 item 3) is not implemented: it needs a hook in the sign-in code, which this
   phase may not change. Sessions still end by the user or at expiry (30 minutes).
4. **In-app notice** is derived from the session rows (`NotificationCreatedAt`) and shown on the clinic Overview to AccessLogView
   and MedicationsAuthorize holders (pending sessions) and to the Super Admin (own sessions). There is no notification table
   or e-mail (O16).
5. **Review** is by a staff AccessLogView holder only; the Super Admin never reviews, and the account that used a session cannot
   review it.
6. **Individual account policy:** `NoIndividualAccountsYet` answers false for every account (O15/G15); the shared Super Admin
   account is therefore recorded with `ActorIsIndividual = false`.
7. **Development key:** default folder `%LOCALAPPDATA%\THRYD\HealthClinic\dev-keys` (setting `HealthClinic:DevelopmentKeyDirectory`),
   created only the first time encryption is used; refused inside the application folder or its repository. Nothing in the
   running application encrypts yet, so no key file was created by this work.

## Not done (by scope)

Phases 1b–1e; personal Super Admin accounts; production key ring and Data Protection changes; real-data activation; legal / DPO
gates; clinic consent screens; StaffNotice. Gates G1–G15 and open items O1–O20 remain as in the blueprint.
