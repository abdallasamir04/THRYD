# Form submission fix (pressed button kept) + follow-up fixes (17 Dec 2026)

Owner directive (17 Dec 2026): fix the shared form-submission bug, verify the five forms, complete any pending migrations,
deploy and verify on Live. No Git. Browser checks on the synthetic `SchoolManagementDb_ClinicDev` only; Live was read and
started, never written by hand. Work folder: `E:\noo\_thryd_rehearsal\FormSubmitterFix_20261217\`.

## 1. The bug

A form marked `data-loading` shows the pressed button as busy while the browser sends it. `app.js` did that inside the
document `submit` handler with `setBusy(submitter, true)`, which sets `button.disabled = true`. The browser builds the data it
sends **after** the submit event, and a disabled button is left out, so `name=value` of the pressed button never reached the
server. The same path ran for `data-confirm` forms after the confirmation.

Reproduced in Edge on clinic-dev with the original script (served to the browser by route interception):

| Form | Button value | Before the fix |
|---|---|---|
| Doctor consultation | `intent` = draft / finalize / amend | Finalize posted no `intent`: saved as a draft (consultation stayed Draft). Save amendment would be treated as a draft save |
| Timetable upload preview | `Op` = add/remove period or day, break, check, save | Posted no `Op`: Add a period added nothing; **Save timetable saved nothing** (0 imports) |
| Behaviour report | `intent` = draft / final | Not affected in practice: the form's own `chosenIntent` hidden field (incidents.js) carried the value |
| HR document review | `verified` = true / false | Not affected: Razor renders `data-ajax-form=""` on this form also outside the modal, so app.js posts it itself (`submitAjax` appends the pressed button) |
| Floor Audit inspection | `submit` = save-stay / save / complete / correct | Not affected, same reason as HR (pinned by `FloorAuditTests`) |

Live impact (read-only counts, 17 Dec): no doctor consultations, incidents or staff documents exist on live; 42 timetable
imports and 6 floor inspections exist. Nothing on live needs repair.

## 2. The change (`wwwroot/js/app.js`)

- New `holdSubmitter(form, button, pressed)`: removes any earlier copy, then — only for the button the person actually pressed
  (`event.submitter`, a named, enabled submit button) — adds `<input type="hidden" name=… value=… data-submitter-copy>` to the
  form, and only then calls `setBusy(button, true)`. The busy state and spinner are unchanged.
- Both browser-submitted paths call it: the `data-loading` / confirmed branch and the old-browser fallback (`form.submit()`).
  A form submitted from code (no `event.submitter`) sends no button, as before. AJAX forms are unchanged.
- `pageshow` (page restored from the back/forward cache): removes the copies and releases busy buttons.
- Duplicate protection is the same as before: the pressed button is disabled, so a second click or Enter through it sends nothing.
- No other form needed a change. A scan of every view found no `data-loading`/`data-confirm` form with a hidden field named like
  one of its buttons (the copy never adds a second value).

## 3. Verification

- **Edge, original script (clinic-dev):** 8/8 checks reproduce the table above.
- **Edge, corrected script (clinic-dev):** 20/20 checks.
  - Consultation: Save draft → Draft; Finalize → Finalized; Save amendment → revision 2.
  - Behaviour Save Draft; HR upload (file stored, 193 bytes); HR Verify → Verified and Reject → Rejected.
  - Timetable: Add / Remove a period, Check again, Save timetable → import saved.
  - For every submit, an in-page probe recorded the pressed button disabled + busy + spinner, exactly one copied value, and no
    second submit on a second click.
  - Empty Save Report is stopped by validation with the button still usable.
  - Back after a save: no busy button, no leftover copy.
  - Floor Audit could not be opened in the browser on clinic-dev (its school periods have no start times); covered by the test below.
- **Tests:** new `FormSubmitterTests` (served script + the five forms' button hooks) and
  `FloorAuditTests.The_full_page_inspection_form_is_sent_by_the_ajax_path_that_adds_the_pressed_button`.
  Full suite **1,186 / 1,186 passed** (`THRYD_TEST_DB=SchoolManagementDb_TestsErp`).
  `EnhancementsTests.The_Super_Admin_is_the_Administration_mode_or_a_signed_in_SuperAdmin(workingAs: 1)` fails when run alone on
  an empty test database (it reads "the first staff member"); it passes in the full run. Test-order dependency, not changed here.
- **Responsive (clinic-dev, 375 / 768 / 1366 px, Super Admin and doctor):** 23 pages × 3 widths.
  - No horizontal overflow, no HTTP error, no console error.

## 4. Other fixes in this pass

| Issue (confirmed on screen) | Fix |
|---|---|
| Visit page vital signs: BP "98/62" and the recorder's name broke letter by letter (rows ~200 px tall) | `health-clinic.css`: BP cell `nowrap`; By ≥ 9rem, Time ≥ 5.5rem (the table already scrolls inside its card) |
| Student Affairs → Admissions at 1366 px: Guardian column 28 px, text vertical | `Admissions.cshtml` colgroup: applicant takes the rest, Guardian 190 px, Grade 84 px (Guardian 190 / Applicant 234 px at 1366) |
| Readiness G15 named the removed "Permissions → Your own clinical access" page | `ClinicOwnerControl.cs`: "The Super Admin role holds every clinic permission, so the clinic works with it; break-glass on real data needs a personal account…" |

Not changed:

- **Demo mode only:** guardian-notification times show the real machine clock, not the simulated one. `CreatedAt` is the audit
  stamp of every record (`SchoolDbContext.StampTimes`, real time on purpose), and on live both clocks are the same.
- **Synthetic data, not code:** the clinic-dev doctor's job title, open day-1 shifts and older Arabic test notifications.

## 5. Migrations

None pending: live history 64 / `HealthClinicPhase2ClinicDay` = the 64 migrations in the source, nothing extra on live, and
`dotnet ef migrations has-pending-model-changes` (against clinic-dev) reports no model change. No migration was created or applied.

## 6. Live deployment (17 Dec 2026, ~05:38)

`scripts\deploy_live.ps1`:

1. **Pre-flight:** no app on 5014, no session on live, 64 migrations, nothing pending.
2. **Row counts** of every table, before the start.
3. **Backup:** copy-only, CHECKSUM, `SchoolManagementDb_PreFormFixLive_20261217_053804.bak` (82,964,480 bytes).
   - VERIFYONLY valid.
   - SHA-256 `8CAD0E6045A1F845E0FF9CCF3C2FE8C0DA6B5DD30D0637503E4F32D924645D5D`, identical copy in `live\`.
4. **Normal start:** the rebuilt `SchoolManagement.Web.exe`, `http://localhost:5014`, content root = project, Development,
   migrations off.
