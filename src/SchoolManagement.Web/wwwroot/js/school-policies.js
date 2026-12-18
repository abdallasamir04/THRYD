/*
 * School Policies → Permissions: shows only the grantee field that matches "Give to" (staff member, position or role type).
 * Display only: the server checks the grantee and every permission itself.
 */
(function () {
    "use strict";

    function sync(kind) {
        var form = kind.form;
        if (!form) return;
        Array.prototype.forEach.call(form.querySelectorAll("[data-pol-for]"), function (field) {
            var on = field.getAttribute("data-pol-for") === kind.value;
            field.hidden = !on;
            Array.prototype.forEach.call(field.querySelectorAll("select, input"), function (input) { input.disabled = !on; });
        });
    }

    document.addEventListener("change", function (e) {
        if (e.target.matches && e.target.matches("select[data-pol-kind]")) sync(e.target);
    });
    Array.prototype.forEach.call(document.querySelectorAll("select[data-pol-kind]"), sync);
})();
