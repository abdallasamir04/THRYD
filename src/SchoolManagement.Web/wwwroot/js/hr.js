/*
 * HR pages (Documents, Requests): small behaviours for forms that also open in the app's modal (delegated, so they work
 * after app.js loads a form into the modal).
 *  - Document upload: the drop zone ([data-doc-drop]) — drag and drop or browse, the chosen file's name, format and size,
 *    remove / replace before uploading, and the same type and size checks the server applies (it checks again).
 *  - Request form: the fields of the chosen request type (document category, duty) and its hint.
 *  - HR Permissions: search and group filter over the permission catalog, the "Give access" summary of the ticked
 *    permissions, the scope's explanation and a "whole school only" warning (the server checks again).
 */
(function () {
    "use strict";
    var doc = document;

    // ------------------------------------------------------------------ request form

    function sync(root) {
        (root || doc).querySelectorAll("[data-request-type]").forEach(function (select) {
            var form = select.form;
            if (!form) return;
            form.querySelectorAll("[data-for-type]").forEach(function (f) {
                var on = f.getAttribute("data-for-type").split(" ").indexOf(select.value) >= 0;
                f.hidden = !on;
                f.querySelectorAll("input, select, textarea").forEach(function (i) { i.disabled = !on; });
            });
            var option = select.options[select.selectedIndex];
            var hint = form.querySelector("[data-type-hint]");
            if (hint && option) hint.textContent = option.getAttribute("data-hint") || "";
        });
    }

    doc.addEventListener("change", function (e) {
        if (e.target.matches && e.target.matches("[data-request-type]")) sync(e.target.form);
    });

    // ------------------------------------------------------------------ document drop zone

    var KINDS = { pdf: "PDF", doc: "Word", docx: "Word", xls: "Excel", xlsx: "Excel", ppt: "PowerPoint", pptx: "PowerPoint", png: "PNG image", jpg: "JPG image", jpeg: "JPG image" };

    function sizeLabel(bytes) {
        if (bytes < 1024) return bytes + " B";
        if (bytes < 1024 * 1024) return Math.round(bytes / 1024) + " KB";
        return (bytes / (1024 * 1024)).toFixed(1).replace(/\.0$/, "") + " MB";
    }

    function extensionOf(name) {
        var dot = name.lastIndexOf(".");
        return dot < 0 ? "" : name.slice(dot + 1).toLowerCase();
    }

    function initDrop(zone) {
        if (zone.hasAttribute("data-drop-ready")) return;
        zone.setAttribute("data-drop-ready", "");
        var input = zone.querySelector("input[type=file]");
        var empty = zone.querySelector("[data-drop-empty]");
        var card = zone.querySelector("[data-drop-file]");
        var form = zone.closest("form");
        var error = form && form.querySelector("[data-drop-error]");
        var submit = form && form.querySelector("[data-drop-submit]");
        var thumb = zone.querySelector("[data-drop-thumb]");
        var thumbIcon = thumb ? thumb.innerHTML : "";
        var accept = (zone.getAttribute("data-accept") || "").split(",").map(function (x) { return x.trim().replace(/^\./, "").toLowerCase(); }).filter(Boolean);
        var max = parseInt(zone.getAttribute("data-max"), 10) || 0;
        var maxLabel = zone.getAttribute("data-max-label") || sizeLabel(max);
        var preview = null;

        function setError(message) {
            if (error) error.textContent = message || "";
            zone.classList.toggle("is-invalid", !!message);
        }

        function check(file) {
            var ext = extensionOf(file.name);
            if (accept.length && accept.indexOf(ext) < 0) return "“" + file.name + "” is not a supported file. Upload PDF, Word, Excel, PowerPoint or PNG / JPG files only.";
            if (file.size <= 0) return "“" + file.name + "” is empty.";
            if (max && file.size > max) return "“" + file.name + "” is " + sizeLabel(file.size) + ". Files can be at most " + maxLabel + ".";
            return null;
        }

        function render() {
            var file = input.files && input.files[0];
            if (preview) { URL.revokeObjectURL(preview); preview = null; }
            if (thumb) { thumb.innerHTML = thumbIcon; thumb.classList.remove("has-image"); }
            empty.hidden = !!file;
            card.hidden = !file;
            zone.classList.toggle("has-file", !!file);
            if (submit) submit.disabled = !file;
            if (!file) return;
            var ext = extensionOf(file.name);
            card.querySelector("[data-drop-name]").textContent = file.name;
            card.querySelector("[data-drop-details]").textContent = (KINDS[ext] || ext.toUpperCase()) + " · " + sizeLabel(file.size);
            if (thumb && /^(png|jpe?g)$/.test(ext) && window.URL && URL.createObjectURL) {
                preview = URL.createObjectURL(file);
                var img = doc.createElement("img");
                img.src = preview; img.alt = "";
                thumb.innerHTML = ""; thumb.appendChild(img); thumb.classList.add("has-image");
            }
        }

        // One file: the first valid one is kept; an invalid choice keeps whatever was selected before.
        function take(files) {
            if (!files || !files.length) return;
            var file = files[0];
            var problem = check(file);
            if (problem) { setError(problem); return; }
            setError("");
            if (input.files !== files) {
                try { var t = new DataTransfer(); t.items.add(file); input.files = t.files; }
                catch (e) { setError("Your browser could not take the dropped file: click to browse instead."); return; }
            }
            render();
        }

        var last = null;   // the selection before the browse dialog, restored if the new choice is refused
        input.addEventListener("click", function () {
            try { if (input.files && input.files.length) { last = new DataTransfer(); last.items.add(input.files[0]); } else last = null; } catch (e) { last = null; }
        });
        input.addEventListener("change", function () {
            var file = input.files && input.files[0];
            if (!file) { if (last) { input.files = last.files; } render(); return; }
            var problem = check(file);
            if (problem) {
                setError(problem);
                try { input.files = last ? last.files : new DataTransfer().files; } catch (e) { input.value = ""; }
                render();
                return;
            }
            setError("");
            render();
        });

        ["dragenter", "dragover"].forEach(function (type) {
            zone.addEventListener(type, function (e) {
                if (!e.dataTransfer || Array.prototype.indexOf.call(e.dataTransfer.types || [], "Files") < 0) return;
                e.preventDefault();
                e.dataTransfer.dropEffect = "copy";
                zone.classList.add("is-over");
            });
        });
        zone.addEventListener("dragleave", function (e) {
            if (!zone.contains(e.relatedTarget)) zone.classList.remove("is-over");
        });
        zone.addEventListener("drop", function (e) {
            e.preventDefault();
            zone.classList.remove("is-over");
            take(e.dataTransfer && e.dataTransfer.files);
        });

        var remove = zone.querySelector("[data-drop-remove]");
        if (remove) remove.addEventListener("click", function () {
            try { input.files = new DataTransfer().files; } catch (e) { input.value = ""; }
            setError("");
            render();
            input.focus();
        });

        render();
        if (error && error.textContent.trim()) zone.classList.add("is-invalid");
    }

    function enhance(root) {
        sync(root);
        (root || doc).querySelectorAll("[data-doc-drop]").forEach(initDrop);
    }

    // Forms loaded into the modal after the page: set them up once they appear.
    new MutationObserver(function (records) {
        records.forEach(function (r) {
            r.addedNodes.forEach(function (n) {
                if (n.nodeType === 1 && n.querySelector && n.querySelector("[data-request-type], [data-doc-drop]")) enhance(n);
            });
        });
    }).observe(doc.body, { childList: true, subtree: true });

    enhance(doc);
})();

