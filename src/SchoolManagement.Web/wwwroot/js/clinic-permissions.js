/*
 * Health & Clinic → Permissions: the account editor. Nothing is saved while ticking: this script only keeps the summary
 * (what will be given / taken away), the group counts and the unsaved-changes state up to date, fills a role template in as a
 * starting selection, selects or clears a group, and filters the list. Save posts the form; the server sets the account's
 * access to exactly the ticked permissions and refuses a save made on an older state.
 */
(function () {
    "use strict";
    var form = document.querySelector("[data-pa-editor]");
    if (!form) return;
    var summary = document.querySelector("[data-pa-summary]");
    var boxes = Array.prototype.slice.call(form.querySelectorAll("input[type=checkbox][name=Permissions]"));
    var saveBtn = form.querySelector("[data-pa-save]");
    var resetBtn = form.querySelector("[data-pa-reset]");
    var templateKey = form.querySelector("[data-pa-template-key]");

    function el(tag, text) { var e = document.createElement(tag); e.textContent = text; return e; }

    function refresh() {
        var added = [], removed = [];
        boxes.forEach(function (b) {
            var was = b.getAttribute("data-initial") === "1";
            var li = b.closest("[data-pa-perm]");
            var change = li && li.querySelector("[data-pa-change]");
            li.classList.toggle("is-added", b.checked && !was);
            li.classList.toggle("is-removed", !b.checked && was);
            if (change) {
                if (b.checked && !was) { change.hidden = false; change.className = "hc-pill hc-pill--ok"; change.textContent = "Will be given"; }
                else if (!b.checked && was) { change.hidden = false; change.className = "hc-pill hc-pill--bad"; change.textContent = "Will be taken away"; }
                else { change.hidden = true; change.textContent = ""; }
            }
            if (b.checked && !was) added.push(b.getAttribute("data-name"));
            if (!b.checked && was) removed.push(b.getAttribute("data-name"));
        });
        form.querySelectorAll("[data-pa-group]").forEach(function (g) {
            var all = g.querySelectorAll("input[type=checkbox][name=Permissions]");
            var on = g.querySelectorAll("input[type=checkbox][name=Permissions]:checked").length;
            var count = g.querySelector("[data-pa-count]");
            if (count) { count.textContent = on + " of " + all.length; count.classList.toggle("hc-pill--ok", on > 0); }
        });
        var dirty = added.length + removed.length > 0;
        var state = form.querySelector("[data-pa-state]");
        state.classList.toggle("is-dirty", dirty);
        state.classList.toggle("is-clean", !dirty);
        form.querySelector("[data-pa-state-text]").textContent = dirty
            ? "Unsaved changes: " + added.length + " to give, " + removed.length + " to take away"
            : "No unsaved changes";
        if (saveBtn) saveBtn.disabled = !dirty;
        if (resetBtn) resetBtn.hidden = !dirty;
        if (!summary) return;
        fill("added", added);
        fill("removed", removed);
    }

    function fill(kind, names) {
        var box = summary.querySelector("[data-pa-" + kind + "-box]");
        var list = summary.querySelector("[data-pa-" + kind + "]");
        summary.querySelector("[data-pa-" + kind + "-n]").textContent = names.length;
        list.textContent = "";
        names.forEach(function (n) { var li = el("li", n); li.className = kind === "added" ? "is-add" : "is-remove"; list.appendChild(li); });
        box.hidden = names.length === 0;
    }

    form.addEventListener("change", function (e) { if (e.target.name === "Permissions") refresh(); });

    // Select all / clear in a group (the buttons sit in the group's summary: keep the group from toggling).
    form.querySelectorAll("[data-pa-bulk]").forEach(function (btn) {
        btn.addEventListener("click", function (e) {
            e.preventDefault();
            e.stopPropagation();
            var on = btn.getAttribute("data-pa-bulk") === "all";
            var group = btn.closest("[data-pa-group]");
            group.querySelectorAll("input[type=checkbox][name=Permissions]").forEach(function (b) { if (!b.closest("[hidden]")) b.checked = on; });
            group.open = true;
            refresh();
        });
    });

    form.querySelectorAll("[data-pa-expand]").forEach(function (btn) {
        btn.addEventListener("click", function () {
            var open = btn.getAttribute("data-pa-expand") === "1";
            form.querySelectorAll("[data-pa-group]").forEach(function (g) { g.open = open; });
        });
    });

    // A role template replaces the selection with its permissions; the user then adjusts and saves.
    var apply = form.querySelector("[data-pa-apply]");
    var select = form.querySelector("[data-pa-template]");
    if (apply && select) {
        apply.addEventListener("click", function () {
            var opt = select.options[select.selectedIndex];
            if (!opt || !opt.value) { select.focus(); return; }
            var perms = (opt.getAttribute("data-perms") || "").split(",");
            boxes.forEach(function (b) { b.checked = perms.indexOf(b.value) >= 0; });
            if (templateKey) templateKey.value = opt.value;
            form.querySelectorAll("[data-pa-group]").forEach(function (g) {
                if (g.querySelector("input[type=checkbox][name=Permissions]:checked")) g.open = true;
            });
            refresh();
            if (window.App && App.toast) App.toast(opt.textContent.replace(/\s*\(\d+\)$/, "") + " template ticked. Adjust it, then save.", "info");
        });
    }

    if (resetBtn) {
        resetBtn.addEventListener("click", function () {
            boxes.forEach(function (b) { b.checked = b.getAttribute("data-initial") === "1"; });
            if (templateKey) templateKey.value = "";
            if (select) select.value = "";
            refresh();
        });
    }

    // Find a permission: shows matching permissions only and opens their groups.
    var find = form.querySelector("[data-pa-find]");
    if (find) {
        find.addEventListener("input", function () {
            var q = find.value.trim().toLowerCase();
            form.querySelectorAll("[data-pa-group]").forEach(function (g) {
                var any = false;
                g.querySelectorAll("[data-pa-perm]").forEach(function (li) {
                    var hit = !q || (li.getAttribute("data-find") || "").indexOf(q) >= 0;
                    li.hidden = !hit;
                    if (hit) any = true;
                });
                g.hidden = !any;
                if (q && any) g.open = true;
            });
        });
    }

    // After a successful save the page reloads with the new state; until then the summary shows the pending changes.
    form.addEventListener("submit", function () { if (saveBtn) saveBtn.setAttribute("aria-busy", "true"); });
    refresh();
})();
