/*
 * Student profile photo field (Edit student, [data-photo-field]).
 *
 * The form still posts the photo through its one <input type="file" name="Photo">: this script only puts a drag & drop
 * zone over it (click or drop), shows the chosen photo at once, and offers Change photo / Remove. A file that is not a
 * JPG / PNG, is empty, larger than the limit or cannot be read as an image is refused here with an inline message and never
 * kept in the input, so it is never sent; the server checks every photo again before anything is saved.
 *
 * Remove: on a newly chosen photo it discards the choice (the current photo, or the initials, comes back); on the current
 * photo it ticks the form's RemovePhoto flag, which the server applies when the form is saved ("Keep current photo" undoes).
 */
(function () {
    "use strict";
    var doc = document;
    var TYPES = { jpg: "image/jpeg", jpeg: "image/jpeg", png: "image/png" };

    function sizeLabel(bytes) {
        if (bytes < 1024) return bytes + " B";
        if (bytes < 1024 * 1024) return Math.max(1, Math.round(bytes / 1024)) + " KB";
        return (bytes / (1024 * 1024)).toFixed(1).replace(/\.0$/, "") + " MB";
    }

    function extensionOf(name) {
        var dot = name.lastIndexOf(".");
        return dot < 0 ? "" : name.slice(dot + 1).toLowerCase();
    }

    function hasFiles(e) {
        return !!e.dataTransfer && Array.prototype.indexOf.call(e.dataTransfer.types || [], "Files") >= 0;
    }

    function init(field) {
        if (field.hasAttribute("data-photo-ready")) return;
        field.setAttribute("data-photo-ready", "");

        var input = field.querySelector("[data-photo-input]");
        var zone = field.querySelector("[data-photo-zone]");
        if (!input || !zone) return;
        var img = field.querySelector("[data-photo-preview]");
        var initials = field.querySelector("[data-photo-initials]");
        var empty = field.querySelector("[data-photo-empty]");
        var chosen = field.querySelector("[data-photo-chosen]");
        var tag = field.querySelector("[data-photo-tag]");
        var nameEl = field.querySelector("[data-photo-name]");
        var metaEl = field.querySelector("[data-photo-meta]");
        var removedNote = field.querySelector("[data-photo-removed]");
        var errorEl = field.querySelector("[data-photo-error]");
        var serverError = field.querySelector("[data-photo-server-error]");
        var flag = field.querySelector("[data-photo-remove-flag]");
        var max = parseInt(field.getAttribute("data-max"), 10) || 5 * 1024 * 1024;
        var maxLabel = sizeLabel(max);
        var currentSrc = field.getAttribute("data-current") === "true" && img ? img.getAttribute("src") : null;
        var currentAlt = img ? img.getAttribute("alt") : "";
        var preview = null;   // object URL of the chosen file
        var check = 0;        // the image-decoding check in flight (a newer choice cancels an older one)

        function setError(message) {
            errorEl.textContent = message || "";
            field.classList.toggle("sp-photo--invalid", !!message);
            if (message && serverError) serverError.textContent = "";
        }

        /** The input holds no file afterwards (or the given files). Never throws in older browsers. */
        function setFiles(files) {
            try { input.files = files || new DataTransfer().files; }
            catch (e) { if (!files) input.value = ""; }
        }

        /** Takes the form's "before" snapshot (Unsaved changes) before a script, not the user, changes the input. */
        function touch() {
            input.dispatchEvent(new FocusEvent("focusin", { bubbles: true }));
        }

        function problemWith(file) {
            var ext = extensionOf(file.name);
            if (!TYPES[ext] || (file.type && file.type !== TYPES[ext] && !(ext === "jpg" && file.type === "image/pjpeg")))
                return "“" + file.name + "” is not a JPG or PNG photo. Choose a .jpg or .png image.";
            if (file.size <= 0) return "“" + file.name + "” is empty. Choose another photo.";
            if (file.size > max) return "“" + file.name + "” is " + sizeLabel(file.size) + ". The photo can be at most " + maxLabel + ".";
            return null;
        }

        function render() {
            var file = input.files && input.files[0];
            var removing = !!(flag && flag.checked);
            if (preview) { URL.revokeObjectURL(preview); preview = null; }

            var src = null;
            if (file && window.URL && URL.createObjectURL) src = preview = URL.createObjectURL(file);
            else if (!file && currentSrc && !removing) src = currentSrc;

            if (img) {
                if (src) { img.src = src; img.alt = file ? "Preview of the new photo" : currentAlt; }
                else { img.removeAttribute("src"); img.alt = ""; }
                img.hidden = !src;
            }
            if (initials) initials.hidden = !!src;

            var showing = !!file || (!!currentSrc && !removing);
            empty.hidden = showing;
            chosen.hidden = !showing;
            zone.classList.toggle("has-photo", showing);
            if (removedNote) removedNote.hidden = !removing || !!file;

            if (file) {
                tag.textContent = "New photo";
                tag.classList.add("is-new");
                nameEl.textContent = file.name;
                metaEl.textContent = (extensionOf(file.name) === "png" ? "PNG" : "JPG") + " · " + sizeLabel(file.size) +
                    (currentSrc ? " · replaces the current photo when you save" : " · saved when you click Save changes");
            } else if (showing) {
                tag.textContent = "Current photo";
                tag.classList.remove("is-new");
                nameEl.textContent = "Saved on the student record";
                metaEl.textContent = "Drop a new photo here to replace it";
            }
        }

        /** One file: a valid one replaces the selection; an invalid one leaves the previous selection as it was. */
        function take(file, previous) {
            var problem = problemWith(file);
            if (problem) { setError(problem); setFiles(previous); render(); return; }
            // A file named .jpg / .png that the browser cannot show is not a photo: refuse it before it is ever sent.
            var ticket = ++check;
            var probe = new Image();
            var url = URL.createObjectURL(file);
            probe.onload = function () {
                URL.revokeObjectURL(url);
                if (ticket !== check) return;
                setError("");
                if (flag) flag.checked = false;   // a new photo replaces the current one instead of removing it
                if (!(input.files && input.files[0] === file)) {
                    try { var t = new DataTransfer(); t.items.add(file); input.files = t.files; }
                    catch (e) { setError("Your browser could not take the dropped photo. Click the area to browse instead."); setFiles(previous); }
                }
                render();
            };
            probe.onerror = function () {
                URL.revokeObjectURL(url);
                if (ticket !== check) return;
                setError("“" + file.name + "” could not be read as an image. Choose a valid JPG or PNG photo.");
                setFiles(previous);
                render();
            };
            probe.src = url;
        }

        function keep() {
            try { if (input.files && input.files.length) { var t = new DataTransfer(); t.items.add(input.files[0]); return t.files; } }
            catch (e) { /* no DataTransfer: nothing to restore */ }
            return null;
        }

        // ---- browse: the zone is a <label for="Photo">; "Change photo" opens the same picker
        var before = null;
        input.addEventListener("click", function () { before = keep(); });
        input.addEventListener("change", function () {
            var file = input.files && input.files[0];
            if (!file) { setFiles(before); render(); return; }   // the picker was cancelled: keep what was chosen
            take(file, before);
        });
        field.querySelector("[data-photo-browse]").addEventListener("click", function () { touch(); input.click(); });

        // ---- drag & drop (on the whole zone, photo included)
        var depth = 0;
        zone.addEventListener("dragenter", function (e) {
            if (!hasFiles(e)) return;
            e.preventDefault();
            depth++;
            zone.classList.add("is-over");
        });
        zone.addEventListener("dragover", function (e) {
            if (!hasFiles(e)) return;
            e.preventDefault();
            e.dataTransfer.dropEffect = "copy";
        });
        zone.addEventListener("dragleave", function () {
            depth = Math.max(0, depth - 1);
            if (!depth) zone.classList.remove("is-over");
        });
        zone.addEventListener("drop", function (e) {
            e.preventDefault();
            depth = 0;
            zone.classList.remove("is-over");
            var files = e.dataTransfer && e.dataTransfer.files;
            if (!files || !files.length) return;
            if (files.length > 1) { setError("Drop one photo at a time."); return; }
            touch();
            take(files[0], keep());
        });

        // ---- remove / undo
        field.querySelector("[data-photo-remove]").addEventListener("click", function () {
            touch();
            check++;
            setError("");
            if (input.files && input.files.length) setFiles(null);   // discard the new choice
            else if (flag) flag.checked = true;                     // remove the current photo when saved
            render();
            input.focus();
        });
        var undo = field.querySelector("[data-photo-undo]");
        if (undo) undo.addEventListener("click", function () {
            touch();
            if (flag) flag.checked = false;
            render();
        });

        if (serverError && serverError.textContent.trim()) field.classList.add("sp-photo--invalid");
        render();
    }

    function enhance(root) {
        if (root && root.querySelectorAll) root.querySelectorAll("[data-photo-field]").forEach(init);
    }

    // A file dropped just beside the zone must not make the browser leave the form to open the image.
    ["dragover", "drop"].forEach(function (type) {
        doc.addEventListener(type, function (e) {
            if (!hasFiles(e) || !doc.querySelector("[data-photo-field]")) return;
            if (e.target.closest && e.target.closest("[data-photo-zone], input[type=file], [data-dropzone], [data-doc-drop]")) return;
            e.preventDefault();
            if (type === "dragover") e.dataTransfer.dropEffect = "none";
        });
    });

    doc.addEventListener("app:enhance", function (e) { enhance(e.detail); });   // forms loaded into the modal
    enhance(doc);                                                               // the Edit page opened directly
})();