// ---------------------------------------------------------------------- HR Permissions (/hr/permissions)
(function () {
    "use strict";
    var doc = document;
    var tools = doc.querySelector("[data-pm-tools]");
    var form = doc.getElementById("pm-grant");
    if (!tools || !form) return;

    // ---- search and group filter: without scripts every permission stays listed
    var search = tools.querySelector("[data-pm-search]");
    var filters = Array.prototype.slice.call(tools.querySelectorAll("[data-pm-filter]"));
    var found = tools.querySelector("[data-pm-found]");
    var groups = Array.prototype.slice.call(doc.querySelectorAll("[data-pm-group]"));
    var none = doc.querySelector("[data-pm-none]");
    var total = doc.querySelectorAll("[data-pm-row]").length;
    var initialFound = found.textContent;
    var group = "";
    tools.hidden = false;

    function norm(text) { return (text || "").toLowerCase().replace(/\s+/g, " ").trim(); }

    function apply() {
        var words = norm(search.value).split(" ").filter(Boolean);
        var shown = 0;
        groups.forEach(function (g) {
            var inGroup = !group || g.getAttribute("data-pm-group") === group;
            var visible = 0;
            g.querySelectorAll("[data-pm-row]").forEach(function (row) {
                var text = norm(row.getAttribute("data-pm-text"));
                var match = inGroup && words.every(function (w) { return text.indexOf(w) >= 0; });
                row.hidden = !match;
                if (match) visible++;
            });
            g.hidden = visible === 0;
            shown += visible;
        });
        none.hidden = shown > 0;
        found.textContent = !group && words.length === 0 ? initialFound
            : shown === 1 ? "1 permission shown of " + total : shown + " permissions shown of " + total;
    }

    search.addEventListener("input", apply);
    search.addEventListener("keydown", function (e) { if (e.key === "Escape" && search.value) { search.value = ""; apply(); } });
    filters.forEach(function (b) {
        b.addEventListener("click", function () {
            group = b.getAttribute("data-pm-filter");
            filters.forEach(function (x) { x.setAttribute("aria-pressed", x === b ? "true" : "false"); });
            apply();
        });
    });

    // ---- the ticked permissions, the scope and the bar that leads to the panel
    var picks = Array.prototype.slice.call(doc.querySelectorAll("[data-pm-pick]"));
    var count = form.querySelector("[data-pm-picked-count]");
    var list = form.querySelector("[data-pm-picked-list]");
    var clear = form.querySelector("[data-pm-clear]");
    var submit = form.querySelector("[data-pm-submit] span");
    var scope = form.querySelector("[data-pm-scope]");
    var hint = form.querySelector("[data-pm-scope-hint]");
    var warn = form.querySelector("[data-pm-scope-warn]");
    var dock = doc.querySelector("[data-pm-dock]");
    var dockCount = dock && dock.querySelector("[data-pm-dock-count]");
    var panel = doc.getElementById("pm-give");
    var panelVisible = true;

    function label(n) { return n === 0 ? "No permissions selected" : n === 1 ? "1 permission selected" : n + " permissions selected"; }

    function update() {
        var ticked = picks.filter(function (p) { return p.checked; });
        count.textContent = label(ticked.length);
        list.innerHTML = "";
        ticked.forEach(function (p) {
            var li = doc.createElement("li");
            li.textContent = p.getAttribute("data-pm-name");
            list.appendChild(li);
        });
        list.hidden = ticked.length === 0;
        clear.hidden = ticked.length === 0;
        submit.textContent = ticked.length > 1 ? "Give " + ticked.length + " permissions" : ticked.length === 1 ? "Give 1 permission" : "Give permissions";

        var option = scope.options[scope.selectedIndex];
        hint.textContent = option ? option.getAttribute("data-hint") || "" : "";
        var whole = ticked.filter(function (p) { return p.getAttribute("data-pm-whole") === "true"; }).map(function (p) { return "“" + p.getAttribute("data-pm-name") + "”"; });
        var narrow = scope.value !== "WholeSchool" && whole.length > 0;
        warn.hidden = !narrow;
        if (narrow) warn.querySelector("span").textContent = whole.join(", ") + " can only be given for the whole school. Choose “Whole school”, or untick it.";

        if (dock) {
            dock.hidden = ticked.length === 0 || panelVisible;
            dockCount.textContent = label(ticked.length);
        }
    }

    picks.forEach(function (p) { p.addEventListener("change", update); });
    scope.addEventListener("change", update);
    clear.addEventListener("click", function () {
        picks.forEach(function (p) { p.checked = false; });
        update();
        var first = picks[0];
        if (first) first.focus();
    });
    if (dock && "IntersectionObserver" in window && panel) {
        new IntersectionObserver(function (entries) {
            panelVisible = entries[0].isIntersecting;
            update();
        }, { threshold: 0.15 }).observe(panel);
    }
    update();
})();
