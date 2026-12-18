# Timetables UX redesign and navigation — 17 Dec 2026

UI and navigation only. No migration, no schema change, no data change, no change to scheduling logic, PDFs or ZIPs.

## Navigation

| URL | Page |
| --- | --- |
| `/timetables` | **Landing page**: two cards, Class Timetables and Revision Timetables, plus a Timetable Categories button. |
| `/timetables?category=class` | **Class Timetables**: cards grouped by stage (below). |
| `/timetables?category=teacher\|subject\|department\|school\|pe\|duty\|bells` | The other categories: unchanged list, filters and downloads. The breadcrumb is now Timetables › {category}, and the title is the category. |
| `/timetables/categories` | 9 cards in the existing 3-column grid: Class, **Revision**, Teacher / Subject, Department, School-wide / P.E., Duty Rotas, Bell Schedule. Existing cards keep their tones and destinations. Opened from the landing page, Back returns there and no card is marked as open. |
| `/timetables/revision` | **Revision Timetables**: title, description, breadcrumb, empty state. No records, actions or rules (requirements to come). |

`/timetables` without `category` used to open Class Timetables; every link that carries `category=` (cards, filters, Back after a download error) behaves as before.

## Class Timetables

- Grouped with the Classes page's own rule: `ClassStages.Locate(name)`, via `ClassTimetableBoard.Build`. Stage order, names and tones are the same as on the Classes page. A class outside the four stages goes to "Other classes" (as on Classes), so every listed class appears exactly once. Empty stages are hidden, and with filters only the matching classes and stages show.
- The stage range label moved to `ClassStages.Stage.Range`, used by both Classes and Timetables. Output is unchanged.
- Each card: the whole card opens `/timetable/classes/{id}?week=…` (stretched link). The checkbox only selects; the PDF (ZIP for several weeks) only downloads. Each card shows weekly sessions and students, plus an Inactive badge for an inactive class that still has lessons.
- Grid by the stage section's width: 4 / 2 / 1 cards per row.
- Bulk toolbar: Select all, the selected count, Download selected, All class timetables (ZIP). The page head keeps Create Table, Upload Timetable, Download entire school (ZIP) and Timetable Categories, and the filter card is unchanged.
- `timetables.js` is still the one selection implementation for all categories. It adds per-stage Select stage (tri-state) and remembers un-ticked timetables per category for the tab (sessionStorage), so a filter reload keeps the choice. Downloads only send ticked, shown timetables.

## Files

- Controllers/TimetablesController.cs: landing, class board, `revision` route, `HasCategory`.
- ViewModels/TimetableCenterViewModels.cs: `ClassTimetableBoard`, `ClassTimetableStage`, `ClassTimetableCard`, `TimetablesHomeViewModel`, `HasCategory`, `Stages`.
- Common/ClassStages.cs: `Stage.Range`. Controllers/ClassesController.cs: `StageRange` delegates to it.
- Views/Timetables: `Home.cshtml`, `Revision.cshtml`, `_ClassBoard.cshtml`, `_DownloadForm.cshtml` (new); `Index.cshtml`, `Categories.cshtml` (changed).
- Views/Shared/_Icons.cshtml: `i-book-open`.
- wwwroot/css/timetables.css (new), wwwroot/js/timetables.js.
- Tests: TimetableCenterTests (exact category order, 2 new tests), EnhancementsTests and TimetableUploadTests (Create Table / Upload asserted on Class Timetables).

## Verification

- Browser checks (Edge, 375 / 768 / 1366 px) against the restored copy `SchoolManagementDb_Rehearsal_Policies20261217`: 125/125. Sign-in off, attendance jobs off; row counts identical afterwards. Script and screenshots: `E:\noo\_thryd_rehearsal\TimetablesRedesign_20261217\`.
- Build: 0 errors (14 existing EF1002 warnings in the test-data seeder). Full suite (`THRYD_TEST_DB=SchoolManagementDb_TestsErp`): 1,201/1,201 passed.
- Live `SchoolManagementDb` was only read (row counts), never written.
