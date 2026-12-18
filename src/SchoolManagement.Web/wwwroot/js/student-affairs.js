/*
    Student Affairs page behaviour. Loaded by the module tabs (_Nav) on every Student Affairs page; it runs once even if a
    page also includes it.
      - Module tabs: arrows and fading edges when the row is wider than the page; the current tab scrolled into view.
      - Identity numbers: shown on request (Restricted details only). The server checks the permission and records who
        looked; the numbers are never part of the page until the button is used.
      - Permissions page: the number of ticked permissions next to "Give access", the fields that apply to the chosen
        grantee and scope, and "Use this template" on a role template card (it only selects the template in the form).
*/
(function () {
    "use strict";
    if (window.__safScript) return;
    window.__safScript = true;

    /* ---------------------------------------------------------------- module tabs */
    function setupTabs(nav) {
        var track = nav.querySelector("[data-saf-tabs-track]");
        if (!track) return;
        var rtl = getComputedStyle(nav).direction === "rtl";
        function update() {
            var max = track.scrollWidth - track.clientWidth;
            var pos = Math.abs(track.scrollLeft);
            nav.classList.toggle("can-prev", max > 2 && pos > 2);
            nav.classList.toggle("can-next", max > 2 && pos < max - 2);
        }
        function step(dir) {
            var by = Math.max(160, track.clientWidth * 0.6) * dir * (rtl ? -1 : 1);
            track.scrollBy({ left: by, behavior: "smooth" });
        }
        var prev = nav.querySelector("[data-saf-tabs-prev]");
        var next = nav.querySelector("[data-saf-tabs-next]");
        if (prev) prev.addEventListener("click", function () { step(-1); });
        if (next) next.addEventListener("click", function () { step(1); });
        track.addEventListener("scroll", update, { passive: true });
        window.addEventListener("resize", update);
        var current = track.querySelector('[aria-current="page"]');
        if (current && track.scrollWidth > track.clientWidth) {
            var t = current.getBoundingClientRect(), k = track.getBoundingClientRect();
            if (t.left < k.left + 40 || t.right > k.right - 40) {
                track.style.scrollBehavior = "auto";   // place it at once; only the arrows scroll smoothly
                track.scrollLeft += (t.left + t.width / 2) - (k.left + k.width / 2);
                track.style.scrollBehavior = "";
            }
        }
        update();
    }

    /* ---------------------------------------------------------------- permissions */
    function setupPermissions(form) {
        var boxes = document.querySelectorAll('input[type="checkbox"][form="' + form.id + '"]');
        var counter = document.querySelector("[data-saf-ticked]");
        var template = form.querySelector('select[name="TemplateKey"]');
        function count() {
            if (!counter) return;
            var n = 0;
            boxes.forEach(function (b) { if (b.checked) n++; });
            var usingTemplate = template && template.value;
            counter.classList.toggle("has-selection", n > 0 || !!usingTemplate);
            var strong = counter.querySelector("strong");
            var text = counter.querySelector("span");
            document.querySelectorAll("[data-saf-template-row]").forEach(function (row) {
                row.classList.toggle("is-chosen", !!usingTemplate && row.getAttribute("data-saf-template-row") === template.value);
            });
            if (usingTemplate) {
                if (strong) strong.textContent = template.options[template.selectedIndex].text;
                if (text) text.textContent = "· replaces the ticked permissions";
            } else {
                if (strong) strong.textContent = String(n);
                if (text) text.textContent = n === 1 ? "permission ticked" : "permissions ticked";
            }
        }
        boxes.forEach(function (b) { b.addEventListener("change", count); });
        if (template) template.addEventListener("change", count);

        // Show only the fields that apply to the chosen grantee and scope (all stay in the form; hidden ones are cleared
        // by nothing: the server already ignores the ones that do not apply).
        var kind = form.querySelector('select[name="GranteeKind"]');
        var scope = form.querySelector('select[name="Scope"]');
        function field(name) { var el = form.querySelector('[name="' + name + '"]'); return el ? el.closest(".field") : null; }
        function sync() {
            var k = kind ? kind.value : "StaffMember", s = scope ? scope.value : "WholeSchool";
            var show = { StaffMemberId: k === "StaffMember", StaffPositionId: k === "Position", RoleType: k === "RoleType", Stage: s === "Stage", DepartmentId: s === "Department" };
            Object.keys(show).forEach(function (n) { var f = field(n); if (f) f.hidden = !show[n]; });
        }
        if (kind) kind.addEventListener("change", sync);
        if (scope) scope.addEventListener("change", sync);
        sync();

        document.addEventListener("click", function (e) {
            var use = e.target.closest("[data-saf-use-template]");
            if (!use || !template) return;
            e.preventDefault();
            template.value = use.getAttribute("data-saf-use-template");
            template.dispatchEvent(new Event("change", { bubbles: true }));
            form.scrollIntoView({ behavior: "smooth", block: "start" });
            template.focus({ preventScroll: true });
        });
        count();
    }

    function init() {
        document.querySelectorAll("[data-saf-tabs]").forEach(setupTabs);
        var grant = document.getElementById("grant-form");
        if (grant) setupPermissions(grant);
    }
    if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", init);
    else init();

    /* ---------------------------------------------------------------- identity numbers */
    document.addEventListener("submit", function (e) {
        var form = e.target.closest("form[data-saf-reveal]");
        if (!form) return;
        e.preventDefault();
        var button = form.querySelector("button");
        if (button) button.disabled = true;
        fetch(form.action, { method: "POST", body: new FormData(form), credentials: "same-origin", headers: { "X-Requested-With": "XMLHttpRequest" } })
            .then(function (res) { return res.json(); })
            .then(function (data) {
                if (!data || !data.success) { if (button) button.disabled = false; return; }
                var scope = document.querySelector(form.getAttribute("data-saf-reveal")) || document;
                var nid = scope.querySelector("[data-saf-nid]");
                var passport = scope.querySelector("[data-saf-passport]");
                if (nid) nid.textContent = data.nationalId;
                if (passport) passport.textContent = data.passport;
                form.hidden = true;
            })
            .catch(function () { if (button) button.disabled = false; });
    });
})();
