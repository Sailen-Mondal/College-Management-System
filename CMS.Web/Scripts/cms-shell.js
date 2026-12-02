// Author: Anushka
// Date: 2026-12-02
// Purpose: Client-side shell behavior for solid-surface toggle, Ctrl+K command palette, DataTables, validation, and session countdown.

(function (window, document) {
    "use strict";

    var SOLID_STORAGE_KEY = "cms.ui.solidSurface";
    var CMS = window.CMS || {};

    function applySolidSurface(isSolid) {
        var root = document.documentElement;
        if (isSolid) {
            root.classList.add("cms-solid-surface");
        } else {
            root.classList.remove("cms-solid-surface");
        }

        var toggleBtn = document.getElementById("cmsTransparencyToggle");
        if (toggleBtn) {
            toggleBtn.setAttribute("aria-pressed", isSolid ? "true" : "false");
            var label = toggleBtn.querySelector("[data-role='toggle-label']");
            if (label) {
                label.textContent = isSolid ? "Glass Mode" : "Solid Mode";
            }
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

        var toggleBtn = document.getElementById("cmsTransparencyToggle");
        if (!toggleBtn) {
            return;
        }

        toggleBtn.addEventListener("click", function () {
            var next = !document.documentElement.classList.contains("cms-solid-surface");
            applySolidSurface(next);
            try {
                window.localStorage.setItem(SOLID_STORAGE_KEY, next ? "true" : "false");
            } catch (err) {
                // Ignore storage quota errors in restricted browser modes.
            }
        });
    }

    function initCommandPalette() {
        var modalEl = document.getElementById("cmsCommandPaletteModal");
        var searchInput = document.getElementById("cmsCommandPaletteInput");
        var listEl = document.getElementById("cmsCommandPaletteList");
        if (!modalEl || !searchInput || !listEl || !window.bootstrap) {
            return;
        }

        var modalInstance = window.bootstrap.Modal.getOrCreateInstance(modalEl);

        function filterCommands() {
            var term = (searchInput.value || "").trim().toLowerCase();
            var items = listEl.querySelectorAll("[data-command-item]");
            for (var i = 0; i < items.length; i++) {
                var item = items[i];
                var haystack = (item.getAttribute("data-search-text") || item.textContent || "").toLowerCase();
                item.classList.toggle("d-none", term.length > 0 && haystack.indexOf(term) === -1);
            }
        }

        document.addEventListener("keydown", function (event) {
            if ((event.ctrlKey || event.metaKey) && event.key && event.key.toLowerCase() === "k") {
                event.preventDefault();
                searchInput.value = "";
                filterCommands();
                modalInstance.show();
            }
        });

        var triggerBtn = document.getElementById("cmsCommandPaletteTrigger");
        if (triggerBtn) {
            triggerBtn.addEventListener("click", function () {
                searchInput.value = "";
                filterCommands();
                modalInstance.show();
            });
        }

        modalEl.addEventListener("shown.bs.modal", function () {
            searchInput.focus();
        });

        searchInput.addEventListener("input", filterCommands);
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
                error.insertAfter(element);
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

    function initSessionCountdown() {
        var modalEl = document.getElementById("cmsSessionExpiryModal");
        var countdownEl = document.getElementById("cmsSessionCountdown");
        var extendBtn = document.getElementById("cmsExtendSessionBtn");
        if (!modalEl || !countdownEl || !window.bootstrap) {
            return;
        }

        var isAuthenticated = document.body.getAttribute("data-authenticated") === "true";
        if (!isAuthenticated) {
            return;
        }

        var timeoutSeconds = parseInt(document.body.getAttribute("data-session-timeout-seconds") || "1800", 10);
        var warningLeadSeconds = 120;
        var remainingSeconds = isNaN(timeoutSeconds) ? 1800 : timeoutSeconds;
        var modalInstance = window.bootstrap.Modal.getOrCreateInstance(modalEl);
        var modalShown = false;

        function formatSeconds(totalSeconds) {
            var safe = Math.max(0, totalSeconds);
            var mins = Math.floor(safe / 60);
            var secs = safe % 60;
            return (mins < 10 ? "0" : "") + mins + ":" + (secs < 10 ? "0" : "") + secs;
        }

        var timerId = window.setInterval(function () {
            remainingSeconds -= 1;

            if (remainingSeconds <= warningLeadSeconds && !modalShown) {
                modalShown = true;
                modalInstance.show();
            }

            if (modalShown) {
                countdownEl.textContent = formatSeconds(remainingSeconds);
            }

            if (remainingSeconds <= 0) {
                window.clearInterval(timerId);
                window.location.href = "/Auth/Account/Login?reason=timeout";
            }
        }, 1000);

        if (extendBtn) {
            extendBtn.addEventListener("click", function () {
                var pingUrl = extendBtn.getAttribute("data-keepalive-url") || "/Home/KeepAlive";
                window.fetch(pingUrl, { method: "GET", credentials: "same-origin" })
                    .then(function (res) {
                        if (res.ok) {
                            remainingSeconds = isNaN(timeoutSeconds) ? 1800 : timeoutSeconds;
                            modalShown = false;
                            modalInstance.hide();
                        }
                    })
                    .catch(function () {
                        // Keep modal visible if network ping fails.
                    });
            });
        }
    }

    document.addEventListener("DOMContentLoaded", function () {
        initTransparencyToggle();
        initCommandPalette();
        initValidationDefaults();
        initSessionCountdown();
    });

    CMS.Shell = {
        initDataTable: initDataTable,
        applySolidSurface: applySolidSurface
    };

    window.CMS = CMS;
})(window, document);
