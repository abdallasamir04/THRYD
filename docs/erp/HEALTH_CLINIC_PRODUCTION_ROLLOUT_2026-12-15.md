# Health & Clinic: production integration and live migration record (15 December 2026)

> **Superseded in part (18 Dec 2026):** Health & Clinic no longer uses field or file encryption, key rings, certificates, `RealDataApproved`, `SyntheticDataOnly` or a records lock; clinic records are stored like every other module's and reached through sign-in, permissions, consent and the access log. Current record: `docs/erp/HEALTH_CLINIC_NO_ENCRYPTION_2026-12-18.md`.

**Authorisation:** the owner's "Full authorization — THRYD Health & Clinic production integration" (15 Dec 2026). It covers:
- integrating Phases 1a–1e into the main application;
- the production schema rollout, with the mandatory sequence: inspect, backup, verify, restore, rehearse, verify modules,
  rollback rehearsal, apply, verify.

Real medical data stays blocked (`RealDataApproved=false`, gates G1–G15 open).

**Workspace:** `E:\noo\_thryd_rehearsal\HealthClinic_20261215\`. It holds:
- `scripts\`: every script used;
- `reports\`: rehearsal logs, snapshots, verification results and screenshots;
- `live\`: the live logs, snapshots and backups.

No Git command was run.

## 1. Outcome

| | Result |
|---|---|
| **Deployed** | Phases 1a–1e are part of the main THRYD application (this repository's single web project). There is no separate demo application. `clinic-dev` remains as the isolated synthetic test environment. |
| **Migrated** | `SchoolManagementDb` went from 58 to **62** migrations: `20261213205931_HealthClinicPhase1aFoundation`, `20261213221647_HealthClinicPhase1bRecords`, `20261214043448_HealthClinicPhase1cVisits`, `20261214050628_HealthClinicPhase1dCare`. Applied at 00:53 on 15 Dec 2026 (EF 9.0.20). |
| **Enabled** | `HealthClinic:Enabled=true`. Health & Clinic is a School Administration sidebar link to `/clinic`; the "Off" / "Soon" placeholders are gone while it is on. |
| **Locked** | Clinical records. `RealDataApproved=false` and the live database is not synthetic, so only Overview, Settings, Access log and Permissions open. No clinic key is loaded. |
| **Legally blocked** | Real medical data: G1–G15. See `HEALTH_CLINIC_PRODUCTION_READINESS_CHECKLIST.md`. |
| Existing data | Unchanged: 160 of 162 existing tables are identical, and the other two changed only as designed (§5). No record was deleted or overwritten. |

## 2. Code integrated (main application)

| Change | Files |
|---|---|
| **Records-locked mode.** `HealthClinicOptions.SyntheticDataOnly` (default false) and `RecordsLocked = !RealDataApproved && !SyntheticDataOnly`. While locked, `ClinicAccess` answers only Overview (1), Access log (75) and Setup (80); every other permission is refused with a clear message, whatever is granted. Break-glass start and open, staff notices and clinic presence chips are unavailable. The banner and overview say records are locked (no development banner). | `Services/HealthClinic/HealthClinicOptions.cs`, `ClinicAccess.cs`, `BreakGlass.cs`, `HealthNotices.cs`, `ClinicVisits.cs` (presence), `Controllers/HealthClinicControllers.cs`, `Views/HealthClinic/_Head.cshtml`, `Index.cshtml` |
| **Key ring choice.** A configured `HealthClinic:KeyRing` gives the production key ring. Otherwise a synthetic database gets the development key. Otherwise no key at all (`UnavailableClinicKeyRing`): nothing is created on disk, and every encrypt or decrypt fails. | `Services/HealthClinic/ClinicKeyRings.cs`, `Program.cs` |
| **Production clinic key ring** (D14 Part 2): certificate-wrapped (RSA-OAEP-SHA256, at least 3,072 bits), versioned AES-256 keys, key check, rotation. The `clinic-keyring status|init|rotate` command never touches the database. **No production key was generated**: custody is the owner's decision (G6). | `ClinicKeyRings.cs` |
| **Data Protection key ring** (D14 Part 1): opt-in through `DataProtection:KeyDirectory`. Application name THRYD, certificate or DPAPI protection, folder outside the site. **Not switched on** (H-1 to H-5). | `Services/DataProtectionSetup.cs`, `Program.cs` |
| **Individual Super Admin identity** (O15): `LinkedPersonSuperAdminPolicy` replaces `NoIndividualAccountsYet`. The shared account is never individual. | `HealthClinicOptions.cs`, `Program.cs` |
| **Startup guards.** Refuses to start: with SyntheticDataOnly on a non-synthetic database name (including rehearsal copies of live); with both modes on; with real data approved but no production key ring; with a configured key ring that cannot be unwrapped. Also refuses with the module on and migrations pending (from 14 Dec). | `HealthClinicOptions.cs` |
| **Configuration.** `appsettings.json` gains `"HealthClinic": { "Enabled": true, "RealDataApproved": false }`; sign-in and `MigrateOnStartup=false` are unchanged. The `clinic-dev` profile gains `HealthClinic__SyntheticDataOnly=true`; `http`/`https` are unchanged. | `appsettings.json`, `Properties/launchSettings.json` |
| **Tests.** New `HealthClinicProductionTests` (9 facts). The fixture declares its own synthetic test database. Service-level clinic tests opt in to synthetic mode. The module-off tests use an explicit off host. The production DI test expects the new policy. | `tests/SchoolManagement.Tests/*` |

Unchanged:
- permissions (no permission 57);
- consent purposes and scopes;
- medication stock (none) and the Daily Clinic Checklist (none);
- Student Affairs, Attendance, Floor Management and Incidents code paths, except the read guards on clinic-only display;
- every Phase 1a/1b protection;
- decisions O8, O20 and the single clinic area.

## 3. Production migration history (step 1–2)

- Live before: 58 rows, latest `20261213143831_StudentAffairsP1Compliance`. No migration on live is missing from the code.
- Pending in the code: **exactly the four Health & Clinic migrations**. Nothing else was applied.
- Review SQL, identical statement for statement to the reviewed per-migration files:
  - `docs/erp/sql/HealthClinic_1a_1d_Up_idempotent.sql`;
  - `docs/erp/sql/HealthClinic_1d_1a_Down_idempotent.sql`.

## 4. Backups (copy-only, CHECKSUM, NOINIT, new names, RESTORE VERIFYONLY valid, both copies identical)

| Backup | When | SHA-256 | Locations |
|---|---|---|---|
| `SchoolManagementDb_PreHealthClinicRehearsal_20261215_002851.bak` (77,721,600 bytes) | 00:28:51 | `986D8F55B0A117AB05656C35C2D738F63F3D73C54204996B25043AC1DC092FF5` | instance `Backup` folder + workspace `backup\` |
| `SchoolManagementDb_PreHealthClinicLive_20261215_005223.bak` (77,721,600) | 00:52:23, just before the migration | `BA9318A51F1CE4313E92C4426FD5B2F982346FB7EFECA7DC2176D6EC4D867A63` | `Backup` folder + workspace `live\` |
| `SchoolManagementDb_PostHealthClinicLive_20261215_005416.bak` (77,721,600) | 00:54:16, after the migration (**latest state**) | `798D7BB2E7CF0E1C97E4BB1E61F344D61E5C3B40A7CC1693489B31AE7D144BC2` | `Backup` folder + workspace `live\` |

Headers checked: `IsCopyOnly=1`, `HasBackupChecksums=1`, `IsDamaged=0`. Restorability was proven by two restores with CHECKDB clean. Uploaded files under `App_Data` are not in `.bak` files (no clinic files exist).

## 5. Rehearsal (steps 5–7) on `SchoolManagementDb_Rehearsal_HealthClinic`

1. **Restore:** no REPLACE, CHECKDB clean. The copy was identical to live, table by table (162 tables, rows and checksums) and in schema.
2. **Migration:** one start of the final build with `--Database:MigrateOnStartup=true`, the writing background jobs off. It applied 1a, 1b, 1c and 1d in order; the app then started with the clinic on, and its schema check passed. History: 62.
3. **Schema:**
   - added: 605 lines (16 new tables; 395 columns, 89 indexes, 82 checks, 39 FKs);
   - removed: 1 line, the old consent purpose CHECK (1–5), replaced by 1–8 with the scope and validity checks;
   - on existing tables only nullable columns were added: GuardianConsents `Scope`, `ValidFrom`, `ValidUntil`; SensitiveAccessLogs `Action`, `Reason`, `SubjectStudentId`, `BreakGlassSessionId` (+3 indexes); StudentDocumentTypes `IsHealthDocument`.
4. **Data:**
   - 160 of 162 tables unchanged;
   - `__EFMigrationsHistory` 58 → 62;
   - `StudentDocumentTypes`: the original columns of all 14 rows are identical (checksum 159667542 before and after), and `IsHealthDocument` is NULL for all 14 (O11, no backfill);
   - the 16 new tables are empty.
5. **Modules (Administration mode, live settings), 42 results, 0 failures:**
   - a synthetic guardian was linked to a real student of the copy;
   - a Student Affairs consent was recorded on the migrated GuardianConsents (new columns NULL);
   - the Student Affairs consents page shows purposes 1–5 only, and the purpose-6 form is 404;
   - viewing consents wrote SensitiveAccessLogs rows through the unchanged legacy call (new columns NULL);
   - a document upload for an unclassified type is refused with the clinic message (fail closed, O11);
   - 35 navigation pages with no server or script errors;
   - the clinic refuses the sign-in-off mode (403).
6. **Signed-in live configuration, 56 results, 0 failures:**
   - the Super Admin signs in, and the sidebar links to `/clinic`;
   - the overview opens with the records-locked banner and no development banner;
   - Settings, Permissions and Access log return 200;
   - board, visits, students, medications, injuries, sick leave, reports, daily log, emergency card and break-glass all return 403;
   - classifying a document type works while locked, and the Student Affairs upload is then accepted;
   - 12 affected pages at 375, 768 and 1366 px: all 200, no horizontal overflow, no script errors.
7. **Log:** no `fail` or `crit` entries.

The copy's Super Admin was given a random password for the check (copy only; it was never printed). The live account was not touched.

## 6. Rollback and recovery rehearsal (step 8) on `SchoolManagementDb_Rehearsal_HealthClinicRollback`

| Check | Result |
|---|---|
| Restore the same backup, migrate by app start | 58 → 62 |
| **Rollback guard:** one document type classified, then the Down script | **Refused** (THROW 50002, exit 1). History 62, schema unchanged, no open transaction: the whole Down ran as one transaction |
| Classification cleared, Down script | Exit 0; history 58; **schema and data identical to before the migration** (file hashes equal) |
| Idempotent Up script with `sqlcmd -I` | Exit 0; history 62; schema identical to the app-migrated rehearsal. A second run is a no-op. Down and Up again both succeed |
| CHECKDB | Clean |

**Finding:** sqlcmd's default `QUOTED_IDENTIFIER OFF` makes the Up script fail on its filtered indexes (Msg 1934). It fails before any change, because the script runs in one transaction. **Always run these scripts with `sqlcmd -I`.**

## 7. Live migration (steps 9–10)

- **Pre-checks:**
  - CHECKDB clean;
  - live data and schema identical to the rehearsed starting point;
  - no other session and no THRYD process;
  - the connection string equals the verified one;
  - history 58, and pending exactly the four.
- **Method:** `scripts\10_live_migrate.ps1`, one start of the final build with the flag. It refuses on any mismatch.
- **Log** (`live\L04_live_migration_run.log`): the four "Applying migration" lines in order, then "Application started". No warning or error apart from the flag notice.
- **Verification:**
  - history 62 (list in `live\L05_history_after.txt`);
  - the schema is **identical** to the rehearsal's migrated schema;
  - the data comparison equals the rehearsal's (160/162 unchanged; StudentDocumentTypes' original columns identical; new tables empty);
  - CHECKDB is clean after the migration.
- **Normal start** (no flag, live `appsettings.json`):
  - "Automatic database migrations are off";
  - the Health & Clinic schema check passed;
  - the sign-in page returned 200 and an anonymous `/clinic` was sent to sign-in;
  - no `fail` or `crit` entries;
  - live data was unchanged by the start;
  - the development key file (from 14 Dec) was not accessed.
- **Left running:** nothing. No sessions are open.

## 8. Recovery instructions (production)

Use the least invasive option that fits. Back up first, and never run anything against the wrong database: check `DB_NAME()`.

1. **Turn the module off (no data change):** set `HealthClinic:Enabled=false` and restart.
   - Every `/clinic` address becomes 404.
   - Attendance stops reading excuses.
   - The schema stays, which the current code needs: Student Affairs and the access log use the new columns.
2. **Schema rollback (only while no clinic data and no classification exist):**
   1. Stop THRYD.
   2. Take a verified copy-only backup.
   3. Run `docs/erp/sql/HealthClinic_1d_1a_Down_idempotent.sql` with `sqlcmd -S . -E -I -b -d SchoolManagementDb -i <file>`.
   4. Deploy a build without the clinic code (the source before 14 Dec): **the current source does not run on the rolled-back schema.**
   - The script refuses (THROW 50001–50004) and changes nothing if any clinic data, health consent, break-glass session, access-log detail or document classification exists. That is deliberate: such data is never dropped.
3. **Full recovery to before the migration:**
   1. Stop THRYD.
   2. Take a backup of the current state.
   3. `RESTORE DATABASE [SchoolManagementDb] FROM DISK = N'…\SchoolManagementDb_PreHealthClinicLive_20261215_005223.bak' WITH CHECKSUM, REPLACE`, after RESTORE VERIFYONLY and a SHA-256 check against §4.
   - Anything recorded after 00:52 on 15 Dec is lost unless it is re-entered.
   - Rehearse the restore on a copy first, as done here.
4. **Re-applying** after a rollback: one start with `--Database:MigrateOnStartup=true` (the rehearsed method), or the Up script with `sqlcmd -I`.

## 9. Tests and checks

- **Build:** `dotnet build` succeeded, with the existing warnings only.
- **Full suite:** **1,109 / 1,109 passed**, 0 failed, 13 min 12 s, on `SchoolManagementDb_TestsErp`, before the live migration (`reports\09_full_suite.log`). It includes:
  - Health & Clinic: 115 tests, including the 9 new production tests;
  - the Student Affairs, Attendance, Floor Management and Incident suites.
- **Note:** a clinic print test failed once at 00:25 Cairo time, because its synthetic visit "40 minutes ago" fell on the previous school day. It is an existing time-of-day sensitivity in that test, not a product defect. It passed in the full run.
- **Browser checks:** §5 (rehearsal copy, live configuration), plus `clinic-dev`:
  - 12/12 on the synthetic database, with records open under the development key and the development banner shown;
  - board, visits, daily log, medications, injuries, sick leave, reports and student pages: 200;
  - emergency-card PDF valid.

## 10. Left in place

- **Rehearsal databases** (real data copies, keep until the owner decides; ~0.55 GB each on E:):
  - `SchoolManagementDb_Rehearsal_HealthClinic` (synthetic Student Affairs rows, one classified type, one test upload);
  - `SchoolManagementDb_Rehearsal_HealthClinicRollback` (migrated, no extra rows).
- **Backups** as listed in §4. None was deleted.
