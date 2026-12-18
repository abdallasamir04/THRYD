/*
 * Health & Clinic staff notices (icons rendered by HealthNoticeUi). A click asks the server for the notice text
 * (POST /health-notices/reveal, antiforgery token from the page): the server checks reach, approval and consent again and
 * logs the display before answering; nothing is cached here. The text is inserted with textContent only.
 */
(function () {
    "use strict";
    var doc = document;
    var dialog = null;

    function token(button) {
        var host = button.closest("[data-hn-scope]");
        var input = (host && host.querySelector("input[name=__RequestVerificationToken]")) || doc.querySelector(".hn-host input[name=__RequestVerificationToken]")
            || doc.querySelector("input[name=__RequestVerificationToken]");
        return input ? input.value : "";
    }

    function el(tag, cls, text) {
        var e = doc.createElement(tag);
        if (cls) e.className = cls;
        if (text != null) e.textContent = text;
        return e;
    }

    function ensureDialog() {
        if (dialog) return dialog;
        dialog = doc.createElement("dialog");
        dialog.className = "modal hn-dialog";
        dialog.setAttribute("aria-labelledby", "hn-title");
        var content = el("div", "modal__content");
        var head = el("div", "modal__head");
        var titles = el("div");
        var title = el("h2", "modal__title", "Health notice");
        title.id = "hn-title";
        var sub = el("p", "modal__sub");
        sub.setAttribute("data-hn-name", "");
        sub.dir = "auto";
        titles.appendChild(title);
        titles.appendChild(sub);
        head.appendChild(titles);
        var body = el("div", "modal__body");
        var list = el("ul", "hn-dialog__list");
        list.setAttribute("data-hn-list", "");
        body.appendChild(list);
        body.appendChild(el("p", "hn-dialog__foot-note", "For more, contact the school clinic. This display is logged."));
        var foot = el("div", "modal__foot");
        var close = el("button", "btn btn--primary", "Close");
        close.type = "button";
        close.addEventListener("click", function () { dialog.close(); });
        foot.appendChild(close);
        content.appendChild(head);
        content.appendChild(body);
        content.appendChild(foot);
        dialog.appendChild(content);
        dialog.addEventListener("click", function (e) { if (e.target === dialog) dialog.close(); });
        doc.body.appendChild(dialog);
        return dialog;
    }

    function show(data) {
        var d = ensureDialog();
        d.querySelector("[data-hn-name]").textContent = data.student || "";
        var list = d.querySelector("[data-hn-list]");
        list.textContent = "";
        (data.notices || []).forEach(function (n) {
            var li = el("li", "hn-dialog__item");
            var notice = el("p", "hn-dialog__notice", n.notice);
            notice.dir = "auto";
            li.appendChild(notice);
            if (n.action) { var a = el("p", "hn-dialog__action", "Action: " + n.action); a.dir = "auto"; li.appendChild(a); }
            li.appendChild(el("p", "hn-dialog__meta", "Severity: " + n.severity + (n.epinephrine ? " · Epinephrine auto-injector" : "")));
            list.appendChild(li);
        });
        d.showModal();
        d.querySelector(".modal__foot .btn").focus();
    }

    function fail(message) {
        if (window.App && App.alert) App.alert({ title: "Health notice", message: message || "This health notice is not available." });
    }

    doc.addEventListener("click", function (e) {
        var button = e.target.closest && e.target.closest("[data-hn-student]");
        if (!button) return;
        e.preventDefault();
        e.stopPropagation();
        if (button.disabled) return;
        button.disabled = true;
        var body = new URLSearchParams();
        body.append("studentId", button.getAttribute("data-hn-student"));
        body.append("location", button.getAttribute("data-hn-location"));
        body.append("__RequestVerificationToken", token(button));
        fetch("/health-notices/reveal", {
            method: "POST", credentials: "same-origin", cache: "no-store",
            headers: { "X-Requested-With": "XMLHttpRequest", "Content-Type": "application/x-www-form-urlencoded" },
            body: body.toString(),
        })
            .then(function (r) { return r.json().catch(function () { return { success: false }; }); })
            .then(function (data) { if (data && data.success) show(data); else fail(data && data.message); })
            .catch(function () { fail(); })
            .then(function () { button.disabled = false; });
    }, true);

    /** The interaction id of the list inside el (sent back by an automatic refresh of that same list). */
    window.HealthNotices = {
        interaction: function (el) {
            var host = el && el.querySelector("[data-hn-interaction]");
            return host ? host.getAttribute("data-hn-interaction") : "";
        },
    };
})();
