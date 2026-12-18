/*
 * Timetables Center (every category; Class Timetables included): select all / none, per-stage selection on Class
 * Timetables, the selected count, and a THRYD toast while a ZIP is prepared (the server builds the PDFs, then the browser
 * downloads the file; the page stays where it is).
 *
 * One selection for the page: the data-tt-item checkboxes (form="tt-download"). Select all ticks every shown timetable;
 * a stage's checkbox (data-tt-stage, inside data-tt-group) ticks the shown timetables of that stage. Download selected
 * sends only ticked, shown timetables, so a filter can never add hidden ones to a download.
 * The un-ticked timetables of a category are remembered for this browser tab (sessionStorage), so changing a filter,
 * the dates or the day (a page reload) keeps the choice instead of ticking everything again; new timetables start ticked.
 * Revision Timetables use the toast (data-preparing on PDF links) and the Print button (data-print).
 */
(function () {
    "use strict";

    var all = document.querySelector("[data-tt-all]");
    var items = Array.prototype.slice.call(document.querySelectorAll("[data-tt-item]"));
    var count = document.querySelector("[data-tt-count]");
    var holder = document.querySelector("[data-weeks]");
    var weeks = holder ? parseInt(holder.getAttribute("data-weeks"), 10) || 1 : 1;
    var selectedButton = document.querySelector('button[form="tt-download"]');
    var groups = Array.prototype.slice.call(document.querySelectorAll("[data-tt-group]")).map(function (g) {
        return { box: g.querySelector("[data-tt-stage]"), items: Array.prototype.slice.call(g.querySelectorAll("[data-tt-item]")) };
    });

    // ---- remembered un-ticked timetables (per category, this tab only)
    var categoryField = document.querySelector('#tt-download input[name="category"]');
    var storeKey = categoryField ? "thryd.timetables.unselected." + categoryField.value : null;

    function readStore() {
        if (!storeKey) return [];
        try { return JSON.parse(window.sessionStorage.getItem(storeKey) || "[]") || []; } catch (e) { return []; }
    }

    function writeStore() {
        if (!storeKey) return;
        // Timetables not shown now (filtered out) keep what was remembered for them.
        var shown = {};
        items.forEach(function (i) { shown[i.value] = true; });
        var keep = readStore().filter(function (id) { return !shown[id]; });
        items.forEach(function (i) { if (!i.checked) keep.push(i.value); });
        try { window.sessionStorage.setItem(storeKey, JSON.stringify(keep)); } catch (e) { /* storage unavailable: selection still works */ }
    }

    var unselected = {};
    readStore().forEach(function (id) { unselected[id] = true; });
    items.forEach(function (i) { if (unselected[i.value]) i.checked = false; });

    function tri(box, list) {
        if (!box) return;
        var n = list.filter(function (i) { return i.checked; }).length;
        box.checked = list.length > 0 && n === list.length;
        box.indeterminate = n > 0 && n < list.length;
    }

    function update() {
        var n = items.filter(function (i) { return i.checked; }).length;
        var docs = n * weeks;
        if (count) count.textContent = n + " of " + items.length + " selected · " + docs + " PDF" + (docs === 1 ? "" : "s") +
            (weeks > 1 ? " × " + weeks + " weeks" : "") + (docs > 1 ? " in one ZIP" : "");
        tri(all, items);
        groups.forEach(function (g) { tri(g.box, g.items); });
        if (selectedButton) selectedButton.disabled = n === 0;
    }

    function changed() { update(); writeStore(); }

    if (all) all.addEventListener("change", function () {
        items.forEach(function (i) { i.checked = all.checked; });
        changed();
    });
    groups.forEach(function (g) {
        if (g.box) g.box.addEventListener("change", function () {
            g.items.forEach(function (i) { i.checked = g.box.checked; });
            changed();
        });
    });
    items.forEach(function (i) { i.addEventListener("change", changed); });
    update();

    document.addEventListener("click", function (e) {
        var el = e.target.closest("[data-preparing]");
        if (el && window.App && App.toast) App.toast(el.getAttribute("data-preparing"), "info");
        // Revision timetable: Print (its print styles keep the timetable on one A4 landscape page).
        if (e.target.closest("[data-print]")) window.print();
    });
})();
