# Revision Timetables — from the school's revision PDF (2026-12-17)

Source: `جدول المراجعة.pdf` (23 pages, A4 portrait, made with Word 2010 on 13 Dec 2026, SHA-256
`566490a88a358093464813db98b400e9b2a407a8ff886f1aad0f0ecb39aeff64`). It contains no Arabic text, no notes and no colour key.

## 1. What the PDF holds

25 tables, one per class, in this order: Pre-K (page 1, printed "Pre – k1"), KG1 A + KG1 B (page 2), KG2 A + KG2 B (page 3), then
one class a page: G1 A … G10 B (pages 4–23; G2 B is printed "G 2 B"). They are the school's 25 classes.

| Classes | Rows (days) | Break |
|---|---|---|
| Pre-K, KG1 A/B | Su Mo Tu We Th, **no dates** (their ordinary week; no exams) | after P2, 9:45–10:15 |
| KG2 A/B | Su Mo Tu We Th, no dates, no exams | after P3, 10:30–11:00 |
| G1–G3 A/B | Mo 14/12, Tu 15/12, We 16/12, Th 17/12, Su 20/12 | after P3, 10:30–11:00 |
| G4–G6 A/B | the same + Mo 21/12 | after P4, 11:15–11:45 |
| G7 A/B | the same + Mo 21/12 | after P5, 12:00–12:30 |
| G8–G10 A/B | Mo Tu We Th Su Mo, **no dates printed** | after P5, 12:00–12:30 |

Every table: an empty orange corner and day column, a blue header row with Breakfast 7:30–7:50, periods 1–8 (P1 8:00–9:00,
the others 45 min, P8 14:00–14:45 always empty) and the Break column (times only in its header). Times printed as
1:15 / 2:00 / 2:45 are afternoon times (13:15 …), as in the official class timetable. The dates match the weekdays of 2026.

Body: subject codes (English, Arabic, Arabic KH, Math, Math H, Math M, Science, Science A/S/M, ESS, ASS, ICT, AI/Ai, CB, Rel,
F, G, F/G, Art, Music, PE, Reading). Exam cells add a line "Exam" and are filled green — #A8D08D (G1–G4; G1–G3's Sunday ESS exam is #C2D69B), #C2D69B (G5–G7 A),
#92D050 (G7 B–G10) and once #70AD47 (G4 A, Tue P2); many exams span two periods. Some exam cells print a darker band behind the
subject line (Word paragraph shading; one white cell, G7 A Wed P6 CB Exam, has only the band). Yellow cells #FFD966 (G1–G4) and
#FFCC00 (G5–G10, and five cells of G3 A/B) carry no "Exam" and the PDF gives no key for them. Breakfast and Break columns are mostly merged down the
table; "Break" is printed upwards in one cell (KG: the whole merged column; Grades: often only the Sunday cell). G7 A/B have a
yellow "ESS" in the Breakfast column on Thursday (right-aligned) inside a column drawn without inner lines.
Exams: 9 per class for G1–G9, 8 for G10 (178 in all).

## 2. How it was read (nothing guessed)

