# CMS.Web/Scripts

## Overview
Client-side JavaScript shell behavior for `CMS.Web`. Implements Apple Liquid Glass 3-way reduced-transparency fallback and <=3 backdrop-filter layer budgeting, global navigation flyouts/peek strips/scroll reveals, `Ctrl+K` command palette, jQuery Validate/DataTables defaults, Enter-key vertical grid navigation, sensitive-field-filtered form draft recovery, and the session timeout warning/keep-alive countdown.

## Interface
- `cms-shell.js:window.CMS.Shell` - Public API object exposing:
  - `initDataTable(selector, options)`
  - `initVerticalGridNav(selector)`
  - `applySolidSurface(isSolid)`
  - `enforceBackdropLayerBudget()`
  - `hasUnsavedForms()`
  - `saveUnsavedDraft()`
  - `clearUnsavedDraft()`
- `cms-shell.js` - `DOMContentLoaded` initializer binding transparency toggles, command palette (`Ctrl+K`/`Cmd+K`), validation defaults, vertical grid nav, unsaved form protection, session countdown (`#cmsSessionExpiryModal`), utility actions (`[data-cms-action]`), navbar scroll elevation, Apple global flyout, peek strips, and scroll reveals.

## Invariants
- Backdrop layer budget (`enforceBackdropLayerBudget`) strictly caps simultaneous active `backdrop-filter` surfaces to `<= 3`, prioritizing persistent chrome/modals/drawers and deferring excess `.cms-main-content .cms-glass-surface` elements via `cms-blur-deferred`.
- 3-way reduced transparency (`isOsSolidForced` + `applySolidSurface`) honors `(prefers-reduced-transparency: reduce)` and `(prefers-contrast: more)` while persisting manual overrides in `localStorage`.
- Unsaved form draft protection skips `/auth/account` routes, `[data-cms-ignore-dirty="true"]`, and sensitive fields (`password`, `file`, `hidden`, `submit`, `button`, `reset`, `[data-cms-no-draft="true"]`, `__requestverificationtoken`, or names containing `password`, `otp`, `token`, `aadhaar`, `pan`, or `secret`), and expires drafts after 2 hours (`7200000` ms).
- Session countdown only activates when `body[data-authenticated="true"]`, clamps `timeoutSeconds >= 60` (default `1800`), warns 120 seconds early (or half timeout when `< 240`), and sets `suppressBeforeUnloadForTimeout = true` before timeout redirect.

## Side Effects
- Mutates DOM classes/attributes (`cms-solid-surface`, `cms-flyout-open`, `cms-js-anim`, `cms-offcanvas-open`, `cms-blur-deferred`, `is-visible`, `is-scrolled`, `aria-*`), inserts `.cms-draft-banner`, and configures `jQuery.validator` / `DataTables`.
- Reads/writes `localStorage["cms.ui.solidSurface"]` and `sessionStorage["cms.unsavedDraft:<path><search>"]`.
- Calls `fetch` to keep-alive URL, `window.location.assign`, `history.back()`, `location.reload()`, `navigator.clipboard.writeText`, and `setInterval`/`setTimeout`.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
