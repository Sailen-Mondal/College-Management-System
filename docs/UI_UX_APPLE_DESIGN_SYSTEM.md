# CMS UI/UX Design System & Apple India Redesign Guide

**Author:** Anushka  
**Date:** 2026-12-04  
**Reference Inspiration:** `https://www.apple.com/in/`  
**Baseline Constraint:** `Decision D-01` (Bootstrap 5.3 + `cms-liquid-glass.css` only, WCAG 2.1 AA contrast, `<= 3` simultaneous `backdrop-filter` layers, 3-way Safari fallback, opaque `#FFFFFF` operational surfaces, clean A4 `@media print`, zero emojis).

---

## 1. Essential Design Patterns for Modern Websites & Portals

A high-trust homepage or campus portal succeeds when visual aesthetics, spatial rhythm, and functional clarity work together without distracting the user. Based on modern UX research and direct inspection of `https://www.apple.com/in/`, the following structural and interactive patterns form the complete blueprint.

### 1.1 Auth-Gated Experience Separation (Public Landing vs Authenticated Workspace)
- **Public Visitors (`!Request.IsAuthenticated`)**:
  - **Zero left ERP sidebar**, zero diagnostic banners (`Backend Service Offline`, `Guest Preview`), zero `Ctrl+K` admin quick jump, and zero links to `[Authorize]`-protected endpoints (`/MasterData`, `/Students`, `/Attendance`, `/Exams`, `/Fees`, `/Reports`, `/HostelTransport`, `/Communication`, `/Faculty`, `/Portal`, `/Auth` admin).
  - Displays only public routes (`/` Home, `/Admissions`, `/Admissions?tab=track`) and explicit role sign-in entry points routed cleanly through `/Auth/Account/Login?returnUrl=...` (Student & Parent, Faculty & Teacher, Registrar & Staff, Administrator).
- **Authenticated Users (`Request.IsAuthenticated`)**:
  - Displays role-filtered sidebar (`_SidebarMenu.cshtml`), Quick Jump (`Ctrl+K`) filtered to the user's granted role, session timeout protection, and crisp opaque `#FFFFFF` operational tables.

### 1.2 Structural Homepage / Landing Anatomy (Top-to-Bottom Flow)
1. **Apple Global Top Bar & Hover-Expand Flyout (`#cmsAppleGlobalNav`, `#cmsAppleFlyout`, `#cmsAppleCurtain`):**
   - Sticky `44px` desktop (`48px` mobile) bar with `rgba(250, 250, 252, 0.80)` and `saturate(180%) blur(20px)`, centered `max-width: 1024px`.
   - Hovering or focusing `Admissions`, `Programs`, `Campus Life`, or `Portals` smoothly expands a full-width 3-column Apple mega-menu flyout while fading in a `blur(20px)` page curtain underneath (`html.cms-flyout-open`).
2. **Promo Ribbon (`.cms-apple-ribbon-band`):**
   - Compact single-line 2026-27 admissions bar with inline `Apply Online >` chevron CTA.
3. **Full-Bleed Photographic Hero Stages (`.cms-apple-stage-hero`):**
   - Light architectural campus hero (`hero-campus-light.jpg`) followed by dark studio hero (`hero-lab-dark.jpg`) and light studio programs showcase (`tile-academics.jpg`), each with upper readability scrims and GPU hover image zoom-expand (`scale(1) -> scale(1.032)`).
4. **2-Column Photographic Bento Grid (`.cms-apple-photo-grid`):**
   - `12px` white structural gutters separating 4 full-bleed photo tiles (`tile-faculty-portal.jpg`, `tile-student-campus.jpg`, `tile-library.jpg`, `tile-academics.jpg`) with smooth `scale(1.05)` hover expand and dual pill CTAs (`Sign In as Faculty`, `Sign In as Student`, `Apply for Campus`, `Sign In as Staff`).