The tables were rebuilt from the PDF's own drawing, not from pictures: black border rectangles give the grid and the merged
cells, coloured rectangles give each cell's fill (and the band), text spans give the lines, weight and alignment. Every table
was then compared with the rendered page. Script: `E:\noo\_thryd_rehearsal\RevisionTimetables_20261217\` (shots, pdf,
scripts). The result is `src/SchoolManagement.Web/Services/Timetables/Revision/revision-timetables.json` (embedded resource).

Interpretations, all stated in the UI or here: "Pre – k1" = PreK; "Math"+"H" on two lines = "Math H" (as printed elsewhere);
codes keep the printed spelling ("Ai" once in G7 A); full names only where the official timetable already defines them
(CB = Character Building, Rel = Religion, F = French, G = Deutsch, F/G = Second Language, AI/Ai = AI, Reading = Library /
Reading); ESS, ASS, ICT stay as printed; letters after a subject are marked "letter not explained". Yellow is shown as
"Highlighted" with a note that the PDF gives no key. Dates for G8–G10 are **not** filled in.

## 3. Implementation (no migration, no data change)

- **Data**: read-only reference data in code (`RevisionTimetables.cs` + the JSON), like `SchoolTimetablePdf.cs` for the official
  timetable. No table, no lessons, no teachers; class timetables, periods and sessions are untouched.
- **Pages** (`TimetablesController`, Super Admin only like the rest of `/timetables`, refused to other staff — `AuthTests`):
  `/timetables/revision` (cards by `ClassStages`, the Class Timetables card styles; facts; all-in-one PDF),
  `/timetables/revision/{class}` (the class timetable page: code badge, switcher, Download Timetable, a dates box in place of
  the week navigator, legend, subject colours, grid), `/timetables/revision/{class}/pdf`, `/timetables/revision/pdf` (25 pages).
  Landing and Timetable Categories cards show the counts.
- **Presentation (third version, owner request "redesign for clarity and accuracy", same day)**: its own design (`rv-*` in
  `timetables.css`, `_RevisionGrid.cshtml`) on THRYD tokens and the timetables' subject colours (`SubjectColors` by
  department, through `SchoolTimetablePdf.Codes`). Grid: period headers (number, times, minutes), day tiles (date block, or
  "Day 1–6" for the undated G8–G10 where Monday comes twice — the row's place in the PDF, never a date; the day's exam count),
  one card per session over the periods the PDF merges it across with a segment per period and "Periods 2–3 · 90 min"; an
  exam is a solid card outlined in the subject colour with an EXAM badge (not colour alone); a session the PDF fills yellow
  has a flag badge, named "Highlighted in the school's timetable (no key given)" (150 of the 168 yellow cells come before
  that subject's exam and the other 18 are all AI, so the meaning is not certain and is not stated); striped Breakfast /
  Break bars; dashed free periods. Fits 1366 without scrolling; narrower cards scroll sideways with the day column fixed and
  a hint; phones (card < 640px) get an agenda, one card per day with times beside each session. Print: one A4 landscape page.
  The PDF's own fills, bands and header colours are not drawn; they stay in the data and its tests.
- **PDF**: the THRYD timetable grid (`PdfGrid`, as the class timetable PDF) with `PdfGrid.Spans` for merged sessions (null for
  every other report); exams in the success tone labelled "Exam", highlighted sessions in the warning tone, merged sessions say
  their periods and minutes, undated revision days are numbered; `RevisionTimetableReports.cs`.
- **Tests**: `RevisionTimetablesTests.cs` (the 25 grids cell for cell, columns / times per stage, days / dates, colours,
  English only, pages, PDFs, landing / categories), `AuthTests` (refused to staff), `TimetableCenterTests` (landing).

## 4. Differences from the PDF (by design)

THRYD's design instead of Word's table: subject colours instead of the PDF's fills (exams carry an EXAM badge, which every
green cell prints as "Exam"; yellow becomes a flag badge), date blocks instead of "Mo 14/12", 12-hour times (owner rule).

## 5. Verification (2026-12-17)

Redesign (third version): PDF re-read page by page and re-extracted from the file (same SHA-256): identical to the stored
data for all 25 tables. `scripts/rv_checks.py`: 1,758 session placements (879 × 2 themes) exactly under their period headers
and in their day's row; no sideways scroll at 1366; no word wider than its card; 768 = grid scrolling with the day column
fixed; 375 = agenda with every session. Print 25 × 2 themes: one page each. Screenshots: `redesign2\before\` (second version),
`redesign2\after\`, `redesign2\pdf\`, `redesign2\pdfpages\` (the source PDF).

Class-interface correction (second version): before / after screenshots of the class timetable and the revision timetable side by side (G7A,
G1A, PreK, G10B; 1366 / 768 / 375; dark and light) in `E:\noo\_thryd_rehearsal\RevisionTimetables_20261217\redesign\`
(`before\`, `after\`, `pdf\`). Geometry check (`scripts/geometry.py`): all 879 sessions of the 25 classes sit exactly under
their period headers. Print (`scripts/print_redesign.py`): 25 × 2 themes, one A4 landscape page each.

First version (PDF look, since replaced):

- Build: 0 errors; no new warnings. Full suite: **1,211 / 1,211 passed** (7 min), with `THRYD_TEST_DB=SchoolManagementDb_TestsErp`.
  The 10 new tests: 6 catalog tests and 4 page tests, plus the revision URLs added to the staff least-privilege test.
- Browser (Edge, on the restored copy `SchoolManagementDb_Rehearsal_Policies20261217`): all 25 pages compared with their
  PDF page at 1366 (`shots/compare_*.png`, `contact_1..4.png`); list, landing, categories and four timetables at
  768 / 375 with no page overflow (the table scrolls sideways); no console errors. Print: all 25 × light / dark themes,
  one A4 landscape page each. Downloads: four single PDFs (1 page, landscape) and the 25-page PDF.
- Databases: no migration and no writes. Rehearsal copy and live are unchanged: 25 classes / 1,470 timetable assignments /
  65 migrations (live was only read).
