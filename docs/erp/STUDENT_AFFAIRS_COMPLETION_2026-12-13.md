# Student Affairs completion (2026-12-13)

Guardianship, legal evidence, duplicate review, completeness, data-quality figures and the finance placeholder, built
into THRYD's existing Student Affairs module (no second module), and a readability pass on the shared design layer.
Source of the concepts: the Student Affairs Lab (`E:\noo\THRYD-StudentAffairs-Lab`, synthetic data, Phase 1). **No Lab
code, migration or data was copied**: the THRYD code was rewritten against THRYD's entities, permissions and services.

**Database status: `20261212232433_StudentAffairsGuardianship` was rehearsed and then applied to `SchoolManagementDb`
(live) on 2026-12-13 at 06:33 with the owner's approval** (one start with `--Database:MigrateOnStartup=true`, after a
verified copy-only backup). Existing data unchanged (154 of 155 tables identical; only the migration history row added).
Since 2026-12-13 a missing `Database:MigrateOnStartup` setting defaults to false (`Data/StartupMigrations.cs`), and
`appsettings.json` sets it to false. Record: `E:\noo\_thryd_rehearsal\StudentAffairsGuardianship_20261213\reports\`.

**Found during this work (read-only check, 2026-12-13):** the earlier migration `20261211213936_StudentAffairsFoundation`
*is* applied to the live database. Its 16 tables were created on 2026-12-12 at 16:16:42 and are all empty (0 guardians,
0 registrations); no existing table or row was changed. No command of this work or of the Lab work did it. The time
matches a normal start of the app, which applied pending migrations automatically. The live `__EFMigrationsHistory`
ends at `StudentAffairsFoundation`.

## 1. Comparison matrix (Phase A)

Classification: **THRYD** = already in THRYD · **Lab-only** · **Partial** · **Adapt** = requires adaptation · **New DB** =
requires new database structure · **Decision** = blocked by a decision · **N/A**. "Now" = state after this work.

| Feature | Lab evidence | THRYD before (evidence) | Class | Now |
|---|---|---|---|---|
| Guardian record, one per person | `Guardian` (LD-03 phone nullable) | `Entities/StudentAffairs.cs` `Guardian` (phone required) | THRYD | Kept THRYD's rule (phone required) |
| Relationship, primary contact, custody, pickup, restriction note, emergency order, lives-with | `StudentGuardian` | `StudentGuardian` + `GuardianService.SaveLinkAsync` | THRYD | Unchanged rules |
| Legal guardian (yes / no / not recorded) | LD-16 `IsLegalGuardian` | — | New DB | `StudentGuardians.IsLegalGuardian bit NULL` |
| Educational guardianship + review date | LD-04 | — | New DB | `HasEducationalGuardianship`, `EducationalGuardianshipReviewOn` |
| Pickup restriction end date | LD-04 `PickupRestrictionValidUntil` | — | New DB | Column added; a past date is flagged for review, the restriction is **not** lifted automatically |
| Ended links with reason | LD-16 `EndedReason` | `EndedAt/EndedBy` only, ended by a confirm button | Partial → New DB | Reason required (prompt), stored |
| Relationship history | ended links kept | ended links kept | THRYD | Unchanged; merge moves ended links too |
| Passport for foreign guardians | LD-15 | — | New DB | `Guardians.PassportNumber` (restricted, masked like the NID) |
| Optimistic concurrency on guardians / links | LD-15/16 `RowVersion` | — | New DB | `RowVersion` on `Guardians`, `StudentGuardians`, new tables |
| Legal evidence register | LD-17 (copy = `StudentDocuments` row, LD-19 types) | — | Adapt + New DB | Own table `GuardianLegalEvidence` with its own copy (THRYD's student document store, SHA-256), no new document types |
| Evidence states | Submitted / Verified / Rejected / Withdrawn | — | Adapt | Uploaded / Pending review / Reviewed / Rejected / Withdrawn; Expired computed |
| Custody / guardianship pointer to evidence (`CustodyDocumentId` …) | LD-04 | — | Decision | Not transferred: which evidence is legally sufficient is a legal policy the school has not given |
| Duplicate detection with reasons | `GuardianMatching` | Phone match at link time only | Lab-only → Adapt | `Services/StudentAffairs/GuardianMatching.cs` |
| Duplicate review (reject / approve) and transactional merge | Phase 1 | — | New DB | `GuardianDuplicateProposals`, `GuardianDuplicateService` |
| Data-quality issue list | `DataQuality.cs` (severity per issue) | `RecordGaps` (5 mandatory flags) | Partial → Adapt | `StudentCompleteness` with levels (Mandatory / Recommended / Optional / N/A), configurable |
| Missing-document states and follow-up | — (Lab used document statuses) | Not received / Submitted / Verified / Rejected / Waived | Partial → New DB | `StudentDocumentFollowUps` (Not provided / Pending, responsible department or staff, due date, contact, notes) |
| Document level (recommended) and responsible department | — | `IsRequired`, `RequiredForAdmission`, `TracksExpiry` | Partial → New DB | `StudentDocumentTypes.IsRecommended`, `ResponsibleDepartment` |
| Applicant age on a reference date | LD-08 year boundaries | — | Adapt + Decision | Setting `StudentAffairs.Admissions.AgeReferenceDate` (MM-dd), year from the earliest quarter start; "awaiting policy configuration" until set |
| Consents, inclusion, readmissions, absence excuses | LD-10 | — | New DB + Decision | Not transferred (gap analysis Phase 2+, awaiting approval) |
| Explicit grade / section columns, academic year dates | LD-02, LD-08 | Derived from class name; quarters | N/A | THRYD's derivation kept |
| Withdrawal destination / ministry decision number | LD-07 | — | Decision | Not transferred |
| Finance status / clearance | Clearance department rows only | No Finance module (`ErpModule.Finance = 5` only) | Decision | Read-only placeholder (§6) |
| Personas, Lab metadata tables | LD-12/13 | Identity + `ModuleAccessGrants` | N/A | Never integrated |
| Lab permissions 201–207 | LD-20 | `GuardiansManage` 31 | Adapt | THRYD ids 32–36 (§3) mapped into THRYD's templates |

## 2. What changed in the database (migration `StudentAffairsGuardianship`)

SQL: `docs/erp/sql/StudentAffairsGuardianship.sql` (script from `StudentAffairsFoundation` to this migration).

| Table | Change |
|---|---|
| `Guardians` | + `PassportNumber nvarchar(20) NULL`, `MergedIntoGuardianId int NULL` (self FK, NO ACTION), `MergedAt datetime2 NULL`, `MergedBy nvarchar(150) NULL`, `RowVersion rowversion` |
| `StudentGuardians` | + `IsLegalGuardian bit NULL`, `HasEducationalGuardianship bit NOT NULL DEFAULT 0`, `EducationalGuardianshipReviewOn date NULL`, `PickupRestrictionValidUntil date NULL`, `EndedReason nvarchar(300) NULL`, `UpdatedBy nvarchar(150) NULL`, `RowVersion rowversion` |
| `StudentDocumentTypes` | + `IsRecommended bit NOT NULL DEFAULT 0`, `ResponsibleDepartment nvarchar(100) NULL`; `UPDATE` of the 8 seeded rows to the same defaults (EF seed bookkeeping; changes no value) |
| `GuardianLegalEvidence` (new) | evidence register; check constraints on kind 1–5, status 1–5, expiry ≥ effective date (the service also refuses a future issue date) |
| `GuardianLegalEvidenceStudents` (new) | evidence ↔ students; cascade only from the evidence row |
| `GuardianDuplicateProposals` (new) | A < B check; unique filtered index on (A, B) where Status = Pending |
| `StudentDocumentFollowUps` (new) | unique (StudentId, TypeId); FKs to Students, StudentDocumentTypes, StaffMembers (NO ACTION) |

**Backward compatibility:** `Up()` only adds nullable columns, defaulted bit columns, `rowversion` columns (SQL Server
fills them for existing rows), new tables and indexes. No existing column is altered or dropped; no existing value
changes. `Down()` drops only what `Up()` added. The migration depends on `20261211213936_StudentAffairsFoundation`, which
is already on the live database (empty tables, see the top of this document).

**Delete behaviour:** all new FKs to existing tables are NO ACTION (the same as the Foundation tables). `StudentService.
DeleteAsync` now refuses, with a message, to delete a student who has a Student Affairs file (registration details,
guardian links, documents, follow-ups, evidence, requests, certificates, applications); before, the database would have
refused with an error page.

**Rehearsal (done 2026-12-13):** `SchoolManagementDb_Rehearsal_StudentAffairsGuardianship` (restored from a verified
copy-only backup in `E:\noo\_thryd_rehearsal\StudentAffairsGuardianship_20261213\`): existing tables unchanged, schema equal
to the test database, workflows passed. Live applied the same day; workflows re-checked on a restored post-migration copy
(`SchoolManagementDb_Verify_StudentAffairsGuardianship`), never with test rows on live.

## 3. Permissions

New: `DuplicatesReview 32`, `GuardiansMerge 33`, `EvidenceView 34`, `EvidenceManage 35`, `EvidenceReview 36`. Templates
(definitions only; nobody is assigned): Registrar += 32, 34, 35; Student Affairs Head += 32–36. Evidence copies and
details opened are written to the sensitive-access log. Evidence may cover only students currently linked to the
guardian and within the person's stage reach; managing it needs every covered student in reach.

## 4. Formulas (all in `StudentAffairsCalculations.cs` / `StudentAffairsIndicators.cs`, shown on /student-affairs/data-quality)

| Figure | Formula | Source | Null handling |
|---|---|---|---|
| Percent (all rates) | part ÷ whole × 100, 1 decimal, half away from zero | — | null when whole ≤ 0 or part < 0 → "Not available" |
| Records complete | students whose mandatory items are all satisfied ÷ active students in reach | completeness | null with no active student |
| Incomplete records | active students with ≥ 1 mandatory item missing | completeness | count (0 when none) |
| Missing / pending / expired documents | students with ≥ 1 counted document in that state | documents + follow-ups | count |
| No primary / educational / emergency | students with a current guardian but no such link | guardian links | not counted for students without any guardian (counted once as "No guardian") |
| Evidence awaiting review / expired / no copy | open evidence in that state | evidence | count |
| Evidence expiring | open evidence with expiry in [today, today + window] | evidence + setting | unavailable until the window is set ("awaiting policy configuration") |
| Applications in progress | Applied … Offered / Waitlisted | applications | count |
| Application → enrolment | enrolled ÷ applications past inquiry, latest year with applications | applications | null with no application |
| Inquiry → application | applications ÷ (inquiries + applications), same year | applications | null with none |
| Applicant age | completed years and months on the reference date (29 Feb birthdays on 28 Feb) | birth date + setting + quarter dates | "awaiting policy configuration" / "not available" with the reason |
| Withdrawal rate | completed in the year ÷ (active now + completed in the year) | withdrawals, quarters | unavailable when any quarter date of the year is missing |
| Attendance follow-ups | Open + Follow-up alerts in reach | AttendanceAlerts | count |
| Money (when Finance exists) | 2 decimals, `MidpointRounding.AwayFromZero` | `MoneyRules` | — |

No threshold, legal rule or default policy value is assumed: every policy value is a Settings key and empty by default.

## 5. Completeness rules

Default levels (changeable in Settings → Data quality): Mandatory: Arabic name, national ID **or** passport (one item),
nationality, gender, date of birth, a current guardian. Recommended: primary contact, educational guardian, emergency
contact (not applicable while there is no guardian, so that gap is counted once). Optional: place of birth, previous
school, admission date. Document types: Required = Mandatory, Recommended, otherwise Optional. A document counts while it
awaits verification or is verified and not expired. Each missing item links to the screen that fixes it.

## 6. Finance boundary

THRYD has no Finance module. Student Affairs shows a read-only status from `IStudentFinanceStatusSource`; the registered
`NotConfiguredFinanceStatusSource` always answers "Not configured". The interface has one read method; nothing in Student
Affairs writes fees, payments or balances. No amount was invented. When Finance is built it registers its own source.

## 7. Unresolved decisions (owner / school)

1. ~~Rehearsal location~~ and 2. ~~applying `StudentAffairsGuardianship` to live~~: both done 2026-12-13 (owner approved).
   The Foundation tables created on 12 Dec stay (still empty).
3. Which document types are Required or Recommended, and which department collects each.
4. Legal-evidence expiry warning window (days) and the admission age reference date.
5. Whether reviewed evidence should ever set custody / guardianship flags automatically (not done: legal policy).
6. Consents, inclusion, readmissions, absence excuses, ministry exit fields (Lab-only; need approval and new tables).
