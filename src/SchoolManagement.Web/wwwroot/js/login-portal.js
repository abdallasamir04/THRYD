/*
 * THRYD sign-in portal (Views/Account/Login.cshtml).
 *  - Theme: the application's own preference (localStorage "sm.theme": light | dark | system, as in app.js and
 *    theme-init.js), so the portal and the app always agree; no separate setting.
 *  - Show / hide password, Caps Lock hint, field checks before sending, and a loading state while signing in.
 * Every decision about who may sign in is made on the server.
 */
(function () {
    "use strict";

    var doc = document;
    var root = doc.documentElement;
    var KEY = "sm.theme";

    // ------------------------------------------------------------------ theme
    function preference() { try { return localStorage.getItem(KEY) || "light"; } catch (e) { return "light"; } }
    function applyTheme(pref) {
        var dark = pref === "dark" || (pref === "system" && window.matchMedia && window.matchMedia("(prefers-color-scheme: dark)").matches);
        root.setAttribute("data-theme", dark ? "dark" : "light");
        root.setAttribute("data-theme-pref", pref);
        Array.prototype.forEach.call(doc.querySelectorAll("[data-theme-toggle]"), function (b) {
            var label = dark ? "Switch to light mode" : "Switch to dark mode";
            b.setAttribute("aria-pressed", dark ? "true" : "false");
            b.setAttribute("aria-label", label);
            b.setAttribute("title", label);
        });
    }
    doc.addEventListener("click", function (e) {
        if (!e.target.closest("[data-theme-toggle]")) return;
        var next = root.getAttribute("data-theme") === "dark" ? "light" : "dark";
        try { localStorage.setItem(KEY, next); } catch (err) { /* storage blocked: this page only */ }
        applyTheme(next);
    });
    if (window.matchMedia) {
        window.matchMedia("(prefers-color-scheme: dark)").addEventListener("change", function () {
            if (preference() === "system") applyTheme("system");
        });
    }
    // Changed in another tab of THRYD: follow it.
    window.addEventListener("storage", function (e) { if (e.key === KEY) applyTheme(preference()); });
    applyTheme(preference());

    // ------------------------------------------------------------------ form
    var form = doc.querySelector("[data-lp-form]");
    if (!form) return;
    var email = form.querySelector("#Email");
    var password = form.querySelector("#Password");
    var submit = form.querySelector("[data-lp-submit]");
    var submitText = form.querySelector("[data-lp-submit-text]");
    var caps = doc.getElementById("Password-caps");
    var sending = false;

    var reveal = form.querySelector("[data-pw-toggle]");
    if (reveal) {
        reveal.addEventListener("click", function () {
            var show = password.type === "password";
            password.type = show ? "text" : "password";
            reveal.setAttribute("aria-pressed", show ? "true" : "false");
            reveal.setAttribute("aria-label", show ? "Hide password" : "Show password");
            reveal.setAttribute("title", show ? "Hide password" : "Show password");
            password.focus();
        });
    }

    function capsHint(e) {
        if (!caps || !e.getModifierState) return;
        caps.hidden = !e.getModifierState("CapsLock");
    }
    password.addEventListener("keydown", capsHint);
    password.addEventListener("keyup", capsHint);
    password.addEventListener("blur", function () { if (caps) caps.hidden = true; });

    function setError(input, message) {
        var box = doc.getElementById(input.id + "-error");
        if (message) {
            input.setAttribute("aria-invalid", "true");
            if (box) { box.textContent = message; box.hidden = false; }
        } else {
            input.removeAttribute("aria-invalid");
            if (box) { box.textContent = ""; box.hidden = true; }
        }
    }
    function check(input) {
        var value = input.value.trim();
        if (input === email) {
            if (!value) return "Enter your email address.";
            if (input.validity && input.validity.typeMismatch) return "Enter a valid email address, like name@school.com.";
            return "";
        }
        return input.value ? "" : "Enter your password.";
    }
    [email, password].forEach(function (input) {
        input.addEventListener("input", function () { if (input.getAttribute("aria-invalid") === "true") setError(input, check(input)); });
        input.addEventListener("blur", function () { if (input.value) setError(input, check(input)); });
    });

    function busy(on) {
        sending = on;
        submit.setAttribute("aria-busy", on ? "true" : "false");
        submit.disabled = on;
        submitText.textContent = on ? "Signing in…" : "Sign in";
    }

    form.addEventListener("submit", function (e) {
        if (sending) { e.preventDefault(); return; }
        var first = null;
        [email, password].forEach(function (input) {
            var message = check(input);
            setError(input, message);
            if (message && !first) first = input;
        });
        if (first) { e.preventDefault(); first.focus(); return; }
        // The button is disabled after the submit has started, so the form is still sent; this only blocks double sends.
        window.setTimeout(function () { busy(true); }, 0);
    });
    // Back / forward cache: never come back to a spinning button.
    window.addEventListener("pageshow", function () { busy(false); });
})();
