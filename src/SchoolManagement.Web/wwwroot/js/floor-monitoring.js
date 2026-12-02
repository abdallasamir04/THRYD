/*
 * Floor Monitoring Workflow dialogs.
 *  - [data-show-when="Name=value"]: a follow-up field shown only while the radio group "Name" has that answer (late arrival →
 *    arrival time, "No" → describe the issue, assistance → details, Other → custom destination). The server sets the same
 *    initial state, and validates again; a hidden field's value is ignored by the server.
 *  - [data-fmw-delay-from="HH:mm"]: the late arrival's delay, shown next to the arrival time (display only).
 * The board itself reloads through floor-audit.js ([data-fa-live]) and app.js ([data-ajax-list]) after each save.
 */
(function () {
    "use strict";

    var doc = document;

    function checked(form, name) {
        var input = form.querySelector('input[name="' + name + '"]:checked');
        return input ? input.value : null;
    }

    function sync(form) {
        Array.prototype.forEach.call(form.querySelectorAll("[data-show-when]"), function (el) {
            var rule = el.getAttribute("data-show-when").split("=");
            el.hidden = checked(form, rule[0]) !== rule[1];
        });
    }

    function minutes(hhmm) {
        var m = /^(\d{1,2}):(\d{2})/.exec(hhmm || "");
        return m ? parseInt(m[1], 10) * 60 + parseInt(m[2], 10) : null;
    }

    function delay(input) {
        var hint = input.parentNode.querySelector("[data-fmw-delay]");
        var from = minutes(input.getAttribute("data-fmw-delay-from"));
        var at = minutes(input.value);
        if (!hint || from === null || at === null) return;
        hint.textContent = at > from ? (at - from) + " min late" : "A late arrival is after the lesson's start.";
    }

    doc.addEventListener("change", function (e) {
        var form = e.target.closest && e.target.closest("[data-fmw-form]");
        if (!form) return;
        sync(form);
        if (e.target.matches("[data-fmw-delay-from]")) delay(e.target);
    });
    doc.addEventListener("input", function (e) {
        if (e.target.matches && e.target.matches("[data-fmw-delay-from]")) delay(e.target);
    });
})();
