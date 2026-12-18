# 12-hour times across THRYD + clinic status card redesign (16 Dec 2026)

Owner directive (16 Dec 2026, evening). No migration, no database change, no Git. Synthetic checks on `SchoolManagementDb_ClinicDev`.

## 1. Times: 12-hour with AM/PM everywhere

**Rule.** Every time people read is `h:mm tt`, invariant culture, no leading zero: `7:30 AM`, `2:30 PM`, `12:15 AM` (after
midnight), `12:00 PM` (noon). Ranges carry AM/PM on both ends: `7:30 AM – 2:30 PM`. One helper, `Common/TimeText.cs`
(`Of`, `Range`, `WithSeconds`, `DateAndTime`, `OfUtc`, `DateAndTimeOfUtc`, `ExcelPattern = "h:mm AM/PM"`); the older helpers
(`ScheduleRules.Times`, `Times12`, `TimesAmPm`, `TimeAmPm`, `SchoolTime.Clock`, `Ui.DateTime`, `ClinicVisitLabels.Time/DateTime`,
`ClinicDayLabels.Time/DateTime`, `HrUi`) now go through it. Invariant culture, so a server set to another region cannot change it.

**Unchanged on purpose (machine values):** values of time / date-time inputs (`HH:mm`, `yyyy-MM-ddTHH:mm`), every `TryParseExact`,
stored settings (`ArrivalDeadline`, `LateCutoff`, medication `ScheduleTimes` stored as `HH:mm;HH:mm`), audit snapshots
(`SchoolDbContext.StaffRecords`, floor-monitoring change details), data attributes read by scripts (`data-closes-at`,
`data-start`, `data-bl-opens-at`), URL parameters, file-name stamps (`yyyyMMdd_HHmm`), the tasks CSV export (ISO), the
spreadsheet reader, the timetable import grid, the UTC offset label. Sorting, filtering and scheduling compare `TimeOnly` /
`DateTime`, never text.

