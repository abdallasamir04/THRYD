/* Staff → Staff Records: search, filters, sorting and pages for the records table (all client-side: the section is one
   page of at most a few hundred rows), and the record drawer. The filters are kept per section for the browser tab, so
   saving a note or a qualification (which reloads the page) returns to the same view. */
(function () {
    "use strict";
    var doc = document;

    function norm(s) {
        return (s || "").toLocaleLowerCase()
            .replace(/[ً-ْـ]/g, "")      // Arabic diacritics and tatweel
            .replace(/[أإآ]/g, "ا").replace(/ى/g, "ي").replace(/ة/g, "ه")
            .replace(/\s+/g, " ").trim();
    }
    function digits(s) { return (s || "").replace(/\D+/g, ""); }

    function setup(section) {
        var table = section.querySelector("[data-srx-table]");
        if (!table) return;
        var tbody = table.tBodies[0];
        var rows = Array.prototype.slice.call(tbody.querySelectorAll("tr[data-row]"));
        rows.forEach(function (r, i) {
            r._order = i;
            r._text = norm(r.getAttribute("data-search"));
            r._digits = digits(r.getAttribute("data-search"));
        });
        var search = section.querySelector("[data-srx-search]");
        var filters = Array.prototype.slice.call(section.querySelectorAll("[data-srx-filter]"));
        var size = section.querySelector("[data-srx-size]");
        var pager = section.querySelector("[data-srx-pager]");
        var count = section.querySelector("[data-srx-count]");
        var empty = section.querySelector("[data-srx-empty]");
        var heads = Array.prototype.slice.call(table.tHead.rows[0].cells);
        var key = "srx:" + location.pathname + ":" + (new URLSearchParams(location.search).get("section") || "current");
        var state = { q: "", f: {}, sort: -1, dir: 1, page: 1, size: 25 };
        try { Object.assign(state, JSON.parse(sessionStorage.getItem(key) || "{}")); } catch (e) { /* ignore */ }

        if (search) search.value = state.q || "";
        filters.forEach(function (f) { f.value = state.f[f.getAttribute("data-srx-filter")] || ""; });
        if (size) size.value = String(state.size);

        function save() { try { sessionStorage.setItem(key, JSON.stringify(state)); } catch (e) { /* ignore */ } }

        function cellValue(row, col) {
            var td = row.cells[col];
            return td ? (td.getAttribute("data-value") || "") : "";
        }

        function compare(a, b) {
            if (state.sort < 0) return a._order - b._order;
            var type = heads[state.sort].querySelector("[data-sort]").getAttribute("data-sort");
            var x = cellValue(a, state.sort), y = cellValue(b, state.sort);
            if (!x && !y) return a._order - b._order;
            if (!x) return 1;          // empty values last, whichever the direction
            if (!y) return -1;
            var r;
            if (type === "number") r = parseFloat(x) - parseFloat(y);
            else if (type === "date") r = x < y ? -1 : x > y ? 1 : 0;
            else r = x.localeCompare(y, undefined, { sensitivity: "base", numeric: true });
            return (r || a._order - b._order) * (r ? state.dir : 1);
        }

        function matches(row) {
            if (state.q) {
                var terms = norm(state.q).split(" ");
                for (var i = 0; i < terms.length; i++) {
                    var t = terms[i];
                    if (!t) continue;
                    var d = digits(t);
                    if (row._text.indexOf(t) < 0 && !(d.length >= 3 && d === t.replace(/[\s+-]/g, "") && row._digits.indexOf(d) >= 0)) return false;
                }
            }
            for (var k in state.f) {
                if (state.f[k] && row.getAttribute("data-" + k) !== state.f[k]) return false;
            }
            return true;
        }

        function render() {
            var shown = rows.filter(matches).sort(compare);
            var pages = Math.max(1, Math.ceil(shown.length / state.size));
            if (state.page > pages) state.page = pages;
            if (state.page < 1) state.page = 1;
            var start = (state.page - 1) * state.size, end = start + state.size;
            var frag = doc.createDocumentFragment();
            shown.forEach(function (r, i) { r.hidden = i < start || i >= end; frag.appendChild(r); });
            rows.forEach(function (r) { if (shown.indexOf(r) < 0) { r.hidden = true; frag.appendChild(r); } });
            tbody.appendChild(frag);

            heads.forEach(function (th, i) {
                if (!th.querySelector("[data-sort]")) return;
                th.setAttribute("aria-sort", i === state.sort ? (state.dir > 0 ? "ascending" : "descending") : "none");
            });
            if (empty) empty.hidden = shown.length > 0;
            table.closest(".srx-table-wrap").hidden = shown.length === 0;
            if (count) {
                var filtered = shown.length !== rows.length;
                count.textContent = shown.length === 0 ? "No employees match"
                    : (shown.length > state.size ? "Showing " + (start + 1) + "–" + Math.min(end, shown.length) + " of " : "")
                      + shown.length + (shown.length === 1 ? " employee" : " employees") + (filtered ? " (filtered from " + rows.length + ")" : "");
            }
            renderPager(pages);
            save();
        }

        function button(label, page, opts) {
            var b = doc.createElement("button");
            b.type = "button";
            b.textContent = label;
            if (opts && opts.aria) b.setAttribute("aria-label", opts.aria);
            if (page === state.page && !(opts && opts.nav)) b.setAttribute("aria-current", "page");
            if (opts && opts.disabled) b.disabled = true;
            b.addEventListener("click", function () {
                state.page = page;
                render();
                section.scrollIntoView({ block: "start", behavior: "smooth" });
            });
            return b;
        }

        function renderPager(pages) {
            if (!pager) return;
            pager.innerHTML = "";
            pager.hidden = pages <= 1;
            if (pages <= 1) return;
            pager.appendChild(button("‹", state.page - 1, { nav: true, aria: "Previous page", disabled: state.page === 1 }));
            var list = [];
            for (var p = 1; p <= pages; p++) {
                if (p === 1 || p === pages || Math.abs(p - state.page) <= 1) list.push(p);
                else if (list[list.length - 1] !== "…") list.push("…");
            }
            list.forEach(function (p) {
                if (p === "…") { var s = doc.createElement("span"); s.className = "srx-pager__gap"; s.textContent = "…"; pager.appendChild(s); }
                else pager.appendChild(button(String(p), p, { aria: "Page " + p }));
            });
            pager.appendChild(button("›", state.page + 1, { nav: true, aria: "Next page", disabled: state.page === pages }));
        }

        var timer;
        if (search) search.addEventListener("input", function () {
            clearTimeout(timer);
            timer = setTimeout(function () { state.q = search.value; state.page = 1; render(); }, 120);
        });
        filters.forEach(function (f) {
            f.addEventListener("change", function () { state.f[f.getAttribute("data-srx-filter")] = f.value; state.page = 1; render(); });
        });
        if (size) size.addEventListener("change", function () { state.size = parseInt(size.value, 10) || 25; state.page = 1; render(); });
        heads.forEach(function (th, i) {
            var b = th.querySelector("[data-sort]");
            if (!b) return;
            b.addEventListener("click", function () {
                if (state.sort === i) { if (state.dir > 0) state.dir = -1; else { state.sort = -1; state.dir = 1; } }
                else { state.sort = i; state.dir = 1; }
                render();
            });
        });
        var reset = section.querySelector("[data-srx-reset]");
        if (reset) reset.addEventListener("click", function () {
            state.q = ""; state.f = {}; state.page = 1;
            if (search) search.value = "";
            filters.forEach(function (f) { f.value = ""; });
            render();
            if (search) search.focus();
        });
        render();
    }

    doc.querySelectorAll("[data-srx]").forEach(setup);

    // ------------------------------------------------------------------ the record drawer
    var modal = doc.getElementById("app-modal");
    if (!modal) return;
    var drawerUrl = /^\/staff\/records\/\d+\/?$/;
    // Open as a drawer from the start (before the content arrives), so the loading skeleton does not jump.
    doc.addEventListener("click", function (e) {
        var link = e.target.closest && e.target.closest("a[data-modal]");
        if (!link) return;
        var url;
        try { url = new URL(link.href, location.href); } catch (err) { return; }
        modal.classList.toggle("srx-drawer", drawerUrl.test(url.pathname));
    }, true);
    doc.addEventListener("app:enhance", function (e) {
        if (e.detail !== modal) return;
        modal.classList.toggle("srx-drawer", !!modal.querySelector("[data-modal-drawer]"));
    });
    modal.addEventListener("close", function () { modal.classList.remove("srx-drawer"); });
})();