5. **Smoke test** (`live_smoke.py`, read-only, no sign-in).
   - Served `app.js` byte-identical to the corrected source, also at its fingerprinted URL; corrected CSS served.
   - 10 protected routes redirect to sign-in; 3 anonymous POSTs (consultation finalize, timetable save, HR verify) refused.
   - Sign-in page clean at 375 / 768 / 1366 px.
   - The first run flagged 4 checks wrongly (it expected app.js on the stand-alone sign-in page). After correcting the script,
     a second start (no new backup, nothing changed since) passed **23/23**.
6. **Row counts after:** no table changed (both starts ran before the 09:30 attendance cutoff, so the finalizers wrote nothing).
7. **Stop:** the app was stopped again (as in the 16 Dec procedure); port 5014 free. The next normal start, from Visual Studio
   or the built exe, serves the corrected files.

Rollback: restore `app.js`, `health-clinic.css`, `Admissions.cshtml` and `ClinicOwnerControl.cs` from before this change and
rebuild. No data is involved; the backup above is the database rollback point if ever needed.

## 7. Case-study articles

`visit_closed` (vital signs) and `readiness` (G15 wording) were re-captured from clinic-dev; the earlier copies are in
`simple\shots_before_formfix\`. The four simple Health & Clinic articles and the index were rebuilt and pass their QA
(structure, EN = AR parity, links, 1366 / 768 / 390 px, lightbox). The synthetic data created by the form checks was removed:
clinic-dev was restored from `SchoolManagementDb_ClinicDev_PreFormFix_20261217.bak` (verified) and the 7 synthetic PDFs the
checks uploaded were deleted from `App_Data/clinic-dev/staff-documents`.