5. **Immersive Horizontal Peek Gallery (`.cms-apple-gallery-track`):**
   - `scroll-snap-type: x mandatory` horizontal photographic carousel (`Life at Vidyasagar`) with peeking adjacent slides, hover zoom, prev/next buttons, and `.cms-apple-dotnav` pagination.
6. **Public Apple Global Footer (`.cms-apple-public-footer`):**
   - `#f5f5f7` grounded 4-column directory (`Admissions`, `Schools & Campus`, `Portals (Sign In)`, `Accessibility & Standards`) with `Solid Mode` toggle and zero protected routes.

---

## 2. Hover Effects, Motion Physics & Smoothness Architecture

Smoothness is perceptual and technical: animations must feel tactile and calm while sustaining 60fps+ with zero layout thrashing.

### 2.1 GPU-Composited Animation Rule
- **Never animate layout-triggering properties** (`width`, `height`, `margin`, `padding`, `top`, `left`).
- **Animate only compositor-safe properties:** `transform` (`translate3d` / `translateY` / `translateX` / `scale`) and `opacity`, plus subtle color/border transitions (`background-color`, `border-color`, `color`, `box-shadow`).

### 2.2 Motion Timing Curves (`--cms-ease-*`)
| Interaction Type | Duration | Easing Curve | Purpose |
|---|---|---|---|
| **Hover Lift / Card Glide** | `240ms` | `cubic-bezier(0.16, 1, 0.3, 1)` | Fast initial response with silky deceleration. |
| **Button Press (`:active`)** | `120ms` | `cubic-bezier(0.4, 0, 0.2, 1)` | Tactile `scale(0.985)` feedback confirming click. |
| **Color / Chrome Scrim** | `220ms–320ms` | `cubic-bezier(0.4, 0, 0.6, 1)` | Calm Apple-style ink and backdrop opacity shift. |
| **Chevron Micro-Glide** | `200ms` | `cubic-bezier(0.16, 1, 0.3, 1)` | Inline chevron icon shifts `translateX(3px)` on link hover. |
| **Scroll Reveal** | `420ms` | `cubic-bezier(0.16, 1, 0.3, 1)` | Progressive `opacity: 0 -> 1` and `translateY(10px -> 0)` via `IntersectionObserver`. |

### 2.3 Curated Hover & Micro-Interaction Catalog
- **Primary & Outlined Pill Buttons (`.btn-primary`, `.btn-outline-primary`):**
  - `border-radius: 980px`.
  - Hover: slight upward micro-lift (`translateY(-1px)`) + crisp `#0076df` fill (outlined pills smoothly fill `#0076df` with `#ffffff` text).
  - Active: `scale(0.985)` with `#006edb` press color.
  - Focus-visible: `outline: 2px solid #0071e3; outline-offset: 2px;`.
- **Showcase & KPI Tiles (`.cms-apple-tile`, `.cms-apple-kpi-tile`, `.cms-apple-peek-card`):**
  - Hover: restrained `translateY(-2px)` + subtle border contrast shift (`rgba(15, 23, 42, 0.16)`) and whisper-light ambient shadow (`0 10px 28px rgba(15, 23, 42, 0.06)`).
  - Never resize layout boxes or shift neighboring tiles.
- **Sidebar Navigation Links (`.cms-nav-link`):**
  - Hover: gentle `rgba(15, 23, 42, 0.055)` pill highlight and crisp `#0f172a` text contrast.
  - Active route: soft `#0071e3` `10%` tint with left accent bar and `#1e40af` semibold ink.
- **Interactive Table Rows (`.cms-solid-table tbody tr`):**
  - Smooth row highlight (`#f8fafc`) on hover so dense directories and registers remain easy to track across wide screens.
- **Segmented Tabs (`.nav-tabs .nav-link`):**
  - Pill-shaped hover wash and elevated white active pill with crisp border and subtle shadow.

