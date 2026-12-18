# School Administration clean-up and the School Policies module (17 Dec 2026)

Owner directive (17 Dec 2026): remove School QA and the "Coming next" sidebar group, order School Administration as Health &
Clinic, Student Affairs, School Policies, Inventory & Assets, Finance, and build a working School Policies module (add, edit,
view, publish / unpublish, archive, search, filter by category, dates, status, responsible staff, attachments). No Git
operation was used. Inventory & Assets and Finance were not built.

## 1. Sidebar

| Before | After |
|---|---|
| School Administration: School Policies (Soon), Health & Clinic, Inventory & Assets (Soon), Student Affairs, Finance (Soon) | Health & Clinic, Student Affairs, **School Policies** (working link), then Inventory & Assets and Finance (Soon, no link) together below a dashed divider |
| Coming next: School QA (Soon) | Removed: heading, collapse control, list |

School QA was only a sidebar entry. It had no route, controller, table, data or permission, so nothing else was removed.
Signed-in staff also see School Policies in their own "You" group, after Discipline Policy, because every staff member reads
published policies.

## 2. What the module does

`/school-policies` (controller `SchoolPoliciesController`, service `SchoolPolicyService`):

- **List**:
  - figures (Published, Drafts, Review due within 30 days or overdue, Archived), for people who manage policies;
  - a category bar with counts;
  - search over title, reference, summary and the full text;
  - filters for status and review due (managers), and a sort order (recently updated, title, review date);
  - the table shows policy, category, status, effective/review dates, responsible staff member and last updated. Below
    1024px it becomes labelled blocks, on phones one field per line.
- **Details**: a clean reading page with the summary and the full text, a Details panel (category, status, dates,
  responsible, published / created / last updated with who, revision), attachments, and the history for managers.
- **Add / edit**: title, category (or a new one typed in the form), summary, full text, effective date, review date and
  responsible staff member.
  - Saving creates a **Draft** with reference `POL-YYYY-NNNN` (the shared serial numbers).
  - Every edit increases the revision.
  - A change made on a stale page is refused (row version) instead of overwriting someone else's change.
- **Life cycle**:
  - Draft → Published needs the effective date (also a database check);
  - Published → Draft (Unpublish);
  - Draft or Published → Archived;
  - Archived → Draft (Restore).
  - An archived policy is not edited or published.
  - Nothing is ever deleted.
- **Attachments** (reuse of the task-attachment rules):
  - PDF, Word, Excel, PowerPoint or PNG/JPG, up to 15 MB, at most 10 per policy;
  - the file's bytes must match its type, and Office files with macros are refused;
  - files are stored under a random 32-hex name outside `wwwroot` (`Storage:PolicyFiles`, default `App_Data/policy-files`), with a SHA-256;
  - files are served with `nosniff`, and only for a policy the person may see;
  - removing a file keeps its record.
- **Categories**: add, rename, remove only when no policy uses it. No categories are seeded on live: the school creates its own.
- **Text formatting**: plain text, always HTML-encoded. A line starting `#` / `##` is a heading, `-` a bullet, `1.` a
  numbered item, and a blank line starts a new paragraph. No HTML is stored or executed.
- **Audit**: every create, edit, publish, unpublish, archive, restore, attachment and category change goes to the shared
  `ModuleActivities` log (module School Policies), with who and when. It is shown as the policy's history.

## 3. Permissions (reuse of the ERP module grants)

| Permission | Allows |
|---|---|
| View all policies | See draft and archived policies with their history |
| Add and edit policies | Add and edit policies, attachments and categories |
| Publish policies | Publish and unpublish |
| Archive policies | Archive and restore |

- The verified **Super Admin** holds all four automatically (`ModuleAccess`).
- Every other account holds only what the Super Admin gives on **School Policies → Permissions**: to a named staff member,
  a position or a role type, whole school. Each grant and revoke is audited, and revoked rows are kept. Nobody else can grant.
- **Every signed-in staff account reads published policies** (`StaffAccessRule.Self`). Drafts and archived policies answer
  404 to readers. Management pages answer 403 without the permission. Student accounts and anonymous visitors cannot open
  the module.
