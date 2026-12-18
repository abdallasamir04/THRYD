// Health & Clinic: refreshes the "Currently in clinic" board in place while the page is visible, every data-hc-refresh seconds
// (the school's setting, Settings → Workflows; 30 by default).
(function () {
    "use strict";
    var host = document.querySelector("[data-hc-board]");
    if (!host) return;
    var url = host.getAttribute("data-hc-board");
    var seconds = parseInt(host.getAttribute("data-hc-refresh") || "30", 10);
    if (!(seconds >= 10 && seconds <= 300)) seconds = 30;
    var busy = false;
    function refresh() {
        if (busy || document.hidden) return;
        busy = true;
        fetch(url, { headers: { "X-Requested-With": "XMLHttpRequest" }, credentials: "same-origin", cache: "no-store" })
            .then(function (r) { return r.ok ? r.text() : null; })
            .then(function (html) { if (html !== null) host.innerHTML = html; })
            .catch(function () { /* keep the last board; the next refresh tries again */ })
            .finally(function () { busy = false; });
    }
    setInterval(refresh, seconds * 1000);
    document.addEventListener("visibilitychange", function () { if (!document.hidden) refresh(); });
})();
