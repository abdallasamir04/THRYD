/*
 * HR → HR Overview.
 *  - Filters: app.js (form[data-list-filter]) reloads only #hr-body on every change. This script runs first (capture
 *    phase) to show / enable the From–To fields for "Custom dates" (prefilled with the period on screen) and to switch the
 *    period to Custom when a date is edited. Disabled fields are not sent, so a preset never carries stale dates.
 *  - Chart tooltips: each mark (Views/Hr/Charts) carries its figures in data-tip-title / data-tip; one shared fixed tooltip
 *    shows them on hover and keyboard focus. Every mark stays a plain link; without JavaScript its aria-label carries them.
 */
(function () {
    "use strict";

    var doc = document;
    var form = doc.querySelector("[data-hr-filters]");

    // ------------------------------------------------------------------ filters
    if (form) {
        var period = form.querySelector("[data-hr-period]");
        var custom = form.querySelectorAll("[data-hr-custom]");
        var from = form.querySelector("[name=from]");
        var to = form.querySelector("[name=to]");

        var showCustom = function (on) {
            custom.forEach(function (f) {
                f.hidden = !on;
                f.querySelectorAll("input").forEach(function (i) { i.disabled = !on; });
            });
        };

        // The range on screen (the body reports the dates it was counted for).
        var shownRange = function () {
            var r = doc.querySelector("#hr-body [data-hr-range]");
            return r ? { from: r.getAttribute("data-from"), to: r.getAttribute("data-to") } : null;
        };

        doc.addEventListener("change", function (e) {
            if (!form.contains(e.target)) return;
            if (e.target === period) {
                var on = period.value === "custom";
                if (on && !from.value && !to.value) {
                    var r = shownRange();
                    if (r) { from.value = r.from; to.value = r.to; }
                }
                showCustom(on);
            } else if ((e.target === from || e.target === to) && period.value !== "custom") {
                period.value = "custom";
                showCustom(true);
            }
        }, true);

        // Reset: back to the defaults without a full reload when app.js is present.
        var reset = form.querySelector("[data-hr-reset]");
        if (reset) {
            reset.addEventListener("click", function (e) {
                if (e.ctrlKey || e.metaKey) return;
                e.preventDefault();
                form.querySelectorAll("select").forEach(function (s) { s.value = s.name === "period" ? "30" : ""; });
                from.value = ""; to.value = "";
                showCustom(false);
                form.dispatchEvent(new Event("submit", { cancelable: true, bubbles: true }));
            });
        }
    }

    // ------------------------------------------------------------------ chart tooltips
    // A chart mark carries its tooltip as data-tip-title and data-tip (lines separated by a new line). The text is set with
    // textContent, never as HTML. A line-chart day is anchored at its highest point; other marks at the pointer or the mark.
    var tip = null, current = null;

    function element() {
        if (!tip) {
            tip = doc.createElement("div");
            tip.className = "hr-charttip";
            tip.id = "hr-charttip";
            tip.setAttribute("role", "tooltip");
            tip.hidden = true;
            doc.body.appendChild(tip);
        }
        return tip;
    }

    function anchorOf(mark) {
        var dots = mark.querySelectorAll(".hr-line__dot");
        if (dots.length) {
            var top = null;
            dots.forEach(function (d) { var r = d.getBoundingClientRect(); if (!top || r.top < top.top) top = r; });
            var col = mark.getBoundingClientRect();
            return { left: col.left, width: col.width, top: top.top, bottom: top.bottom };
        }
        return mark.getBoundingClientRect();
    }

    function place(mark, x, y) {
        var t = tip.getBoundingClientRect();
        var margin = 8, vw = doc.documentElement.clientWidth, vh = doc.documentElement.clientHeight;
        var r = anchorOf(mark);
        var cx = typeof x === "number" && !mark.querySelector(".hr-line__dot") ? x : r.left + r.width / 2;
        var top = (typeof y === "number" && !mark.querySelector(".hr-line__dot") ? y : r.top) - t.height - 12;
        if (top < margin) top = Math.min((typeof y === "number" ? y : r.bottom) + 16, vh - t.height - margin);
        tip.style.left = Math.round(Math.min(Math.max(margin, cx - t.width / 2), vw - t.width - margin)) + "px";
        tip.style.top = Math.round(top) + "px";
    }

    function show(mark, x, y) {
        var el = element();
        el.textContent = "";
        var title = doc.createElement("strong");
        title.textContent = mark.getAttribute("data-tip-title") || "";
        el.appendChild(title);
        (mark.getAttribute("data-tip") || "").split(/\r?\n/).forEach(function (line) {
            if (!line) return;
            var row = doc.createElement("span");
            row.textContent = line;
            el.appendChild(row);
        });
        el.hidden = false;
        if (current && current !== mark) current.classList.remove("is-active");
        current = mark;
        mark.classList.add("is-active");
        mark.setAttribute("aria-describedby", el.id);
        place(mark, x, y);
    }

    function hide() {
        if (current) { current.removeAttribute("aria-describedby"); current.classList.remove("is-active"); }
        current = null;
        if (tip) tip.hidden = true;
    }

    function markOf(target) { return target && target.closest ? target.closest("[data-tip-title]") : null; }

    doc.addEventListener("pointermove", function (e) {
        if (e.pointerType === "touch") return; // a tap opens the records
        var mark = markOf(e.target);
        if (mark) show(mark, e.clientX, e.clientY);
        else if (current) hide();
    });
    doc.addEventListener("focusin", function (e) {
        var mark = markOf(e.target);
        if (mark) show(mark); else if (current) hide();
    });
    doc.addEventListener("focusout", function (e) { if (markOf(e.target) === current) hide(); });
    doc.addEventListener("keydown", function (e) { if (e.key === "Escape") hide(); });
    doc.addEventListener("scroll", hide, true);
    window.addEventListener("resize", hide);
})();