- Owner decision (17 Dec 2026): every signed-in staff member reads published policies (no per-policy audience).

## 4. Database migration `20261217045129_SchoolPoliciesModule`

- Purely additive: 3 new tables `SchoolPolicyCategories`, `SchoolPolicies`, `SchoolPolicyAttachments`, with 11 indexes, 3 foreign keys (Restrict), 5 check constraints and one default.
- Nothing on the existing 204 tables changes.
- `Down` drops the three tables only while they are empty. Once any policy, category or attachment exists it refuses with
  THROW 50007 and changes nothing: roll back by restoring the pre-migration backup.
- Review SQL: `docs/erp/sql/SchoolPoliciesModule_Up_idempotent.sql` and `..._Down_idempotent.sql` (run with `sqlcmd -I`).

### Rehearsal (17 Dec 2026, 07:00–07:03, workspace `E:\noo\_thryd_rehearsal\SchoolPolicies_20261217\rehearsal`)

| Step | Result |
|---|---|
| R02 copy-only backup of live, CHECKSUM, `RESTORE VERIFYONLY` | `SchoolManagementDb_PrePoliciesRehearsal_20261217_070012.bak`, 84,013,056 bytes, SHA-256 `57DC44E7…EBDE27`, copy identical, valid |
| R03 restore to `SchoolManagementDb_Rehearsal_Policies20261217` + DBCC CHECKDB | ONLINE, no errors |
| R05 one start with `--Database:MigrateOnStartup=true` (the production method; refuses unless history = 64 / HealthClinicPhase2ClinicDay and the only pending migration is SchoolPoliciesModule) | `Applying migration '20261217045129_SchoolPoliciesModule'`; history 65 |
| R06 data + schema compared with an untouched restore of the same backup | 204 existing tables unchanged (rows and checksums), 3 new empty tables, 0 schema lines removed, 0 added on existing tables |
| R07 rollback with the Down script (empty tables) | history 64, schema and data identical to the untouched copy |
| R08 Up script again, then once more | applied, then idempotent no-op; history 65 |
| R09 guard: one category inserted, Down run | refused: `Msg 50007 … cannot be rolled back … Nothing was changed.`; tables and history kept |
| R10 database check: published row without an effective date | refused by `CK_SchoolPolicies_PublishedHasEffectiveDate` |

The rehearsal database `SchoolManagementDb_Rehearsal_Policies20261217` is kept for inspection. The second untouched copy
was dropped after the comparison.

### Live rollout (17 Dec 2026, 07:55–08:20, owner authorization; workspace `...\SchoolPolicies_20261217\live`, scripts `20_live_rollout.ps1`, `deploy_live.ps1`)

