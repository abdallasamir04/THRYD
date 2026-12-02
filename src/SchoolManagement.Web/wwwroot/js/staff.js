/*
 * Staff, Departments and Management Team behaviour. Runs on page load and on every modal / list
 * that app.js fills (the "app:enhance" event). Display only: the server validates every save.
 *
 *  - Staff form: the subcategory and subject dropdowns follow the chosen department
 *  - <select data-autosubmit> / <input data-autosubmit>: submits its form as soon as a new value is chosen
 *    (task status, page filters, the day picker). A real submit event, so app.js can ask before
 *    unsaved changes on the page would be lost.
 *  - Date / time pickers (.picker): open the calendar or clock on click, quick-pick buttons
 */
(function () {
    "use strict";

    function $$(sel, root) { return Array.prototype.slice.call((root || document).querySelectorAll(sel)); }

    function revalidate(field) {
        if (!window.jQuery || !field.form) return;
        var $form = jQuery(field.form);
        if ($form.data("validator") && field.closest("[hidden]") === null) jQuery(field).valid();
    }

    function fill(select, values, current) {
        while (select.options.length > 1) select.remove(1);
        values.forEach(function (v) {
            var o = document.createElement("option");
            o.value = v;
            o.textContent = v;
            if (current && v.toLowerCase() === current.toLowerCase()) o.selected = true;
            select.appendChild(o);
        });
        // A single choice (Christian → Christian Religion) is selected for the user.
        if (values.length === 1) select.value = values[0];
        if (values.indexOf(select.value) < 0) select.value = "";
    }

    // ---------------------------------------------------------------- staff form: department → subcategory → subject
    function initDeptPicker(box) {
        if (box._deptReady) return;
        box._deptReady = true;
        var dept = box.querySelector("[data-dept-select]");
        var subField = box.querySelector("[data-subcat-field]");
        var sub = box.querySelector("[data-subcat-select]");
        var subLabel = box.querySelector("[data-subcat-label]");
        var subjectField = box.querySelector("[data-subject-field]");
        var subject = box.querySelector("[data-subject-select]");
        var subjectLabel = box.querySelector("[data-subject-label]");
        if (!dept || !sub || !subject) return;

        function rules() {
            var o = dept.options[dept.selectedIndex];
            var raw = o && o.getAttribute("data-subcats");
            if (!raw) return null;
            try { return JSON.parse(raw); } catch (e) { return null; }
        }

        function syncSubjects(r) {
            var chosen = r && r.options.filter(function (o) { return o.value === sub.value; })[0];
            var subjects = chosen ? chosen.subjects : [];
            fill(subject, subjects, subject.value);
            subjectField.hidden = subjects.length === 0;
            if (subjects.length === 0) subject.value = "";
            if (r && subjectLabel) subjectLabel.textContent = r.subjectLabel || "Subject";
        }

        function syncDept() {
            var r = rules();
            subField.hidden = !r;
            if (!r) {
                fill(sub, [], "");
                syncSubjects(null);
                return;
            }
            if (subLabel) subLabel.textContent = r.label;
            fill(sub, r.options.map(function (o) { return o.value; }), sub.value);
            syncSubjects(r);
        }

        dept.addEventListener("change", syncDept);
        sub.addEventListener("change", function () { syncSubjects(rules()); revalidate(sub); });
        subject.addEventListener("change", function () { revalidate(subject); });
        // The server already rendered the right fields; this only re-applies them (e.g. after validation).
        syncDept();
    }

    // ---------------------------------------------------------------- incident report: "Other" role needs a description
    document.addEventListener("change", function (e) {
        var role = e.target.closest("[data-role-option]");
        if (!role || !role.form) return;
        var other = role.form.querySelector("[data-role-other]");
        if (other) other.hidden = role.value !== "Other";
    });

    // ---------------------------------------------------------------- auto-submitting selects and inputs
    document.addEventListener("change", function (e) {
        var select = e.target.closest("select[data-autosubmit], input[data-autosubmit]");
        if (!select || !select.form) return;
        if (select.form.requestSubmit) select.form.requestSubmit();
        else select.form.dispatchEvent(new Event("submit", { cancelable: true, bubbles: true }));
    });

    // ---------------------------------------------------------------- date / time pickers
    // Quick-pick buttons keep focus where it is on mouse down: otherwise the blur re-validates the
    // previous field, its error message disappears, the layout shifts and the click misses the button.
    // Submit buttons too: after a server error, the blur would clear the error summary above the form and
    // the shifted layout made the first click on "Save" land beside the button.
    document.addEventListener("mousedown", function (e) {
        if (e.button === 0 && e.target.closest("[data-date-quick], form button[type=submit], button[type=submit][form]")) e.preventDefault();
    });

    function pad(n) { return (n < 10 ? "0" : "") + n; }
    function iso(d) { return d.getFullYear() + "-" + pad(d.getMonth() + 1) + "-" + pad(d.getDate()); }

    document.addEventListener("click", function (e) {
        // Clicking anywhere in the field opens the calendar / clock (typing still works).
        var input = e.target.closest("input.picker");
        if (input && !input.disabled && !input.readOnly && typeof input.showPicker === "function") {
            try { input.showPicker(); } catch (err) { /* not allowed here (e.g. inside a cross-origin frame) */ }
            return;
        }

        var quick = e.target.closest("[data-date-quick]");
        if (!quick) return;
        e.preventDefault();
        var form = quick.closest("form") || document;
        var target = form.querySelector(quick.getAttribute("data-target"));
        if (!target) return;
        var value = quick.getAttribute("data-date-quick");
        if (value === "clear") {
            target.value = "";
            // Clearing the date also clears a time that depends on it.
            var linked = target.getAttribute("data-clears") && form.querySelector(target.getAttribute("data-clears"));
            if (linked) { linked.value = ""; linked.dispatchEvent(new Event("change", { bubbles: true })); }
        } else {
            // "Today" / "Tomorrow" are school dates (Africa/Cairo), not the browser's date.
            if (window.SchoolClock) target.value = window.SchoolClock.date(parseInt(value, 10));
            else {
                var d = new Date();
                d.setDate(d.getDate() + parseInt(value, 10));
                target.value = iso(d);
            }
        }
        target.dispatchEvent(new Event("change", { bubbles: true }));
        revalidate(target);
    });

    // A time needs a date: the time field is enabled only once a date is chosen.
    function initTimeLinks(root) {
        $$("input[data-needs]", root).forEach(function (time) {
            if (time._linked) return;
            time._linked = true;
            var form = time.closest("form");
            var date = form && form.querySelector(time.getAttribute("data-needs"));
            if (!date) return;
            var sync = function () {
                time.disabled = !date.value;
                if (!date.value) time.value = "";
                var hint = form.querySelector("[data-time-hint]");
                if (hint) hint.hidden = !!date.value;
            };
            date.addEventListener("change", sync);
            date.addEventListener("input", sync);
            sync();
        });
    }

    // ---------------------------------------------------------------- Assign Period: department → subject → teacher
    function esc(s) { var d = document.createElement("div"); d.textContent = s == null ? "" : String(s); return d.innerHTML; }

    // Shows the chosen teacher's department, weekly workload and availability (from the option's data-info).
    function showTeacherInfo(select) {
        var form = select.closest("form");
        var box = form && form.querySelector("[data-ap-info]");
        if (!box) return;
        var o = select.options[select.selectedIndex];
        var raw = o && o.getAttribute("data-info");
        if (!raw) { box.hidden = true; box.innerHTML = ""; return; }
        var i;
        try { i = JSON.parse(raw); } catch (e) { box.hidden = true; return; }
        box.hidden = false;
        box.className = "teacher-info teacher-info--" + (i.Available ? i.status : "full");
        box.innerHTML =
            '<div><span class="slot-facts__label">Department</span><strong>' + esc(i.Department || "—") + "</strong></div>" +
            '<div><span class="slot-facts__label">This week</span><strong>' + i.Total + " / " + i.Max + "</strong></div>" +
            '<div><span class="slot-facts__label">Remaining</span><strong>' + i.Remaining + "</strong></div>" +
            '<div><span class="slot-facts__label">Workload</span><span class="wl-status wl-status--' + esc(i.status) + '">' + esc(i.statusLabel) + "</span></div>" +
            '<div class="teacher-info__avail"><span class="slot-facts__label">This slot</span><strong>' +
            (i.Available ? "Available" : esc(i.Reason || "Not available")) + "</strong></div>" +
            (select.value ? '<div class="teacher-info__avail"><a href="/timetable/teachers/' + encodeURIComponent(select.value) +
                '" target="_blank" rel="noopener">View this teacher\'s weekly timetable and assignments</a></div>' : "");
    }

    function initAssignPeriod(form) {
        if (form._apReady) return;
        form._apReady = true;
        var dept = form.querySelector("[data-ap-dept]");
        var subject = form.querySelector("[data-ap-subject]");
        var teacher = form.querySelector("[data-ap-teacher]");
        if (!dept || !subject || !teacher) return;
        var seq = 0;

        function setTeachers(items, keep) {
            while (teacher.options.length > 0) teacher.remove(0);
            var first = document.createElement("option");
            first.value = "";
            // No teacher = an unassigned lesson (teachers not distributed to classes yet).
            first.textContent = items.length ? "Unassigned — teacher not distributed yet" : "Unassigned — no eligible teachers for this subject";
            teacher.appendChild(first);
            items.forEach(function (c) {
                var o = document.createElement("option");
                o.value = c.id;
                o.textContent = c.name + " — " + c.total + "/" + c.max + (c.available ? "" : " · unavailable");
                o.disabled = !c.available && String(c.id) !== keep;
                if (c.reason) o.title = c.reason;
                o.setAttribute("data-info", JSON.stringify({
                    Department: c.department, Total: c.total, Max: c.max, Remaining: c.remaining, Available: c.available,
                    Reason: c.reason, status: c.status, statusLabel: c.statusLabel
                }));
                if (String(c.id) === keep) o.selected = true;
                teacher.appendChild(o);
            });
            teacher.disabled = false;
            showTeacherInfo(teacher);
        }

        function loadTeachers() {
            var keep = teacher.value;
            if (!dept.value || !subject.value) {
                while (teacher.options.length > 1) teacher.remove(1);
                teacher.options[0].textContent = dept.value ? "Choose a subject first" : "Choose a department first";
                teacher.value = "";
                teacher.disabled = true;
                showTeacherInfo(teacher);
                return;
            }
            var qs = "departmentId=" + encodeURIComponent(dept.value) + "&subject=" + encodeURIComponent(subject.value) +
                "&day=" + encodeURIComponent(form.getAttribute("data-day")) + "&slotId=" + encodeURIComponent(form.getAttribute("data-slot")) +
                (form.getAttribute("data-exclude") ? "&excludeSessionId=" + form.getAttribute("data-exclude") : "");
            var mine = ++seq;
            var sk = window.App && App.skeleton;
            var info = form.querySelector("[data-ap-info]");
            teacher.disabled = true;
            teacher.options[0].textContent = "Loading teachers…";
            if (sk) { sk.field(teacher, true); if (info && !info.hidden) sk.field(info, true); }
            var done = function () { if (sk) { sk.field(teacher, false); sk.field(info, false); } };
            fetch("/timetable/candidates?" + qs, { headers: { "X-Requested-With": "XMLHttpRequest" } })
                .then(function (r) { if (!r.ok) throw new Error(String(r.status)); return r.json(); })
                .then(function (items) { if (mine === seq) { done(); setTeachers(items, keep); } })
                .catch(function () {
                    if (mine !== seq) return;
                    done();
                    teacher.options[0].textContent = "Could not load teachers — choose the subject again";
                    if (window.App) App.toast("Could not load the teachers. Check the connection.", "error");
                });
        }

        dept.addEventListener("change", function () {
            var o = dept.options[dept.selectedIndex];
            var list = [];
            try { list = JSON.parse((o && o.getAttribute("data-subjects")) || "[]"); } catch (e) { list = []; }
            fill(subject, list, subject.value);
            subject.options[0].textContent = dept.value ? "Choose a subject…" : "Choose a department first";
            subject.disabled = !dept.value;
            revalidate(dept);
            loadTeachers();
        });
        subject.addEventListener("change", function () { revalidate(subject); loadTeachers(); });
        teacher.addEventListener("change", function () { showTeacherInfo(teacher); revalidate(teacher); });
        showTeacherInfo(teacher);
    }

    // Other forms with a teacher list carrying data-info (substitute).
    document.addEventListener("change", function (e) {
        var s = e.target.closest("form[data-teacher-picker] [data-ap-teacher]");
        if (s) showTeacherInfo(s);

        // Office hours / duty panels on a teacher's slot.
        var kind = e.target.closest("[data-kind]");
        if (kind) {
            var form = kind.closest("form");
            $$("[data-kind-panel]", form).forEach(function (p) { p.hidden = p.getAttribute("data-kind-panel") !== kind.value; });
        }

        // Timetable switcher: go to the chosen class / teacher, same week.
        var nav = e.target.closest("select[data-navigate]");
        if (nav && nav.value) {
            var week = nav.getAttribute("data-week");
            var url = nav.getAttribute("data-navigate") + encodeURIComponent(nav.value) + (week ? "?week=" + encodeURIComponent(week) : "");
            if (window.App && App.navigate) {
                App.navigate(url).then(function (ok) {
                    if (ok) return;
                    // Stayed on the page: show the current choice again.
                    Array.prototype.forEach.call(nav.options, function (o) { o.selected = o.defaultSelected; });
                });
            } else window.location.href = url;
        }
    });

    // P.E. equipment checklist: add / remove rows (saved with the details form).
    function addEquipment(box) {
        var input = box.querySelector("[data-equipment-new]");
        var name = (input.value || "").trim();
        if (!name) { input.focus(); return; }
        var key = "n" + Date.now() + Math.floor(Math.random() * 1000);
        var li = document.createElement("li");
        li.className = "pe-equip__row";
        li.innerHTML = '<input type="checkbox" name="Equipment[' + key + '].Checked" value="true" aria-label="Ready" />' +
            '<input class="input input--sm" name="Equipment[' + key + '].Name" maxlength="100" dir="auto" aria-label="Equipment item" />' +
            '<button class="icon-btn icon-btn--danger" type="button" data-equipment-remove aria-label="Remove item">' +
            '<svg class="icon" aria-hidden="true"><use href="#i-x"></use></svg></button>';
        li.querySelector("input[type=text], input:not([type])").value = name;
        box.querySelector("[data-equipment-list]").appendChild(li);
        var empty = box.querySelector("[data-equipment-empty]");
        if (empty) empty.hidden = true;
        input.value = "";
        input.focus();
    }
    document.addEventListener("click", function (e) {
        var add = e.target.closest("[data-equipment-add]");
        if (add) { addEquipment(add.closest("[data-equipment]")); return; }
        var rm = e.target.closest("[data-equipment-remove]");
        if (rm) {
            var box = rm.closest("[data-equipment]");
            rm.closest("li").remove();
            var empty = box.querySelector("[data-equipment-empty]");
            if (empty) empty.hidden = box.querySelectorAll(".pe-equip__row").length > 0;
        }
    });
    document.addEventListener("keydown", function (e) {
        // Enter in "add item" adds the item instead of submitting the form.
        if (e.key === "Enter" && e.target.matches("[data-equipment-new]")) { e.preventDefault(); addEquipment(e.target.closest("[data-equipment]")); }
    });

    // Belongings: the Subject list follows the chosen Department (subjects come from the server with each department).
    document.addEventListener("change", function (e) {
        var dept = e.target.closest("select[data-subject-source]");
        if (!dept) return;
        var target = dept.form && dept.form.querySelector("[data-subject-target]");
        if (!target) return;
        var o = dept.options[dept.selectedIndex];
        var list = [];
        try { list = JSON.parse((o && o.getAttribute("data-subjects")) || "[]"); } catch (err) { list = []; }
        fill(target, list, "");
        target.options[0].textContent = dept.value ? "Choose a subject…" : "Choose a department first";
        target.disabled = !dept.value;
    });

    // Instant filter for card grids (class picker).
    document.addEventListener("input", function (e) {
        var input = e.target.closest("input[data-filter-cards]");
        if (!input) return;
        var grid = document.querySelector(input.getAttribute("data-filter-cards"));
        var term = input.value.trim().toLowerCase();
        $$("[data-card-text]", grid).forEach(function (card) {
            card.hidden = term !== "" && card.getAttribute("data-card-text").toLowerCase().indexOf(term) < 0;
        });
    });

    // ------------------------------------------------------------------ periods: dependent fields, class switcher
    // An element with data-show-if="Scope=ThisClass" is shown only while that radio choice is checked in its form.
    function syncShowIf(root) {
        $$("[data-show-if]", root).forEach(function (el) {
            var parts = el.getAttribute("data-show-if").split("=");
            var form = el.closest("form") || document;
            var checked = form.querySelector('input[name="' + parts[0] + '"]:checked');
            el.hidden = !checked || checked.value !== parts[1];
        });
    }
    document.addEventListener("change", function (e) {
        if (e.target.matches("input[type=radio]") && e.target.form) syncShowIf(e.target.form);
        var nav = e.target.closest("select[data-navigate-query]");
        if (nav) {
            var url = nav.value ? nav.getAttribute("data-navigate-query") + encodeURIComponent(nav.value) : nav.getAttribute("data-navigate-empty");
            if (window.App && App.navigate) App.navigate(url); else window.location.href = url;
        }
    });

    // ------------------------------------------------------------------ class timetable: drag a lesson onto a free period
    // Only a shortcut: the server checks the move exactly like the Move form (period runs that day, class and teacher free).
    var dragId = null;
    function dropTarget(e) { return dragId ? e.target.closest("[data-drop-slot]") : null; }
    document.addEventListener("dragstart", function (e) {
        var cell = e.target.closest && e.target.closest("[data-move-session]");
        if (!cell) return;
        dragId = cell.getAttribute("data-move-session");
        e.dataTransfer.effectAllowed = "move";
        e.dataTransfer.setData("text/plain", dragId);
        var grid = cell.closest("[data-tt-dnd]");
        if (grid) grid.classList.add("is-dragging");
    });
    document.addEventListener("dragend", function () {
        dragId = null;
        $$(".is-dragging, .is-drop-target").forEach(function (el) { el.classList.remove("is-dragging", "is-drop-target"); });
    });
    document.addEventListener("dragover", function (e) {
        var t = dropTarget(e);
        if (!t) return;
        e.preventDefault();
        e.dataTransfer.dropEffect = "move";
        t.classList.add("is-drop-target");
    });
    document.addEventListener("dragleave", function (e) {
        var t = dropTarget(e);
        if (t && !t.contains(e.relatedTarget)) t.classList.remove("is-drop-target");
    });
    document.addEventListener("drop", function (e) {
        var t = dropTarget(e);
        if (!t) return;
        e.preventDefault();
        var id = dragId;
        var token = document.querySelector("#tt-dnd-token input[name=__RequestVerificationToken]");
        if (!token) return;
        var body = new FormData();
        body.append("__RequestVerificationToken", token.value);
        body.append("Day", t.getAttribute("data-drop-day"));
        body.append("SlotId", t.getAttribute("data-drop-slot"));
        body.append("DragDrop", "true");
        t.classList.add("is-busy");
        fetch("/timetable/sessions/" + encodeURIComponent(id) + "/move", { method: "POST", body: body, headers: { "X-Requested-With": "XMLHttpRequest" } })
            .then(function (r) { return r.json().catch(function () { return { success: false, message: "The lesson could not be moved (" + r.status + ")." }; }); })
            .then(function (d) {
                if (d.success) {
                    try { sessionStorage.setItem("sm.toasts", JSON.stringify([{ m: d.message, t: "success" }])); } catch (err) { /* storage blocked */ }
                    window.location.reload();
                } else {
                    t.classList.remove("is-busy");
                    if (window.App) App.toast(d.message || "The lesson could not be moved.", "error");
                }
            })
            .catch(function () { t.classList.remove("is-busy"); if (window.App) App.toast("No connection to the server. Nothing was moved.", "error"); });
    });

    // ---------------------------------------------------------------- Add Staff Member (Views/Staff/Create.cshtml)
    // Shows only the fields of the chosen category, employment type and working-hours type. Hidden fields are disabled,
    // so they are neither validated nor sent (Fixed and Flexible each have their own start / end inputs).
    function syncStaffCreate(form) {
        function value(name) { var c = form.querySelector("[name=" + name + "]:checked"); return c ? c.value : ""; }
        function show(nodes, on) {
            nodes.forEach(function (n) {
                n.hidden = !on;
                $$("input, select, textarea", n).forEach(function (i) { i.disabled = !on; });
            });
        }
        var cat = value("Category");
        show($$("[data-sf-for=Academic]", form), cat === "Academic");
        show($$("[data-sf-for=Management]", form), cat === "Management");
        $$("[data-sf-for=none]", form).forEach(function (n) { n.hidden = !!cat; });
        var type = value("EmploymentType");
        show($$("[data-sf-type-for=FullTime]", form), type === "FullTime");
        show($$("[data-sf-type-for=PartTime]", form), type === "PartTime");
        var hours = value("WorkingHoursType");
        show($$("[data-sf-hours-for=Fixed]", form), hours === "Fixed");
        show($$("[data-sf-hours-for=Flexible]", form), hours === "Flexible");
        // The contract cannot end before it starts: the end date picker starts at the start date.
        var start = form.querySelector("[data-sf-start]"), end = form.querySelector("[data-sf-end]");
        if (start && end) end.setAttribute("min", start.value || "1980-01-01");
        // Management → + Add New Position: the title field (kept, but not sent, when another position is chosen).
        var position = form.querySelector("[data-sf-position]");
        show($$("[data-sf-new-position]", form), cat === "Management" && !!position && position.value === "new");
        syncProbation(form, start, end);
    }

    var MONTH_ABBR = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];
    function isoDate(value) {
        var m = /^(\d{4})-(\d{2})-(\d{2})$/.exec(value || "");
        return m ? new Date(Date.UTC(+m[1], +m[2] - 1, +m[3])) : null;
    }
    function longDate(d) { return d.getUTCDate() + " " + MONTH_ABBR[d.getUTCMonth()] + " " + d.getUTCFullYear(); }

    /**
     * Probation: 30 / 60 / 90 days reveal the Probation Period Dates. The start follows the contract start until it is
     * changed by hand; the end is start + days − 1 (both days counted), the same rule the server uses to save it.
     */
    function syncProbation(form, contractStart, contractEnd) {
        var panel = form.querySelector("[data-sf-probation-dates]");
        if (!panel) return;
        var checked = form.querySelector("[data-sf-probation]:checked");
        var days = checked && checked.value ? parseInt(checked.value, 10) : 0;
        var startField = panel.querySelector("[data-sf-probation-start]");
        var endField = panel.querySelector("[data-sf-probation-end]");
        var summary = panel.querySelector("[data-sf-probation-summary]");
        var warning = panel.querySelector("[data-sf-probation-warning]");
        panel.hidden = !days;
        startField.disabled = !days;
        var cs = contractStart ? contractStart.value : "", ce = contractEnd ? contractEnd.value : "";
        startField.setAttribute("min", cs || "1980-01-01");
        if (ce) startField.setAttribute("max", ce); else startField.removeAttribute("max");
        if (days && (startField.getAttribute("data-follow") !== "false" || !startField.value) && startField.value !== cs) {
            startField.value = cs;
            startField.setAttribute("data-follow", "true");
            if (window.ThrydUI) window.ThrydUI.sync(startField);
        }
        var s = isoDate(startField.value);
        var e = s && days ? new Date(s.getTime() + (days - 1) * 86400000) : null;
        endField.value = e ? longDate(e) : "";
        summary.textContent = e ? days + " days: " + longDate(s) + " – " + longDate(e) + " (both days included)."
            : "Calculated from the start date: the start and end days are both included.";
        var problem = "";
        var c0 = isoDate(cs), c1 = isoDate(ce);
        if (s && c0 && s < c0) problem = "The probation period cannot start before the contract start date.";
        else if (e && c1 && e > c1) problem = "This probation period would end after the contract end date (" + longDate(c1) + "). Choose a shorter period or a later start.";
        warning.textContent = problem;
        warning.hidden = !problem || !days;
    }

    function initStaffCreate(form) {
        if (form.hasAttribute("data-sf-ready")) return;
        form.setAttribute("data-sf-ready", "");
        form.addEventListener("change", function (e) {
            // A probation start chosen by hand stops following the contract start (choosing the contract start again resumes it).
            if (e.target.matches("[data-sf-probation-start]")) {
                var cs = form.querySelector("[data-sf-start]");
                e.target.setAttribute("data-follow", e.target.value && cs && e.target.value !== cs.value ? "false" : "true");
            }
            if (e.target.matches("[data-sf-category], [data-sf-type], [data-sf-hours], [data-sf-start], [data-sf-end], [data-sf-position], [data-sf-probation], [data-sf-probation-start]"))
                syncStaffCreate(form);
        });
        // A start date that differs from the contract start (e.g. after a failed save) is kept as chosen.
        var ps = form.querySelector("[data-sf-probation-start]"), cs = form.querySelector("[data-sf-start]");
        if (ps && ps.value && cs && ps.value !== cs.value) ps.setAttribute("data-follow", "false");
        syncStaffCreate(form);
    }

    function init(root) {
        syncShowIf(root);
        $$("form[data-staff-create]", root).forEach(initStaffCreate);
        $$("[data-dept-picker]", root).forEach(initDeptPicker);
        $$("form[data-assign-period]", root).forEach(initAssignPeriod);
        $$("form[data-teacher-picker] [data-ap-teacher]", root).forEach(showTeacherInfo);
        initTimeLinks(root);
    }

    document.addEventListener("app:enhance", function (e) { init(e.detail || document); });
})();
