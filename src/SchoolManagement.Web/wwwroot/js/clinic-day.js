// Health & Clinic, the clinic day: live parts (dashboard, queue, observation) refresh in place while visible and not in use;
// the photo form shows a preview and re-draws camera photos on a canvas (applies orientation, drops metadata; the server
// strips metadata again); the staff page fills the edit form from a row.
(function () {
    "use strict";

    // ---------------------------------------------------------------- live refresh
    document.querySelectorAll("[data-hc-live]").forEach(function (host) {
        var url = host.getAttribute("data-hc-live");
        var seconds = parseInt(host.getAttribute("data-hc-refresh") || "30", 10);
        if (!(seconds >= 10 && seconds <= 300)) seconds = 30;
        var busy = false;
        function inUse() {
            // Never replace what someone is typing in or has opened.
            var active = document.activeElement;
            if (active && host.contains(active) && active !== document.body) return true;
            return !!host.querySelector("details[open]");
        }
        function refresh() {
            if (busy || document.hidden || inUse()) return;
            busy = true;
            fetch(url, { headers: { "X-Requested-With": "XMLHttpRequest" }, credentials: "same-origin", cache: "no-store" })
                .then(function (r) { return r.ok ? r.text() : null; })
                .then(function (html) { if (html !== null && !inUse()) host.innerHTML = html; })
                .catch(function () { /* keep the last view; the next refresh tries again */ })
                .finally(function () { busy = false; });
        }
        setInterval(refresh, seconds * 1000);
        document.addEventListener("visibilitychange", function () { if (!document.hidden) refresh(); });
    });

    // ---------------------------------------------------------------- photo capture
    document.querySelectorAll("form[data-hc-photo]").forEach(function (form) {
        var input = form.querySelector("input[type=file]");
        var preview = form.querySelector(".hc-photo-preview");
        if (!input) return;
        var prepared = null;
        input.addEventListener("change", function () {
            prepared = null;
            var file = input.files && input.files[0];
            if (!file || !preview) return;
            var url = URL.createObjectURL(file);
            var img = new Image();
            img.onload = function () {
                preview.src = url;
                preview.hidden = false;
                // Re-encode as JPEG through a canvas: the browser applies the EXIF orientation and the copy carries no metadata.
                try {
                    var max = 2400, w = img.naturalWidth, h = img.naturalHeight;
                    var scale = Math.min(1, max / Math.max(w, h));
                    var canvas = document.createElement("canvas");
                    canvas.width = Math.round(w * scale);
                    canvas.height = Math.round(h * scale);
                    canvas.getContext("2d").drawImage(img, 0, 0, canvas.width, canvas.height);
                    canvas.toBlob(function (blob) { if (blob) prepared = blob; }, "image/jpeg", 0.9);
                } catch (e) { prepared = null; }
            };
            img.onerror = function () { preview.hidden = true; };
            img.src = url;
        });
        form.addEventListener("submit", function (ev) {
            if (!prepared || !window.FormData || !window.fetch) return;   // the plain upload still works (the server strips metadata)
            ev.preventDefault();
            var data = new FormData(form);
            data.set("file", prepared, "photo.jpg");
            var button = form.querySelector("button[type=submit]");
            if (button) button.disabled = true;
            fetch(form.action, { method: "POST", body: data, credentials: "same-origin", headers: { "X-Requested-With": "XMLHttpRequest" } })
                .then(function (r) { return r.json().catch(function () { return { ok: r.ok }; }).then(function (j) { return { status: r.status, body: j }; }); })
                .then(function (res) {
                    if (res.status >= 200 && res.status < 300) { window.location.href = (res.body && (res.body.redirect || res.body.Redirect)) || window.location.href; return; }
                    var message = (res.body && (res.body.message || res.body.Message)) || "The photo could not be saved.";
                    window.alert(message);
                    if (button) button.disabled = false;
                })
                .catch(function () { window.alert("The photo could not be saved. Check the connection and try again."); if (button) button.disabled = false; });
        });
    });

    // ---------------------------------------------------------------- staff edit
    var target = document.querySelector("form[data-hc-fill-target]");
    if (target) {
        document.querySelectorAll("[data-hc-fill]").forEach(function (link) {
            link.addEventListener("click", function (ev) {
                var values;
                try { values = JSON.parse(link.getAttribute("data-hc-fill")); } catch (e) { return; }
                ev.preventDefault();
                Object.keys(values).forEach(function (name) {
                    var fields = target.querySelectorAll("[name='" + name + "']");
                    fields.forEach(function (f) {
                        if (f.type === "checkbox") f.checked = values[name] === "true";
                        else if (f.type !== "hidden" || name === "Id" || name === "Version") f.value = values[name] || "";
                    });
                });
                target.scrollIntoView({ behavior: "smooth", block: "start" });
                var first = target.querySelector("select, input:not([type=hidden])");
                if (first) first.focus();
            });
        });
    }
})();