**Changed (display):** about 80 sites in services, views, PDF/Excel exports and scripts, including: duty, workload, HR,
incident, PTC, Student Affairs, attendance and arrival messages; the clinic header, Overview, Today, board, visits, staff and
shifts, medication rounds and orders, register "Arrivals by hour" (`2:00 PM – 2:59 PM`), daily log, print stamps, guardian
message `{time}`; Excel time cells formatted `h:mm AM/PM` (values stay real times); export stamps; the top-bar clock and the
home "now" (no leading zero); `ptc-live.js` "Updated …" (was the browser's locale); the staff-attendance "start time" hint.
Time inputs were already the shared 12-hour picker (`thryd-ui.js`: hour 1–12, minutes, AM/PM column) on every
`input[type=time]` / `datetime-local`; it still posts `HH:mm`.

**Medication schedule (clinical safety).** The order form's free-text "Scheduled times" used to split on spaces and silently drop
what it could not read: "8:00 PM" became a dose at 8:00 AM. Now `ClinicMedicationService.ReadScheduleInput` reads
`8:00 AM, 1:30 PM`, `12:00 PM`, `8:00 p.m.` and 24-hour `08:00; 13:30`, and refuses (never guesses) a one-digit hour without AM/PM
("Add AM or PM to 8:00."), an impossible time, or anything left over. Stored format unchanged; label and hint say
"Each time with AM or PM, separated by commas".

**Stored text keeps the format it was written with:** activity-log entries and guardian messages created before today contain the
time as it was then (e.g. "at 21:38", Arabic synthetic messages on clinic-dev). They are records and were not rewritten; new
entries are 12-hour. Live has no guardian messages.

## 2. School Clinic card (Overview and Today)

Final design (owner brief, 17 Dec 2026). The Overview has no breadcrumb, title, description or separate "Receive a student"
button: the module header names the page (a screen-reader-only `<h1>` "Health & Clinic overview" is kept) and the card sits
directly under the module navigation. The card (`ClinicStatusCard.cs`, `_ClinicStatus.cshtml`, health-clinic.css "School
Clinic card") is one compact component in three areas separated by hairlines:

- **Header**: the clinic icon with the name beside it (vertically centred; the name appears once, no location anywhere in the
  card); on the right, on one line, the hours ("Sun–Thu · 7:30 AM – 3:00 PM") and the live badge (Open now / Limited service
  / Closed now / Hours not set). What the status means now ("Opens tomorrow at 7:30 AM", "Until 3:00 PM", the manual-status
  note) is the badge's tooltip and screen-reader text.
- **Four compact tiles** in one row, each its own surface (52px high): icon + label on the left, the number on the right:
  Beds available ("0 / 1"), Nurses on duty, Doctors on duty, Students in the clinic (`InClinicNow`). No explanatory text. A
  zero that matters while the clinic is open (or an unverified doctor licence) turns the icon and number amber. A tile is a
  link only where a page exists and the viewer holds its permission (same checks as the module navigation): beds →
  Observation, nurses / doctors → Staff & duty, students in the clinic → Queue; otherwise it is plain information.
- **Footer**: the ambulance number as a small red call link (only when set) and, for people who can set up an unsaved
  profile, the setup link, on the left; Clinic today, Queue and Receive a student (primary, visits-log permission) on the
  right. Today uses the same card with Queue and Clinic board and no primary action.

Responsive (container queries): tiles 4 across, 2 x 2 below 760px (tablet and phone); below 620px the hours and badge drop
under the name and the actions stack (Receive a student full width, the two links sharing the row below). Height at 1366:
212px (the previous four-column version was 296px). Measured in Edge at 1366, 1024, 768 and 375: tiles of identical width and
height (52px), name centred on the icon and every number centred on its label (0.0px), no location, no horizontal overflow;
every tile and action clicked through to its page.

History (16–17 Dec 2026): a four-fact card with notes, a minimal three-tile card and a centred four-figure card were each
rejected before this design.

## 3. Verification

- Unit tests (`TimeDisplayTests`): midnight, quarter past midnight, morning, noon, afternoon, evening, 11:59 PM; ranges across noon
  and midnight; seconds; dates; same result under `ar-EG` and `en-GB` cultures; schedule reading (12-hour, 24-hour, noon, midnight,
  p.m., duplicates) and refusals (ambiguous hour, 13:00 PM, 25:00, 8:75, words); day summaries.
- Page test: the status card on Overview and Today (four facts, two links) and no 24-hour time in the visible text of ten clinic
  pages. Tests that pinned the old display strings were updated to the new format (timetable, duty and session times, school clock,
  PDF export stamp, attendance alert).
- Browser (Edge, clinic-dev, synthetic): all 56 clinic pages at 375, 768, 1024 and 1366 with checks for sideways scrolling,
  overflow, clipping, uneven rows, Arabic and any 24-hour time: 0 problems except the stored synthetic guardian messages
  (Arabic, "14:35"). Status card inspected at every width, light and dark, closed and (DOM preview) open. Time picker and schedule
  field inspected. 30 pages of other modules scanned for 24-hour times: only stored Student Affairs log entries written before today.
- Full suite: 1,179 tests, 1,178 passed in the full run; the one failure was another pinned display string ("08:00" on the class
  timetable, now "8:00 AM"), fixed and `TimetableUploadTests` re-run 5/5. Health & Clinic and time tests 221/221 after their pins
  were updated.
- `perm_e2e.py` 13/13.
- Scripts: `E:\noo\_thryd_rehearsal\HealthClinicRedesign_20261216\scripts\` (`shots.py` now also flags 24-hour times, `card.py`,
  `times_app.py`); screenshots in `out\card\`, `out\w375\`, `out\w768\`, `out\w1024\`, `out\w1366\`.

## 4. Live

Display only: no migration, no data change. Live picks it up at the next normal build and start. Medication orders already on live
keep their stored `HH:mm` schedule and now show it as 12-hour.
