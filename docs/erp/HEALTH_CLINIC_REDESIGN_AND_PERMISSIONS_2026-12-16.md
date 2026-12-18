# Health & Clinic — UI/UX redesign and Super Admin permission ownership (16 Dec 2026)

> **Superseded in part (18 Dec 2026):** Health & Clinic no longer uses field or file encryption, key rings, certificates, `RealDataApproved`, `SyntheticDataOnly` or a records lock; clinic records are stored like every other module's and reached through sign-in, permissions, consent and the access log. Current record: `docs/erp/HEALTH_CLINIC_NO_ENCRYPTION_2026-12-18.md`.

Owner directive: "THRYD — Complete Health & Clinic UI/UX Redesign + Super Admin Permission Ownership". No Git commands, no database
migration, no change to live data. All testing on the test database (`SchoolManagementDb_TestsErp`) and the synthetic clinic-dev
database (`SchoolManagementDb_ClinicDev`, http://localhost:5016).

## 1. Permission ownership model

| Who | Clinic permissions | Where it is decided |
|---|---|---|
| Verified Super Admin (THRYD's `SuperAdmin` role, signed in) | **All** current and future clinic permissions, automatically | `ClinicAccess.HasAsync`: `if (user.IsSuperAdmin) return true;` after the module, verification, defined-permission, records-lock and feature-switch checks |
| Every other account | Exactly the permissions the Super Admin gave it (by name, by position or by role type) | `ModuleAccessGrants` (Module = HealthClinic), resolved by `ModuleGrantResolver` |

- Based on the real role (`ICurrentUser.IsSuperAdmin` → `User.IsInRole("SuperAdmin")`); no username or email is hard-coded.
- A future permission (a new `ClinicPermission` value) is held by the Super Admin without any change: the check is the role, not a list.
- No self-grant, reason or password for the Super Admin's own access. Removed: `IClinicOwnerGrants`, `ClinicOwnerGrants`,
  `ClinicAccess.SuperAdminPermissions`, the `permissions/own` endpoints and the self-grant form.
- Not bypassed by the role: the module switch, verified sign-in, the records lock (`RealDataApproved` false), switched-off workflow
  features, guardian consent for clinical detail, and the verified doctor credential for prescribing and consultations. Every access
  is still logged (the Super Admin's prints and openings included).
- Break-glass: the Super Admin now holds the access log in full and can review other people's sessions; nobody reviews a session their
  own account used.
- The 45 `ClinicAccountGrants` self-grant rows on live (16 Dec 15:11) are kept unchanged as history. The access log shows them as
  "Former Super Admin self-grants — superseded by the Super Admin role"; they no longer give or limit anything.

### Permissions page (`/clinic/permissions`, Super Admin only)

- Accounts list: search (name, email, job title), filters All / With access / No access / No sign-in, the Super Admin account(s)
  first, then every current staff member with their sign-in state and permission count.
- Account editor: every permission in 16 groups (Overview, Reception, Visits, Clinical care, Observation, Discharge, Health profiles,
  Medications, Stock, Injuries, Documents, Notifications, Reports, Staff, Settings, Oversight), each with its description, kind (View /
  Record / Decide / Sensitive / Export / Configure), when and by whom it was given, and any access inherited from a position or role
  type. Select all / Clear per group, Expand / Collapse all, permission search, optional role template as a starting point only.
- Unsaved-changes indicator, "Will be given" / "Will be taken away" lists, Save (disabled when clean), Discard, Remove all clinic access
  (confirmation dialog), per-account history and a history of every change.
- Super Admin selected: all permissions shown as automatic ("Super Admin role"), read-only, no removal. A staff member whose account
  is a Super Admin is refused with the same explanation.
- Saving: `POST /clinic/permissions/accounts/{staffId}`, Super Admin only, antiforgery, optimistic stamp (a stale page is refused, not
  overwritten), only known permissions, nothing-changed refused. Adds StaffMember grants, revokes removed ones (`RevokedAt`/`RevokedBy`,
  never deleted), writes a `ModuleActivity` (`RecordType = ClinicPermissions`).
- Grants to positions and role types (`permissions/grant`, `permissions/{id}/revoke`) are kept for whole-team access.

## 2. Redesign

- Visual identity: healthcare teal brand, clinical status scales (emergency, urgent, attention, observe, ok, routine), spacing and
  radius tokens, consistent typography, light and dark themes (`wwwroot/css/health-clinic.css`, scoped under `.hc-page`).
- Navigation: one clinic header on every clinic page (`Views/HealthClinic/_Head.cshtml`): clinic name and room, opening status from
  the configured hours, a records/test-data/access-logged chip, and grouped navigation — Clinical operations, Medical care,
  Administration, Security & access — showing only pages the person may open. Phones: compact header, short group labels,
  sideways-scrolling page links with the current one brought into view. Replaces the long tab bar.
- Overview (`/clinic`): clinic status, needs attention, then "Today in the clinic" in three rows of two equal panels (students in care |
  urgency & emergencies, guardians & referrals | medication & stock, medical staff on duty | follow-ups & reviews), shortcuts, then
  security notices | module state. Counts only, no student names; links only for those allowed.
- Today (`/clinic/today`, live refresh kept): status, overdue alerts, the same rows (care | urgency, guardians | medication, staff |
  outcomes & follow-ups) with who is where and the beds full width between them (names only with the board permission).
- Every clinic page: the header above the page title, consistent cards, forms, tables, banners and empty states. Students page renamed
  "Health profiles" to match the navigation.

### Symmetry pass (owner directive, 16 Dec 2026 evening): the layout system

The first redesign was rejected as unbalanced (panels of different heights, mixed tile sizes, a shortcut left alone on a row). The cause
was structural: grids aligned to the top (`align-items: start`), paired panels holding different numbers of figures (5 next to 3, a list
next to figures), a double-width "lead" figure, and auto-fill grids that wrap whatever is left. Fixed in the layout system itself
(`health-clinic.css` header documents it):

- `.hc-page` is the page container (max 1360px) and a CSS size container, so layouts follow the space the page really has (with or
  without the app sidebar, which collapses at 1024px), not the window. One gutter (`--hc-gutter`, 20px; 14px on phones) between all
  grid rows and columns, one rhythm (`--hc-section`, 28px) between page sections, one card padding (`--hc-pad`).
- `.hc-row`: two equal columns with `align-items: stretch`; one column when the page is under 760px (so 768px tablets get full-width
  panels, not squeezed ones).
- `.hc-panel`: one anatomy for every dashboard panel: head (icon, title, a total), exactly four figures, foot (note + link) pushed to
  the bottom edge (`margin-top: auto`), so paired panels line up top and bottom. Figures are 2 x 2, or 4 across when the panel is at
  least 600px wide (tablets), via a container query on the panel.
- One figure component, `Common/ClinicUi.Kpi` (`.hc-kpi`): same padding, border, background, label and number type, minimum height;
  the label always reserves two lines, so values line up across a row whatever the label length. No "lead" figures. Report summary
  tiles (`.summary-tile`, markup kept) are drawn as the same component.
- `.hc-balanced` + `ClinicUi.Widths`: a 12-column grid whose items get `hc-w4/6/12` so every row is full (4 -> 2+2, 5 -> 3+2,
  6 -> 3+3, 7 -> 3+2+2); used by Needs attention and Shortcuts (6 shortcuts = 3 x 2). One column under 560px.
- `.hc-grid` / `.hc-report-grid`: equal-height cards two by two; an odd last card takes the full row. `.hc-grid--visit` (a record and
  its side column) stays top-aligned on purpose. The clinic board's four columns stretch to equal height; its cards stack the time
  pill under the text instead of squeezing the text. Filter bars fill every row; forms inside cards fill the card.
- Permissions: the editor toolbar is two aligned tool rows (role template + "Use template"; permission search + Expand/Collapse all).

### Language: English only

Owner decision (16 Dec 2026): the Health & Clinic interface is English only. Removed: Arabic page titles and section/figure/navigation
sub-labels, the Arabic urgency names on reception and the visit header (`ClinicDayLabels.StageAr/UrgencyAr` deleted), the Arabic
reception reasons (`ClinicReasons.Standard` is code + English), the Arabic permission-group names (`ClinicPermissionGroup.TitleAr`
deleted), all `lang="ar"`/RTL CSS. Guardian messages: the built-in templates are English only, `HealthClinic:Notifications:
DefaultLanguage` is gone (`ClinicNotificationService.ClinicMessageLanguage = "en"`), Setup offers one English template per event and
refuses another language. Live check before the change: no guardian notifications or templates on live (none in any language), so no
stored message changes. On the synthetic clinic-dev database, three guardian messages created earlier in Arabic still show their stored
text (records are shown as sent, not rewritten). Data entered in Arabic (for example a student's name) is shown as recorded.

## 3. Verification

- Full suite **1,142/1,142** (`THRYD_TEST_DB=SchoolManagementDb_TestsErp`); Health & Clinic tests 148/148.
- New tests: the Super Admin holds every enum permission with real data on or off and with no grant row; an ordinary account holds
  nothing until given, exactly what was given after, loses a removed permission at once, cannot open or save Permissions; stale stamp,
  unknown permission and nothing-changed refused; revoked rows kept with who and when; three audit entries; a Super Admin staff account
  is shown as automatic and refused for saving; every permission is in exactly one group; HTTP: an employee with no grant gets 403/404
  on 12 clinic URLs, after a save opens only the two given pages, gets 403 on the others and on the save endpoint itself.
- Tests that pinned the old rule ("the Super Admin role alone opens nothing") were rewritten to the owner's new rule; the clinical
  safeguards they also covered (consent, records lock, verified doctor, print logging) are still asserted.
- Browser (Edge, clinic-dev, synthetic): 55 pages at 375, 768 and 1366 px — no sideways scrolling, nothing outside the viewport,
  no clipped labels, no console errors; RTL at 1366 and 375; dark theme. Screenshots inspected; defects found and fixed: header placed
  below the title on the student picker, uncoloured avatars, Arabic sub-labels misaligned, orphan figure tiles, tall mobile header, bidi
  reordering in RTL ("of 2 2"), group tabs cut at 768, misleading "Active" on superseded self-grants.
- Symmetry pass: 56 pages (check-in form with a student added) at 1366, 768 and 375 with two new automatic checks: any Arabic letter
  in the clinic page's text or placeholders/titles/labels, and, for every row of `.hc-row`, `.hc-balanced`, `.hc-kpis`, `.hc-grid`,
  `.hc-report-grid` and `.hc-stats`, items in one row with different heights or a row that does not reach the grid's edge. Result:
  0 layout problems at every width; the only Arabic found is the three stored synthetic messages above. Screenshots inspected (Overview
  and Today top to bottom, Permissions, check-in/profile/discharge forms, Visits table, queue and board, reports). Defects found and
  fixed in this pass: unequal paired panels, mixed tile sizes, shortcut orphan row, Security vs Module state heights, Today sections
  touching (live region had no gap), board columns of different heights with squeezed cards, Visits filter leaving the search alone on a
  short row, report tile showing value above label, forms stopping short of their card, Permissions toolbar misaligned, panel totals and
  links wrapping inconsistently on phones. New tests: English-only pages and templates, dashboard rows, balanced widths (7 cases). After the pass: full suite
  **1,150/1,150**, Health & Clinic 156/156, `perm_e2e.py` 13/13 again on the new markup.
- End to end (`perm_e2e.py`, 13/13): the Super Admin takes "View reports" from the synthetic nurse in the page (indicator "0 to give,
  1 to take away", Save), the database row is revoked, the nurse gets 403 on `/clinic/reports` and `/clinic/permissions`, the navigation
  hides Reports, granted pages still open; given back the same way; both changes audited; the Super Admin account is read-only.
- Scripts and screenshots: `E:\noo\_thryd_rehearsal\HealthClinicRedesign_20261216\` (`scripts\shots.py`, `perm_e2e.py`, `out\`).

## 4. Live

No migration and no data change: the model uses the existing `ModuleAccessGrants` table. Live picks the change up the next time the app
is built and started from this tree (normal start; `MigrateOnStartup` stays false). Live currently has no clinic grants for staff, so
until the Super Admin gives some on the Permissions page, only the Super Admin reaches clinic pages.
