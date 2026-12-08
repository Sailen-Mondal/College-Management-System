// Author: Anushka
// Date: 2026-12-02
// Purpose: Client-side shell behavior for 3-way transparency fallback, <=3 blur layer budget, Ctrl+K palette, DataTables, vertical grid nav, unsaved form drafts, and 2-min session countdown.

(function (window, document) {
    "use strict";

    var SOLID_STORAGE_KEY = "cms.ui.solidSurface";
    var DRAFT_STORAGE_PREFIX = "cms.unsavedDraft:";
    var DRAFT_TTL_MS = 2 * 60 * 60 * 1000;
    var CMS = window.CMS || {};
    var suppressBeforeUnloadForTimeout = false;

    function isOsSolidForced() {
        if (!window.matchMedia) {
            return false;
        }
        try {
            return window.matchMedia("(prefers-reduced-transparency: reduce)").matches ||
                window.matchMedia("(prefers-contrast: more)").matches;
        } catch (err) {
            return false;
        }
    }

    function applySolidSurface(isSolid) {
        var root = document.documentElement;
        var osForced = isOsSolidForced();

        if (isSolid) {
            root.classList.add("cms-solid-surface");
        } else {
            root.classList.remove("cms-solid-surface");
        }

        var toggleBtn = document.getElementById("cmsTransparencyToggle");
        if (toggleBtn) {
            var effectiveSolid = isSolid || osForced;
            toggleBtn.setAttribute("aria-pressed", effectiveSolid ? "true" : "false");
            toggleBtn.setAttribute(
                "title",
                osForced
                    ? "Solid high-contrast mode enforced by browser or OS accessibility preferences"
                    : "Toggle solid high-contrast surfaces"
            );

            var label = toggleBtn.querySelector("[data-role='toggle-label']");
            if (label) {
                if (osForced && !isSolid) {
                    label.textContent = "Solid (OS)";
                } else {
                    label.textContent = isSolid ? "Glass Mode" : "Solid Mode";
                }
            }
        }
    }

    function isElementVisible(el) {
        if (!el) {
            return false;
        }
        var style = window.getComputedStyle(el);
        return style.display !== "none" && style.visibility !== "hidden";
    }

    // Enforce max <= 3 simultaneous backdrop-filter layers per viewport across desktop and mobile.
    function enforceBackdropLayerBudget() {
        var activeChromeAndOverlays = 0;

        var navbar = document.querySelector(".cms-glass-navbar");
        if (isElementVisible(navbar)) {
            activeChromeAndOverlays += 1;
        }

        var desktopSidebar = document.querySelector(".cms-desktop-sidebar.cms-glass-sidebar");
        if (isElementVisible(desktopSidebar)) {
            activeChromeAndOverlays += 1;
        }

        var openOffcanvas = document.querySelector(".offcanvas.cms-glass-sidebar.show, .offcanvas.cms-glass-sidebar.showing");
        if (openOffcanvas) {
            activeChromeAndOverlays += 1;
        }

        var openOverlays = document.querySelectorAll(".cms-glass-modal.show .modal-content, .cms-glass-drawer.show");
        activeChromeAndOverlays += openOverlays.length;

        var remainingBudget = Math.max(0, 3 - activeChromeAndOverlays);
        var surfaces = document.querySelectorAll(".cms-main-content .cms-glass-surface");
        for (var i = 0; i < surfaces.length; i++) {
            var surface = surfaces[i];
            if (!isElementVisible(surface)) {
                surface.classList.remove("cms-blur-deferred");
                continue;
            }
            if (remainingBudget > 0) {
                surface.classList.remove("cms-blur-deferred");
                remainingBudget -= 1;
            } else {
                surface.classList.add("cms-blur-deferred");
            }
        }
    }

    function bindMediaChange(query, handler) {
        if (!window.matchMedia) {
            return;
        }
        try {
            var mql = window.matchMedia(query);
            if (mql.addEventListener) {
                mql.addEventListener("change", handler);
            } else if (mql.addListener) {
                mql.addListener(handler);
            }
        } catch (err) {
            // Ignore unsupported media queries on legacy engines.
        }
    }

    function initTransparencyToggle() {
        var saved = false;
        try {
            saved = window.localStorage.getItem(SOLID_STORAGE_KEY) === "true";
        } catch (err) {
            saved = false;
        }

        applySolidSurface(saved);

        var syncOsPreference = function () {
            var currentSaved = document.documentElement.classList.contains("cms-solid-surface");
            applySolidSurface(currentSaved);
        };
        bindMediaChange("(prefers-reduced-transparency: reduce)", syncOsPreference);
        bindMediaChange("(prefers-contrast: more)", syncOsPreference);

        var syncSolidButtons = function (currentIsSolid, osForcedNow) {
            var effective = currentIsSolid || osForcedNow;
            var extraBtns = document.querySelectorAll("[data-cms-toggle-solid]");
            for (var i = 0; i < extraBtns.length; i++) {
                extraBtns[i].setAttribute("aria-pressed", effective ? "true" : "false");
            }
        };

        var toggleBtn = document.getElementById("cmsTransparencyToggle");
        if (toggleBtn) {
            toggleBtn.addEventListener("click", function () {
                var next = !document.documentElement.classList.contains("cms-solid-surface");
                applySolidSurface(next);
                syncSolidButtons(next, isOsSolidForced());
                try {
                    window.localStorage.setItem(SOLID_STORAGE_KEY, next ? "true" : "false");
                } catch (err) {
                    // Ignore storage quota errors in restricted browser modes.
                }
            });
        }

        document.addEventListener("click", function (event) {
            var extraTrigger = event.target && event.target.closest
                ? event.target.closest("[data-cms-toggle-solid]")
                : null;
            if (!extraTrigger) {
                return;
            }
            event.preventDefault();
            var next = !document.documentElement.classList.contains("cms-solid-surface");
            applySolidSurface(next);
            syncSolidButtons(next, isOsSolidForced());
            try {
                window.localStorage.setItem(SOLID_STORAGE_KEY, next ? "true" : "false");
            } catch (err) {
                // Ignore storage quota errors in restricted browser modes.
            }
        });

        var mobileSidebar = document.getElementById("cmsMobileSidebar");
        if (mobileSidebar) {
            mobileSidebar.addEventListener("show.bs.offcanvas", function () {
                document.body.classList.add("cms-offcanvas-open");
                enforceBackdropLayerBudget();
            });
            mobileSidebar.addEventListener("hidden.bs.offcanvas", function () {
                document.body.classList.remove("cms-offcanvas-open");
                enforceBackdropLayerBudget();
            });
        }

        document.addEventListener("show.bs.modal", enforceBackdropLayerBudget);
        document.addEventListener("shown.bs.modal", enforceBackdropLayerBudget);
        document.addEventListener("hidden.bs.modal", enforceBackdropLayerBudget);
        window.addEventListener("resize", enforceBackdropLayerBudget);
        enforceBackdropLayerBudget();
    }

    function initCommandPalette() {
        var modalEl = document.getElementById("cmsCommandPaletteModal");
        var searchInput = document.getElementById("cmsCommandPaletteInput");
        var listEl = document.getElementById("cmsCommandPaletteList");
        var emptyEl = document.getElementById("cmsCommandPaletteEmpty");
        var statusEl = document.getElementById("cmsCommandPaletteStatus");
        if (!modalEl || !searchInput || !listEl || !window.bootstrap) {
            return;
        }

        var modalInstance = window.bootstrap.Modal.getOrCreateInstance(modalEl);
        var activeIndex = -1;

        function getVisibleItems() {
            var all = listEl.querySelectorAll("[data-command-item]");
            var visible = [];
            for (var i = 0; i < all.length; i++) {
                if (!all[i].classList.contains("d-none")) {
                    visible.push(all[i]);
                }
            }
            return visible;
        }

        function setActiveItem(nextIndex) {
            var all = listEl.querySelectorAll("[data-command-item]");
            for (var i = 0; i < all.length; i++) {
                all[i].classList.remove("active");
                all[i].setAttribute("aria-selected", "false");
            }

            var visible = getVisibleItems();
            if (visible.length === 0) {
                activeIndex = -1;
                searchInput.removeAttribute("aria-activedescendant");
                return;
            }

            if (nextIndex < 0) {
                nextIndex = visible.length - 1;
            } else if (nextIndex >= visible.length) {
                nextIndex = 0;
            }

            activeIndex = nextIndex;
            var target = visible[activeIndex];
            target.classList.add("active");
            target.setAttribute("aria-selected", "true");
            if (target.id) {
                searchInput.setAttribute("aria-activedescendant", target.id);
            }
            if (target.scrollIntoView) {
                target.scrollIntoView({ block: "nearest" });
            }
        }

        function filterCommands() {
            var raw = (searchInput.value || "").trim().toLowerCase();
            var tokens = raw.length > 0 ? raw.split(/\s+/) : [];
            var items = listEl.querySelectorAll("[data-command-item]");
            var matchCount = 0;

            for (var i = 0; i < items.length; i++) {
                var item = items[i];
                var haystack = (
                    (item.getAttribute("data-search-text") || "") + " " +
                    (item.textContent || "")
                ).toLowerCase();

                var matches = true;
                for (var t = 0; t < tokens.length; t++) {
                    if (haystack.indexOf(tokens[t]) === -1) {
                        matches = false;
                        break;
                    }
                }

                item.classList.toggle("d-none", !matches);
                if (matches) {
                    matchCount += 1;
                }
            }

            if (emptyEl) {
                emptyEl.classList.toggle("d-none", matchCount > 0);
            }
            if (statusEl) {
                statusEl.textContent = tokens.length === 0
                    ? matchCount + " destinations available (Home and 14 modules)"
                    : "Showing " + matchCount + " of " + items.length + " destinations";
            }

            setActiveItem(matchCount > 0 ? 0 : -1);
        }

        function openPalette() {
            searchInput.value = "";
            filterCommands();
            modalInstance.show();
        }

        document.addEventListener("keydown", function (event) {
            if ((event.ctrlKey || event.metaKey) && !event.altKey && event.key && event.key.toLowerCase() === "k") {
                event.preventDefault();
                if (modalEl.classList.contains("show")) {
                    modalInstance.hide();
                } else {
                    openPalette();
                }
            }
        });

        document.addEventListener("click", function (event) {
            var trigger = event.target && event.target.closest
                ? event.target.closest("#cmsCommandPaletteTrigger, [data-cms-open-palette]")
                : null;
            if (trigger) {
                event.preventDefault();
                openPalette();
            }
        });

        modalEl.addEventListener("shown.bs.modal", function () {
            searchInput.focus();
        });

        searchInput.addEventListener("input", filterCommands);

        searchInput.addEventListener("keydown", function (event) {
            var visible = getVisibleItems();
            if (event.key === "ArrowDown") {
                event.preventDefault();
                setActiveItem(activeIndex + 1);
            } else if (event.key === "ArrowUp") {
                event.preventDefault();
                setActiveItem(activeIndex - 1);
            } else if (event.key === "Home") {
                event.preventDefault();
                setActiveItem(0);
            } else if (event.key === "End") {
                event.preventDefault();
                setActiveItem(visible.length - 1);
            } else if (event.key === "Enter") {
                if (visible.length > 0) {
                    event.preventDefault();
                    var chosen = activeIndex >= 0 && activeIndex < visible.length ? visible[activeIndex] : visible[0];
                    var href = chosen.getAttribute("href");
                    if (href) {
                        window.location.assign(href);
                    }
                }
            }
        });
    }

    function initBootstrapClientValidation() {
        var forms = document.querySelectorAll("form[data-cms-validate='true']");
        for (var i = 0; i < forms.length; i++) {
            (function (form) {
                function trimTextInputs() {
                    var textFields = form.querySelectorAll("input[type='text'], input[type='email'], input[type='tel'], input[type='search'], input:not([type])");
                    for (var t = 0; t < textFields.length; t++) {
                        if (typeof textFields[t].value === "string") {
                            textFields[t].value = textFields[t].value.trim();
                        }
                    }
                }

                function syncFieldState(field) {
                    if (!field || !field.classList || typeof field.checkValidity !== "function") {
                        return;
                    }
                    if (field.checkValidity()) {
                        field.classList.remove("is-invalid");
                    } else if (form.classList.contains("was-validated")) {
                        field.classList.add("is-invalid");
                    }
                }

                form.addEventListener("blur", function (event) {
                    var target = event.target;
                    if (!target) {
                        return;
                    }
                    var type = (target.getAttribute("type") || "text").toLowerCase();
                    if ((type === "text" || type === "email" || type === "tel" || type === "search") && typeof target.value === "string") {
                        target.value = target.value.trim();
                    }
                    if (target.value !== "" || form.classList.contains("was-validated")) {
                        if (typeof target.checkValidity === "function" && !target.checkValidity()) {
                            target.classList.add("is-invalid");
                        } else {
                            target.classList.remove("is-invalid");
                        }
                    }
                }, true);

                form.addEventListener("input", function (event) {
                    syncFieldState(event.target);
                });

                form.addEventListener("change", function (event) {
                    syncFieldState(event.target);
                });

                form.addEventListener("submit", function (event) {
                    trimTextInputs();
                    form.classList.add("was-validated");

                    if (!form.checkValidity()) {
                        event.preventDefault();
                        event.stopPropagation();

                        var fields = form.querySelectorAll("input, select, textarea");
                        var firstInvalid = null;
                        for (var f = 0; f < fields.length; f++) {
                            if (typeof fields[f].checkValidity === "function" && !fields[f].checkValidity()) {
                                fields[f].classList.add("is-invalid");
                                if (!firstInvalid) {
                                    firstInvalid = fields[f];
                                }
                            } else {
                                fields[f].classList.remove("is-invalid");
                            }
                        }
                        if (firstInvalid && typeof firstInvalid.focus === "function") {
                            firstInvalid.focus();
                        }
                    }
                });
            })(forms[i]);
        }
    }

    function initValidationDefaults() {
        if (!window.jQuery || !window.jQuery.validator) {
            return;
        }

        window.jQuery.validator.setDefaults({
            errorClass: "is-invalid",
            validClass: "is-valid",
            errorElement: "div",
            highlight: function (element) {
                window.jQuery(element).addClass("is-invalid").removeClass("is-valid");
            },
            unhighlight: function (element) {
                window.jQuery(element).removeClass("is-invalid");
            },
            errorPlacement: function (error, element) {
                error.addClass("invalid-feedback");
                if (element.parent(".input-group").length) {
                    error.insertAfter(element.parent());
                } else {
                    error.insertAfter(element);
                }
            }
        });
    }

    function initDataTable(selector, options) {
        if (!window.jQuery || !window.jQuery.fn || !window.jQuery.fn.DataTable) {
            return null;
        }

        var defaults = {
            responsive: true,
            pageLength: 25,
            order: [],
            language: {
                emptyTable: "No records found."
            }
        };

        var merged = window.jQuery.extend(true, {}, defaults, options || {});
        return window.jQuery(selector).DataTable(merged);
    }

    // Vertical Enter-key navigation for dense marks/attendance entry grids.
    function initVerticalGridNav(selector) {
        var grids = document.querySelectorAll(selector || "[data-cms-vertical-grid='true']");
        for (var g = 0; g < grids.length; g++) {
            grids[g].addEventListener("keydown", function (event) {
                if (event.key !== "Enter") {
                    return;
                }
                var target = event.target;
                if (!target || target.tagName === "TEXTAREA" || target.tagName === "BUTTON" || target.type === "submit") {
                    return;
                }
                var cell = target.closest ? target.closest("td, th") : null;
                var row = target.closest ? target.closest("tr") : null;
                if (!cell || !row) {
                    return;
                }
                var colIndex = cell.cellIndex;
                var siblingRow = event.shiftKey ? row.previousElementSibling : row.nextElementSibling;
                while (siblingRow) {
                    var nextCell = siblingRow.cells && siblingRow.cells[colIndex];
                    if (nextCell) {
                        var nextInput = nextCell.querySelector("input:not([disabled]):not([readonly]):not([type='hidden']), select:not([disabled])");
                        if (nextInput) {
                            event.preventDefault();
                            nextInput.focus();
                            if (nextInput.select) {
                                nextInput.select();
                            }
                            return;
                        }
                    }
                    siblingRow = event.shiftKey ? siblingRow.previousElementSibling : siblingRow.nextElementSibling;
                }
            });
        }
    }

    function getDraftKey() {
        return DRAFT_STORAGE_PREFIX + window.location.pathname + window.location.search;
    }

    function getTrackedForms() {
        var pathLower = (window.location.pathname || "").toLowerCase();
        if (pathLower.indexOf("/auth/account") !== -1) {
            return [];
        }
        var container = document.getElementById("cmsMainContent") || document;
        var allForms = container.querySelectorAll("form");
        var tracked = [];
        for (var i = 0; i < allForms.length; i++) {
            var form = allForms[i];
            if (form.getAttribute("data-cms-ignore-dirty") === "true") {
                continue;
            }
            var actionLower = (form.getAttribute("action") || "").toLowerCase();
            if (actionLower.indexOf("/auth/account/") !== -1) {
                continue;
            }
            var method = (form.getAttribute("method") || "get").toLowerCase();
            if (method === "post" || form.getAttribute("data-cms-track-dirty") === "true") {
                tracked.push(form);
            }
        }
        return tracked;
    }

    function hasUnsavedForms() {
        var forms = getTrackedForms();
        for (var i = 0; i < forms.length; i++) {
            if (forms[i].getAttribute("data-cms-dirty") === "true") {
                return true;
            }
        }
        return false;
    }

    function isDraftSensitiveField(field) {
        if (!field || !field.name) {
            return true;
        }
        var type = (field.type || "").toLowerCase();
        if (type === "password" || type === "file" || type === "hidden" || type === "submit" || type === "button" || type === "reset") {
            return true;
        }
        if (field.getAttribute("data-cms-no-draft") === "true") {
            return true;
        }
        var nameLower = field.name.toLowerCase();
        if (nameLower === "__requestverificationtoken" ||
            nameLower.indexOf("password") !== -1 ||
            nameLower.indexOf("otp") !== -1 ||
            nameLower.indexOf("token") !== -1 ||
            nameLower.indexOf("aadhaar") !== -1 ||
            nameLower.indexOf("pan") !== -1 ||
            nameLower.indexOf("secret") !== -1) {
            return true;
        }
        return false;
    }

    function saveUnsavedDraft() {
        var forms = getTrackedForms();
        var formPayloads = [];

        for (var i = 0; i < forms.length; i++) {
            var form = forms[i];
            if (form.getAttribute("data-cms-dirty") !== "true") {
                continue;
            }
            var fields = form.querySelectorAll("input, select, textarea");
            var entries = [];
            for (var j = 0; j < fields.length; j++) {
                var field = fields[j];
                if (isDraftSensitiveField(field)) {
                    continue;
                }
                var type = (field.type || "").toLowerCase();
                if (type === "checkbox" || type === "radio") {
                    entries.push({
                        name: field.name,
                        id: field.id || "",
                        kind: type,
                        value: field.value,
                        checked: !!field.checked
                    });
                } else {
                    entries.push({
                        name: field.name,
                        id: field.id || "",
                        kind: "value",
                        value: field.value
                    });
                }
            }
            if (entries.length > 0) {
                formPayloads.push({
                    formIndex: i,
                    action: form.getAttribute("action") || "",
                    entries: entries
                });
            }
        }

        if (formPayloads.length === 0) {
            return false;
        }

        try {
            window.sessionStorage.setItem(getDraftKey(), JSON.stringify({
                savedAtUtcMs: Date.now(),
                forms: formPayloads
            }));
            return true;
        } catch (err) {
            return false;
        }
    }

    function clearUnsavedDraft() {
        try {
            window.sessionStorage.removeItem(getDraftKey());
        } catch (err) {
            // Ignore restricted storage contexts.
        }
    }

    function applySavedDraft(payload) {
        var forms = getTrackedForms();
        var restoredCount = 0;
        for (var f = 0; f < payload.forms.length; f++) {
            var savedForm = payload.forms[f];
            var targetForm = forms[savedForm.formIndex] || null;
            if (!targetForm && savedForm.action) {
                for (var k = 0; k < forms.length; k++) {
                    if ((forms[k].getAttribute("action") || "") === savedForm.action) {
                        targetForm = forms[k];
                        break;
                    }
                }
            }
            if (!targetForm) {
                continue;
            }

            for (var e = 0; e < savedForm.entries.length; e++) {
                var entry = savedForm.entries[e];
                var el = null;
                if (entry.id) {
                    el = document.getElementById(entry.id);
                    if (el && !targetForm.contains(el)) {
                        el = null;
                    }
                }
                if (!el && entry.name) {
                    var byName = targetForm.querySelectorAll("[name]");
                    for (var n = 0; n < byName.length; n++) {
                        if (byName[n].name === entry.name) {
                            if (entry.kind === "radio" || entry.kind === "checkbox") {
                                if (byName[n].value === entry.value) {
                                    el = byName[n];
                                    break;
                                }
                                if (entry.kind === "checkbox" && !el) {
                                    el = byName[n];
                                }
                            } else {
                                el = byName[n];
                                break;
                            }
                        }
                    }
                }
                if (!el || isDraftSensitiveField(el)) {
                    continue;
                }
                if (entry.kind === "checkbox" || entry.kind === "radio") {
                    el.checked = !!entry.checked;
                } else {
                    el.value = entry.value || "";
                }
                el.dispatchEvent(new Event("change", { bubbles: true }));
                restoredCount += 1;
            }

            if (restoredCount > 0) {
                targetForm.setAttribute("data-cms-dirty", "true");
            }
        }
        return restoredCount;
    }

    function offerDraftRestoreBanner() {
        var raw = null;
        try {
            raw = window.sessionStorage.getItem(getDraftKey());
        } catch (err) {
            return;
        }
        if (!raw) {
            return;
        }

        var payload;
        try {
            payload = JSON.parse(raw);
        } catch (err) {
            clearUnsavedDraft();
            return;
        }

        if (!payload || !payload.savedAtUtcMs || (Date.now() - payload.savedAtUtcMs) > DRAFT_TTL_MS || !payload.forms || payload.forms.length === 0) {
            clearUnsavedDraft();
            return;
        }

        var mainEl = document.getElementById("cmsMainContent");
        var forms = getTrackedForms();
        if (!mainEl || forms.length === 0) {
            return;
        }

        var banner = document.createElement("div");
        banner.className = "cms-draft-banner p-3 mb-3 d-flex flex-column flex-sm-row align-items-sm-center justify-content-between gap-2 cms-no-print";
        banner.setAttribute("role", "status");

        var textWrap = document.createElement("div");
        var titleEl = document.createElement("div");
        titleEl.className = "fw-semibold small cms-ink-primary";
        titleEl.textContent = "Unsaved form draft available";

        var descEl = document.createElement("div");
        descEl.className = "small cms-ink-secondary";
        descEl.textContent = "A local draft saved during a prior session timeout was found for this page.";

        textWrap.appendChild(titleEl);
        textWrap.appendChild(descEl);

        var actions = document.createElement("div");
        actions.className = "d-flex gap-2 flex-shrink-0";

        var restoreBtn = document.createElement("button");
        restoreBtn.type = "button";
        restoreBtn.className = "btn btn-primary btn-sm";
        restoreBtn.textContent = "Restore Draft";

        var discardBtn = document.createElement("button");
        discardBtn.type = "button";
        discardBtn.className = "btn btn-outline-secondary btn-sm";
        discardBtn.textContent = "Discard";

        restoreBtn.addEventListener("click", function () {
            applySavedDraft(payload);
            clearUnsavedDraft();
            if (banner.parentNode) {
                banner.parentNode.removeChild(banner);
            }
        });

        discardBtn.addEventListener("click", function () {
            clearUnsavedDraft();
            if (banner.parentNode) {
                banner.parentNode.removeChild(banner);
            }
        });

        actions.appendChild(restoreBtn);
        actions.appendChild(discardBtn);
        banner.appendChild(textWrap);
        banner.appendChild(actions);

        mainEl.insertBefore(banner, mainEl.firstChild);
    }

    function initUnsavedFormProtection() {
        var forms = getTrackedForms();
        for (var i = 0; i < forms.length; i++) {
            (function (form) {
                var markDirty = function (event) {
                    var target = event.target;
                    if (!target || target.getAttribute("data-cms-ignore-dirty") === "true") {
                        return;
                    }
                    form.setAttribute("data-cms-dirty", "true");
                };
                form.addEventListener("input", markDirty);
                form.addEventListener("change", markDirty);
                form.addEventListener("submit", function (event) {
                    if (event.defaultPrevented) {
                        return;
                    }
                    if (window.jQuery && window.jQuery.fn && window.jQuery.fn.valid && !window.jQuery(form).valid()) {
                        return;
                    }
                    if (form.getAttribute("data-cms-submitting") === "true") {
                        event.preventDefault();
                        return;
                    }
                    var confirmMsg = form.getAttribute("data-cms-confirm");
                    if (confirmMsg && !window.confirm(confirmMsg)) {
                        event.preventDefault();
                        return;
                    }
                    form.setAttribute("data-cms-submitting", "true");
                    form.removeAttribute("data-cms-dirty");
                    clearUnsavedDraft();
                    var submitBtn = document.activeElement && document.activeElement.form === form && document.activeElement.type === "submit"
                        ? document.activeElement
                        : form.querySelector("button[type='submit'], input[type='submit']");
                    if (submitBtn && submitBtn.getAttribute("data-cms-no-lock") !== "true") {
                        submitBtn.setAttribute("data-cms-original-text", submitBtn.textContent || "");
                        submitBtn.classList.add("disabled");
                    }
                });
                form.addEventListener("reset", function () {
                    form.removeAttribute("data-cms-dirty");
                    clearUnsavedDraft();
                });
            })(forms[i]);
        }

        window.addEventListener("beforeunload", function (event) {
            if (suppressBeforeUnloadForTimeout) {
                return;
            }
            if (hasUnsavedForms()) {
                event.preventDefault();
                event.returnValue = "";
            }
        });

        offerDraftRestoreBanner();
    }

    function initSessionCountdown() {
        var modalEl = document.getElementById("cmsSessionExpiryModal");
        var countdownEl = document.getElementById("cmsSessionCountdown");
        var extendBtn = document.getElementById("cmsExtendSessionBtn");
        var unsavedNoticeEl = document.getElementById("cmsSessionUnsavedNotice");
        var statusEl = document.getElementById("cmsSessionKeepAliveStatus");
        if (!modalEl || !countdownEl || !window.bootstrap) {
            return;
        }

        var isAuthenticated = document.body.getAttribute("data-authenticated") === "true";
        if (!isAuthenticated) {
            return;
        }

        var rawTimeout = parseInt(document.body.getAttribute("data-session-timeout-seconds") || "1800", 10);
        var timeoutSeconds = isNaN(rawTimeout) || rawTimeout < 60 ? 1800 : rawTimeout;
        var warningLeadSeconds = timeoutSeconds < 240 ? Math.max(30, Math.floor(timeoutSeconds / 2)) : 120;
        var expiresAtMs = Date.now() + (timeoutSeconds * 1000);
        var modalInstance = window.bootstrap.Modal.getOrCreateInstance(modalEl);
        var modalShown = false;
        var loginBaseUrl = modalEl.getAttribute("data-login-url") || "/Auth/Account/Login";
        var timerId = null;

        function formatSeconds(totalSeconds) {
            var safe = Math.max(0, totalSeconds);
            var mins = Math.floor(safe / 60);
            var secs = safe % 60;
            return (mins < 10 ? "0" : "") + mins + ":" + (secs < 10 ? "0" : "") + secs;
        }

        function setStatusMessage(message, isError) {
            if (!statusEl) {
                return;
            }
            if (!message) {
                statusEl.className = "small mt-2 d-none";
                statusEl.textContent = "";
                return;
            }
            statusEl.className = isError ? "alert alert-danger py-2 px-3 small mt-2 mb-0" : "alert alert-success py-2 px-3 small mt-2 mb-0";
            statusEl.textContent = message;
        }

        function syncUnsavedNotice() {
            if (!unsavedNoticeEl) {
                return;
            }
            var dirty = hasUnsavedForms();
            unsavedNoticeEl.classList.toggle("d-none", !dirty);
            if (dirty) {
                saveUnsavedDraft();
            }
        }

        function tickSession() {
            var remainingSeconds = Math.ceil((expiresAtMs - Date.now()) / 1000);

            if (remainingSeconds <= warningLeadSeconds && !modalShown) {
                modalShown = true;
                setStatusMessage("", false);
                syncUnsavedNotice();
                modalInstance.show();
            }

            if (modalShown) {
                countdownEl.textContent = formatSeconds(remainingSeconds);
            }

            if (remainingSeconds <= 0) {
                if (timerId !== null) {
                    window.clearInterval(timerId);
                    timerId = null;
                }
                if (hasUnsavedForms()) {
                    saveUnsavedDraft();
                }
                suppressBeforeUnloadForTimeout = true;
                var returnUrl = window.location.pathname + window.location.search;
                var sep = loginBaseUrl.indexOf("?") === -1 ? "?" : "&";
                window.location.assign(loginBaseUrl + sep + "reason=timeout&returnUrl=" + encodeURIComponent(returnUrl));
            }
        }

        timerId = window.setInterval(tickSession, 1000);
        document.addEventListener("visibilitychange", function () {
            if (!document.hidden) {
                tickSession();
            }
        });
        window.addEventListener("focus", tickSession);

        modalEl.addEventListener("shown.bs.modal", function () {
            syncUnsavedNotice();
            if (extendBtn && !extendBtn.disabled) {
                extendBtn.focus();
            }
        });

        if (extendBtn) {
            extendBtn.addEventListener("click", function () {
                var pingUrl = extendBtn.getAttribute("data-keepalive-url") || "/Home/KeepAlive";
                var defaultLabel = extendBtn.getAttribute("data-default-label") || "Keep Working";
                extendBtn.disabled = true;
                extendBtn.textContent = "Extending...";
                setStatusMessage("", false);

                window.fetch(pingUrl, {
                    method: "GET",
                    credentials: "same-origin",
                    cache: "no-store"
                })
                    .then(function (res) {
                        if (res.ok) {
                            expiresAtMs = Date.now() + (timeoutSeconds * 1000);
                            modalShown = false;
                            extendBtn.disabled = false;
                            extendBtn.textContent = defaultLabel;
                            modalInstance.hide();
                            return;
                        }
                        throw new Error("HTTP " + res.status);
                    })
                    .catch(function () {
                        extendBtn.disabled = false;
                        extendBtn.textContent = defaultLabel;
                        var msg = "Unable to extend session right now. Please retry.";
                        if (hasUnsavedForms() && saveUnsavedDraft()) {
                            msg += " Your non-sensitive form entries have been saved as a local draft.";
                        }
                        setStatusMessage(msg, true);
                    });
            });
        }
    }

    function initUtilityActions() {
        document.addEventListener("click", function (event) {
            var actionEl = event.target && event.target.closest
                ? event.target.closest("[data-cms-action]")
                : null;
            if (!actionEl) {
                return;
            }

            var action = actionEl.getAttribute("data-cms-action");
            if (action === "back") {
                event.preventDefault();
                if (window.history.length > 1) {
                    window.history.back();
                } else {
                    window.location.assign(actionEl.getAttribute("data-fallback-url") || "/");
                }
            } else if (action === "print") {
                event.preventDefault();
                window.print();
            } else if (action === "reload") {
                event.preventDefault();
                window.location.reload();
            } else if (action === "copy-correlation") {
                event.preventDefault();
                var text = actionEl.getAttribute("data-cms-copy-text") || "";
                if (text && window.navigator && window.navigator.clipboard && window.navigator.clipboard.writeText) {
                    window.navigator.clipboard.writeText(text).then(function () {
                        var original = actionEl.textContent;
                        actionEl.textContent = "Copied";
                        window.setTimeout(function () {
                            actionEl.textContent = original;
                        }, 1800);
                    }).catch(function () {
                        // Ignore clipboard permission denials.
                    });
                }
            }
        });
    }

    function initNavbarScrollElevation() {
        var navbars = document.querySelectorAll(".cms-glass-navbar, .cms-apple-globalnav");
        if (navbars.length === 0) {
            return;
        }
        var update = function () {
            var scrolled = window.scrollY > 8;
            for (var i = 0; i < navbars.length; i++) {
                navbars[i].classList.toggle("is-scrolled", scrolled);
            }
        };
        window.addEventListener("scroll", update, { passive: true });
        update();
    }

    function initAppleGlobalFlyout() {
        var navShell = document.getElementById("cmsAppleNavShell");
        var flyout = document.getElementById("cmsAppleFlyout");
        var curtain = document.getElementById("cmsAppleCurtain");
        if (!navShell || !flyout) {
            return;
        }

        var triggers = navShell.querySelectorAll("[data-flyout-target]");
        var panels = flyout.querySelectorAll("[data-flyout-panel]");
        if (triggers.length === 0 || panels.length === 0) {
            return;
        }

        var closeTimer = null;
        var openedByClickKey = null;

        function cancelClose() {
            if (closeTimer) {
                window.clearTimeout(closeTimer);
                closeTimer = null;
            }
        }

        function openPanel(key, fromClick) {
            cancelClose();
            if (fromClick) {
                openedByClickKey = key;
            } else if (openedByClickKey && openedByClickKey !== key) {
                openedByClickKey = null;
            }
            document.documentElement.classList.add("cms-flyout-open");
            for (var i = 0; i < triggers.length; i++) {
                var isTriggerMatch = triggers[i].getAttribute("data-flyout-target") === key;
                triggers[i].setAttribute("aria-expanded", isTriggerMatch ? "true" : "false");
            }
            for (var j = 0; j < panels.length; j++) {
                var isPanelMatch = panels[j].getAttribute("data-flyout-panel") === key;
                panels[j].classList.toggle("is-active", isPanelMatch);
            }
        }

        function closeFlyout() {
            cancelClose();
            openedByClickKey = null;
            document.documentElement.classList.remove("cms-flyout-open");
            for (var i = 0; i < triggers.length; i++) {
                triggers[i].setAttribute("aria-expanded", "false");
            }
            for (var j = 0; j < panels.length; j++) {
                panels[j].classList.remove("is-active");
            }
        }

        function scheduleClose() {
            if (openedByClickKey !== null) {
                return;
            }
            cancelClose();
            closeTimer = window.setTimeout(closeFlyout, 110);
        }

        for (var i = 0; i < triggers.length; i++) {
            (function (btn) {
                var key = btn.getAttribute("data-flyout-target");
                btn.addEventListener("mouseenter", function () {
                    openPanel(key, false);
                });
                btn.addEventListener("focus", function () {
                    openPanel(key, false);
                });
                btn.addEventListener("click", function (event) {
                    event.preventDefault();
                    if (openedByClickKey === key && btn.getAttribute("aria-expanded") === "true") {
                        closeFlyout();
                    } else {
                        openPanel(key, true);
                    }
                });
                btn.addEventListener("keydown", function (event) {
                    if (event.key === "ArrowDown") {
                        event.preventDefault();
                        openPanel(key, true);
                        var activePanel = flyout.querySelector(".cms-apple-flyout-panel.is-active");
                        var firstLink = activePanel ? activePanel.querySelector("a[href], button") : null;
                        if (firstLink) {
                            firstLink.focus();
                        }
                    }
                });
            })(triggers[i]);
        }

        navShell.addEventListener("focusout", function () {
            window.setTimeout(function () {
                if (!navShell.contains(document.activeElement)) {
                    closeFlyout();
                }
            }, 0);
        });

        navShell.addEventListener("mouseenter", cancelClose);
        navShell.addEventListener("mouseleave", scheduleClose);
        flyout.addEventListener("mouseenter", cancelClose);
        flyout.addEventListener("mouseleave", scheduleClose);

        if (curtain) {
            curtain.addEventListener("mouseenter", scheduleClose);
            curtain.addEventListener("click", closeFlyout);
        }

        document.addEventListener("click", function (event) {
            if (openedByClickKey !== null && !navShell.contains(event.target) && !flyout.contains(event.target)) {
                closeFlyout();
            }
        });

        var flyoutLinks = flyout.querySelectorAll("a[href]");
        for (var l = 0; l < flyoutLinks.length; l++) {
            flyoutLinks[l].addEventListener("click", closeFlyout);
        }

        document.addEventListener("keydown", function (event) {
            if (event.key === "Escape" && document.documentElement.classList.contains("cms-flyout-open")) {
                closeFlyout();
            }
        });
    }

    function initApplePeekStrips() {
        var strips = document.querySelectorAll("[data-cms-peek-strip]");
        for (var i = 0; i < strips.length; i++) {
            (function (strip) {
                var track = strip.querySelector("[data-cms-peek-track]");
                var dots = strip.querySelectorAll("[data-cms-peek-dot]");
                var prevBtn = strip.querySelector("[data-cms-peek-prev]");
                var nextBtn = strip.querySelector("[data-cms-peek-next]");
                var cards = track ? track.querySelectorAll(".cms-apple-peek-card, .cms-apple-gallery-card") : [];
                if (!track || cards.length === 0 || dots.length === 0) {
                    return;
                }

                var currentIdx = 0;

                function setActiveDot(activeIdx) {
                    currentIdx = activeIdx;
                    for (var d = 0; d < dots.length; d++) {
                        var isMatch = d === activeIdx;
                        dots[d].classList.toggle("is-active", isMatch);
                        dots[d].setAttribute("aria-pressed", isMatch ? "true" : "false");
                    }
                    if (prevBtn) {
                        prevBtn.disabled = activeIdx <= 0;
                    }
                    if (nextBtn) {
                        nextBtn.disabled = activeIdx >= cards.length - 1;
                    }
                }

                function scrollToCard(idx) {
                    var bounded = Math.max(0, Math.min(cards.length - 1, idx));
                    var card = cards[bounded];
                    var maxScroll = Math.max(0, track.scrollWidth - track.clientWidth);
                    var rawLeft = card.offsetLeft - Math.max(0, (track.clientWidth - card.clientWidth) / 2);
                    var targetLeft = Math.max(0, Math.min(maxScroll, Math.round(rawLeft)));
                    track.scrollTo({ left: targetLeft, behavior: "smooth" });
                    setActiveDot(bounded);
                }

                setActiveDot(0);

                for (var d = 0; d < dots.length; d++) {
                    (function (dot, idx) {
                        dot.addEventListener("click", function () {
                            scrollToCard(idx);
                        });
                    })(dots[d], d);
                }

                if (prevBtn) {
                    prevBtn.addEventListener("click", function () {
                        scrollToCard(currentIdx - 1);
                    });
                }

                if (nextBtn) {
                    nextBtn.addEventListener("click", function () {
                        scrollToCard(currentIdx + 1);
                    });
                }

                track.addEventListener("scroll", function () {
                    var maxScroll = Math.max(0, track.scrollWidth - track.clientWidth);
                    if (maxScroll <= 0 || cards.length <= 1) {
                        setActiveDot(0);
                        return;
                    }
                    var ratio = Math.max(0, Math.min(1, track.scrollLeft / maxScroll));
                    var bestIdx = Math.round(ratio * (cards.length - 1));
                    setActiveDot(bestIdx);
                }, { passive: true });
            })(strips[i]);
        }
    }

    function initScrollReveals() {
        var targets = document.querySelectorAll("[data-cms-reveal]");
        if (targets.length === 0) {
            return;
        }
        var reduceMotion = false;
        try {
            reduceMotion = window.matchMedia && window.matchMedia("(prefers-reduced-motion: reduce)").matches;
        } catch (err) {
            reduceMotion = false;
        }
        if (reduceMotion || !("IntersectionObserver" in window)) {
            for (var i = 0; i < targets.length; i++) {
                targets[i].classList.add("is-visible");
            }
            return;
        }

        document.documentElement.classList.add("cms-js-anim");

        function revealVisibleOrPassed() {
            var remaining = 0;
            var thresholdY = window.innerHeight * 0.98;
            for (var idx = 0; idx < targets.length; idx++) {
                if (targets[idx].classList.contains("is-visible")) {
                    continue;
                }
                var rect = targets[idx].getBoundingClientRect();
                if (rect.top <= thresholdY) {
                    targets[idx].classList.add("is-visible");
                } else {
                    remaining += 1;
                }
            }
            return remaining;
        }

        var observer = new window.IntersectionObserver(function (entries) {
            for (var j = 0; j < entries.length; j++) {
                if (entries[j].isIntersecting) {
                    entries[j].target.classList.add("is-visible");
                    observer.unobserve(entries[j].target);
                }
            }
        }, { threshold: 0.01, rootMargin: "0px 0px 140px 0px" });

        for (var k = 0; k < targets.length; k++) {
            observer.observe(targets[k]);
        }

        var onScrollReveal = function () {
            if (revealVisibleOrPassed() === 0) {
                window.removeEventListener("scroll", onScrollReveal);
            }
        };
        window.addEventListener("scroll", onScrollReveal, { passive: true });
        revealVisibleOrPassed();
    }

    function initWorkspaceEnhancements() {
        document.addEventListener("click", function (event) {
            var togglePwd = event.target && event.target.closest ? event.target.closest("[data-cms-toggle-password]") : null;
            if (togglePwd) {
                var targetId = togglePwd.getAttribute("data-cms-toggle-password");
                targetId = targetId ? targetId.replace(/^#/, "") : "";
                var input = targetId ? document.getElementById(targetId) : null;
                if (input) {
                    var nextType = input.getAttribute("type") === "password" ? "text" : "password";
                    input.setAttribute("type", nextType);
                    togglePwd.textContent = nextType === "text" ? "Hide" : "Show";
                    togglePwd.setAttribute("aria-pressed", nextType === "text" ? "true" : "false");
                }
            }
        });

        var filterBoxes = document.querySelectorAll("[data-cms-table-filter]");
        for (var i = 0; i < filterBoxes.length; i++) {
            (function (box) {
                var tableSel = box.getAttribute("data-cms-table-filter");
                var table = tableSel ? document.querySelector(tableSel) : null;
                if (!table) {
                    return;
                }
                var scope = box.closest("section, .cms-solid-panel");
                var tableScope = table.closest("section, .cms-solid-panel");
                var chips = scope ? scope.querySelectorAll("[data-cms-status-chip]") : [];
                if ((!chips || chips.length === 0) && tableScope) {
                    chips = tableScope.querySelectorAll("[data-cms-status-chip]");
                }
                var activeStatus = "all";
                var emptyNotice = (scope && scope.querySelector("[data-cms-filter-empty]"))
                    || (tableScope && tableScope.querySelector("[data-cms-filter-empty]"))
                    || null;

                function applyFilters() {
                    var q = (box.value || "").trim().toLowerCase();
                    var rows = table.querySelectorAll("tbody tr");
                    var visible = 0;
                    for (var r = 0; r < rows.length; r++) {
                        var row = rows[r];
                        if (row.getAttribute("data-cms-empty-row") === "true") {
                            continue;
                        }
                        var rowText = (row.textContent || "").toLowerCase();
                        var rowStatus = (row.getAttribute("data-status") || "").toLowerCase();
                        var matchQuery = !q || rowText.indexOf(q) !== -1;
                        var matchStatus = activeStatus === "all" || rowStatus === activeStatus;
                        var show = matchQuery && matchStatus;
                        row.classList.toggle("d-none", !show);
                        if (show) {
                            visible += 1;
                        }
                    }
                    if (emptyNotice) {
                        emptyNotice.classList.toggle("d-none", visible > 0 || rows.length === 0);
                    }
                }

                box.addEventListener("input", applyFilters);
                for (var c = 0; c < chips.length; c++) {
                    (function (chip) {
                        chip.addEventListener("click", function () {
                            activeStatus = (chip.getAttribute("data-cms-status-chip") || "all").toLowerCase();
                            for (var k = 0; k < chips.length; k++) {
                                chips[k].classList.toggle("is-active", chips[k] === chip);
                            }
                            applyFilters();
                        });
                    })(chips[c]);
                }
            })(filterBoxes[i]);
        }

        var demoChips = document.querySelectorAll("[data-cms-fill-user]");
        for (var d = 0; d < demoChips.length; d++) {
            (function (btn) {
                btn.addEventListener("click", function () {
                    var u = document.getElementById("UsernameOrEmail");
                    var p = document.getElementById("Password");
                    var submitBtn = document.getElementById("cmsLoginSubmitBtn");
                    if (u) {
                        u.value = btn.getAttribute("data-cms-fill-user") || "";
                    }
                    if (p) {
                        p.value = btn.getAttribute("data-cms-fill-pass") || "";
                    }
                    if (submitBtn) {
                        submitBtn.focus();
                    }
                });
            })(demoChips[d]);
        }
    }

    document.addEventListener("DOMContentLoaded", function () {
        initTransparencyToggle();
        initNavbarScrollElevation();
        initAppleGlobalFlyout();
        initApplePeekStrips();
        initScrollReveals();
        initCommandPalette();
        initUtilityActions();
        initValidationDefaults();
        initBootstrapClientValidation();
        initVerticalGridNav();
        initUnsavedFormProtection();
        initSessionCountdown();
        initWorkspaceEnhancements();
    });

    CMS.Shell = {
        initDataTable: initDataTable,
        initVerticalGridNav: initVerticalGridNav,
        applySolidSurface: applySolidSurface,
        enforceBackdropLayerBudget: enforceBackdropLayerBudget,
        hasUnsavedForms: hasUnsavedForms,
        saveUnsavedDraft: saveUnsavedDraft,
        clearUnsavedDraft: clearUnsavedDraft
    };

    window.CMS = CMS;
})(window, document);