### 2.4 Mandatory Accessibility & Reduced Motion Fallbacks
- **`@media (prefers-reduced-motion: reduce)`:** Disables all slide/lift/reveal transforms, smooth scroll animations, and transitions (`transition-duration: 0.01ms !important`) so users with vestibular sensitivities experience immediate state swaps.
- **3-Way Reduced-Transparency Fallback:**
  1. `@supports not (backdrop-filter: blur(1px))`
  2. `@media (prefers-reduced-transparency: reduce)` and `@media (prefers-contrast: more)`
  3. Manual `Solid Mode` toggle (`#cmsTransparencyToggle` persisting `cms.ui.solidSurface` in `localStorage`)
- **Layer Budget (`<= 3` simultaneous `backdrop-filter` layers):**
  - Enforced dynamically in `cms-shell.js` (`enforceBackdropLayerBudget()`), suspending background surface blur whenever a modal or mobile offcanvas sidebar opens.

---

## 3. Apple India -> CMS Token & Component Mapping

| Apple India Pattern | CMS Implementation (`CMS.Web`) | File Location |
|---|---|---|
| `#globalnav` (`rgba(250,250,252,.8)`, `saturate(180%) blur(20px)`) | `.cms-glass-navbar` + `.is-scrolled` | [cms-liquid-glass.css](file:///d:/Repo/College%20Managemnet%20System/CMS.Web/Content/css/cms-liquid-glass.css) |
| `#f5f5f7` page surface + `12px` white/clean gutters | `--cms-canvas-bg: #f5f5f7` + `--cms-apple-gutter: 12px` | [cms-liquid-glass.css](file:///d:/Repo/College%20Managemnet%20System/CMS.Web/Content/css/cms-liquid-glass.css) |
| `#0071e3` / `#0076df` / `#006edb` `980px` pill CTAs | `.btn-primary`, `.btn-outline-primary`, `.cms-btn-apple-hero` | [cms-liquid-glass.css](file:///d:/Repo/College%20Managemnet%20System/CMS.Web/Content/css/cms-liquid-glass.css) |
| `.section-ribbon` top promo bar | `.cms-apple-ribbon` + `.cms-link-chevron` | [Index.cshtml](file:///d:/Repo/College%20Managemnet%20System/CMS.Web/Views/Home/Index.cshtml) |
| `.section-hero` full-bleed showcase | `.cms-glass-surface.cms-apple-hero` | [Index.cshtml](file:///d:/Repo/College%20Managemnet%20System/CMS.Web/Views/Home/Index.cshtml) |
| `.section-promo` 2-col tile grid | `.cms-apple-tile-grid` (`--iris`, `--dark`, `--cyan`, `--light`) | [Index.cshtml](file:///d:/Repo/College%20Managemnet%20System/CMS.Web/Views/Home/Index.cshtml) |
| Apple TV+ peek gallery + `.dotnav` | `.cms-apple-peek-track` + `.cms-apple-dotnav` + prev/next controls | [Index.cshtml](file:///d:/Repo/College%20Managemnet%20System/CMS.Web/Views/Home/Index.cshtml), [cms-shell.js](file:///d:/Repo/College%20Managemnet%20System/CMS.Web/Scripts/cms-shell.js) |
| `#ac-globalfooter` directory + footnotes | `.cms-apple-footer` (excluded from A4 print) | [_Layout.cshtml](file:///d:/Repo/College%20Managemnet%20System/CMS.Web/Views/Shared/_Layout.cshtml) |

---

## 4. Verification & Quality Gates

1. **Static Guardrails:** `.\scripts\verify-guardrails.ps1` must report `PASS (0 violations)`.
2. **Release Build:** `MSBuild.exe CMS.Web\CMS.Web.csproj /p:Configuration=Release` must compile with 0 errors.
3. **Browser Visual & Smoothness Audit:**
   - Desktop (`1440x900`) and mobile (`390x844`) layout check (zero horizontal page overflow, single-column collapse on `< 768px`, offcanvas drawer works cleanly).
   - Interactive checks: navbar scroll elevation, card/button hover feedback, horizontal peek carousel prev/next + dot sync, `Ctrl+K` Command Palette filter/keyboard nav, `Solid Mode` toggle persistence, and WCAG 2.1 AA text contrast on light/dark tiles.