| Step | Result |
|---|---|
| L00 pre-flight | 07:55, no THRYD process, no session on live, history 64 / `HealthClinicPhase2ClinicDay`, no School Policies table, source 65 migrations. The Up SQL regenerated from the built code is byte-identical to the rehearsed script (3 `CREATE TABLE` + 1 history row only) |
| L02 pre-migration backup | `SchoolManagementDb_PrePoliciesLive_20261217_075508.bak` (instance `Backup` folder + copy in `live\`), 84,013,056 bytes, SHA-256 `18A4B767…BB80A7F` (both copies identical), `RESTORE VERIFYONLY WITH CHECKSUM` valid |
| L02b restorable | restored into a new database + DBCC CHECKDB clean; every table's rows and checksum identical to live; that check copy was dropped afterwards (the `.bak` is kept) |
| L03 one start with `--Database:MigrateOnStartup=true` | the only migration applied: `20261217045129_SchoolPoliciesModule`; history **65** |
| L04 DBCC CHECKDB on live | clean |
| L05 compare | 204 existing tables: 203 unchanged in rows and checksums, `__EFMigrationsHistory` +1 row; 3 new empty tables; schema: 0 lines removed, 0 added on existing tables; the 55 added lines (35 columns, 11 indexes, 3 FKs, 5 checks, 1 default) are identical to the rehearsal's |
| D03 post-migration backup | `SchoolManagementDb_PostPoliciesLive_20261217_075640.bak`, SHA-256 `B8C245A9…9A6703`, valid (the current restore point) |
| D04–D07 normal live start (built exe, http://localhost:5014, live appsettings, migrations off) | started; anonymous smoke **36/36**: the module's CSS/JS and shared assets are byte-identical to the source, every School Policies route and the other modules' routes send an anonymous visitor to sign-in, six POSTs without sign-in refused, the sign-in page clean at 375/768/1366; log: no `fail:`/`crit:` (only the usual https-port notice); row counts unchanged; stopped, port 5014 free |

**Signed-in verification with the production configuration** (`verify\V02_browser.log`, **76/76**):
- **Why a copy:** the live Super Admin password is not known, and no live password was reset and no real staff member's
  credentials were used. The module also has no delete, so synthetic policies on live would stay permanently.
- **Setup:** the post-migration backup was restored into `SchoolManagementDb_Rehearsal_PoliciesVerify`, and the built app
  ran with the live `appsettings.json` on http://localhost:5099. Only the connection string, `Storage:PolicyFiles` (a
  workspace folder) and the attendance jobs (off) were overridden. On that copy only, the Super Admin and one Staff-role
  account got new random passwords, kept in files and never printed.
- **Sidebar and existing modules:** the sidebar order is correct, and 28 existing pages load with no error (Dashboard,
  Staff, Students, HR, Discipline, Classes, Timetables, Calendar, PTC, Duties, Floor, Tasks, Import/Export, Settings,
  7 Health & Clinic pages, 3 Student Affairs pages, and the staff member's own pages).
- **Super Admin:** the module starts empty (no seeded category). The Super Admin holds all four permissions with no grant
  row, and did all of the following with synthetic data:
  - create, and safe rendering of `<script>`;
  - publish refused without an effective date, then edit;
  - a forged PDF refused and a valid PDF stored in the workspace folder (never production `App_Data`);
  - publish, unpublish, archive, restore and publish again, with the history and 8+ audit rows;
  - search by title and by full text.
- **Staff member without a grant:**
  - reads the published policy and opens its attachment (nosniff), with no actions and no history;
  - gets 404 on a draft and 403 on new, edit, categories and permissions.
- **Grants given and taken away by the Super Admin:**
  - "View all" alone shows drafts but no editing.
  - "Add and edit" lets the staff member create a policy, without publish, archive or Permissions access.
  - Adding "Publish" lets them publish; adding "Archive" lets them archive.
  - After every grant is taken away the account is back to reading only, and the revoked rows are kept.
- **Anonymous:** sent to sign-in.
- **Errors:** no console errors and no 5xx responses. The app log has no `fail:`/`crit:`, only the https-port notice and one
  EF "First without OrderBy" warning that also appears in the 16 Dec Phase 2 rehearsal log, before this module existed.
- **Clean-up:** the verification copy (synthetic policies, reset test passwords) was dropped, and its synthetic files and
  password files were deleted.

### Status

- **Live (`SchoolManagementDb`) is migrated: 65 / `SchoolPoliciesModule`, School Policies tables empty** (no synthetic data
  on live; no categories seeded, by owner decision). The app is **not left running**, following the normal live procedure
  (start, smoke, stop).
- Roll back by restoring `SchoolManagementDb_PrePoliciesLive_20261217_075508.bak`; uploaded policy files are not in `.bak` files.
- Kept: `SchoolManagementDb_Rehearsal_Policies20261217` (owner decision: temporarily).
- ClinicDev is migrated (65, tables empty).
- Owner decisions (17 Dec 2026): every signed-in staff member reads published policies; no predefined categories; the top
  bar's wrapping of long titles is out of scope.

## 5. Verification

- Build: full solution, 0 errors, 0 warnings.
- New tests `SchoolPoliciesTests` (12):
  - the sidebar order without School QA or "Coming next";
  - the four pages render;
  - the full life cycle with history and stale-version refusal;
  - search, category, status and review filters;
  - readers see published only, with management refused until granted (Manage without Publish, then Publish);
  - over HTTP, a staff member gets 404 on drafts and 403 on management pages;
  - attachments (valid PDF accepted; forged and `.exe` refused; stored outside `wwwroot`; offered only once published; soft removal);
  - safe text rendering;
  - categories (unique, rename, in-use removal refused).
- Signed-in mode: `AuthTests.Signed_in_staff_read_school_policies_from_their_sidebar_but_manage_nothing_without_a_permission`.
- Updated tests: `StudentAffairsTests.The_sidebar_lists_the_school_administration_modules_in_order` (new order, School QA
  absent) and `NavigationRestructureTests` (School Policies kept instead of School QA).
- Full suite: 1,199 / 1,199 passed (§7).
- Browser (clinic-dev, http://localhost:5016, synthetic, Edge): **87/87 checks**, script
  `E:\noo\_thryd_rehearsal\SchoolPolicies_20261217\scripts\policies.py`, screenshots in `..\shots`.
  - Sidebar order, the School Policies link without "Soon", and Health & Clinic and Student Affairs still opening.
  - Create, view, refused publish without an effective date, edit, attach a PDF, publish, unpublish, archive, restore,
    publish again, and the history.
  - Search by title and by text, the status filter, the category bar and the figures.
  - Every page (list, details, new, edit, categories, permissions) at 375, 768 and 1366px: 200, no horizontal overflow,
    tables inside their cards, no console errors.
  - A regular staff account: published only, no add, actions or history; the attachment opens; 404 on a draft; 403 on
    new, edit, categories and permissions; an archive POST is refused.
  - The Super Admin gives "Add and edit policies" on the Permissions page: the staff member can add but still not publish,
    and still cannot open Permissions. After the revoke, the account is back to reading.
  - Anonymous visitors are sent to sign in.

## 6. Files

**New**
- `src/SchoolManagement.Web/Entities/SchoolPolicies.cs`
- `src/SchoolManagement.Web/Data/SchoolDbContext.SchoolPolicies.cs`
- `src/SchoolManagement.Web/Data/Migrations/20261217045129_SchoolPoliciesModule.cs` (+ `.Designer.cs`)
- `src/SchoolManagement.Web/Services/SchoolPolicies/SchoolPolicyAccess.cs`, `SchoolPolicyService.cs`, `PolicyText.cs`, `PolicyUi.cs`
- `src/SchoolManagement.Web/Controllers/SchoolPoliciesController.cs`
- `src/SchoolManagement.Web/Views/SchoolPolicies/_Nav.cshtml`, `Index.cshtml`, `Details.cshtml`, `Form.cshtml`, `Categories.cshtml`, `Permissions.cshtml`
- `src/SchoolManagement.Web/wwwroot/css/school-policies.css`, `wwwroot/js/school-policies.js`
- `tests/SchoolManagement.Tests/SchoolPoliciesTests.cs`
- `docs/erp/sql/SchoolPoliciesModule_Up_idempotent.sql`, `SchoolPoliciesModule_Down_idempotent.sql`, this record

**Changed**
- `Data/Migrations/SchoolDbContextModelSnapshot.cs` (EF)
- `Data/SchoolDbContext.cs` (one line: `ConfigureSchoolPolicies`)
- `Program.cs` (three registrations)
- `Views/_ViewImports.cshtml` (one using)
- `Views/Shared/_Layout.cshtml` (sidebar order, School QA group removed, the divider before planned modules, the staff entry, header comment)
- `wwwroot/css/app.css` (`.nav__planned-start`, desktop and strip)
- `Services/Accounts/StaffAccess.cs` (comment)
- `Properties/launchSettings.json` (clinic-dev `Storage__PolicyFiles`)
- `tests/.../DbFixture.cs` (test policy-file folder)
- `tests/.../StudentAffairsTests.cs`, `NavigationRestructureTests.cs`, `AuthTests.cs`

## 7. Full test suite

17 Dec 2026, `THRYD_TEST_DB=SchoolManagementDb_TestsErp`: **1,199 / 1,199 passed**, 0 failed, 0 skipped (10 min 1 s). That is 1,186 before plus 13 new (12 `SchoolPoliciesTests` and 1 `AuthTests`). Log: `E:\noo\_thryd_rehearsal\SchoolPolicies_20261217\tests_full.log`.
