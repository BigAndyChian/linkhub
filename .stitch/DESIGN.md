# Design System: LinkHub Updater

## 1. Visual Theme & Atmosphere

"A nocturnal screening room meets a precision field instrument." A dark, warm-graphite Windows desktop utility for updating the LinkHub Android app on up to three devices. The mood is calm, exact and trustworthy: editorial headlines, mono micro-labels, hairline dividers, and a single warm copper signal color reserved for the primary action, current step and live progress. Texture comes from tonal layering, a barely-there film grain (3.5%) and one soft copper ambient glow behind the primary workspace — never from glassmorphism, neon or glossy gradients.

Density 7/10 (compact, information-rich) · Variance 5/10 (asymmetric two-zone welcome workspace, stacked full-width modules after step 1) · Motion 4/10 (restrained springs, one breathing active-state loop). Desktop-first for a fixed compact app window of 920×620 logical px (minimum width 880 px); the whole shell must fit with zero page scroll. Only the device table scrolls internally when more than four rows are present.

The visual language is inherited from VidGrab's Nocturnal Screening Room and adapted into a tighter, task-focused updater: a slim dark native title bar above an in-app dark header, a three-step progress rail, two asymmetric panels on step 1, and hairline-separated modules on steps 2–3.

## 2. Color Palette & Roles

- **Obsidian Stage** (#0C0D10) — application canvas / window base and footer strip.
- **Graphite Panel** (#14161A) — title bar, in-app header, primary panel surfaces.
- **Raised Graphite** (#1B1E24) — inputs, option rows, device-result summary strip, task/detail tiles, hover surfaces.
- **Lifted Graphite** (#232730) — chips, pressed surfaces, progress tracks, skeletons.
- **Bone White** (#F3EFE6) — primary text, headings, emphasized numerals, active labels.
- **Warm Mist** (#A39E93) — secondary text, metadata, descriptions.
- **Dim Ash** (#6F6B63) — tertiary labels, placeholders, disabled text, pending step nodes.
- **Hairline** (rgba(243,239,230,0.08)) — 1px structural borders and dividers.
- **Hairline Strong** (rgba(243,239,230,0.16)) — focus edges, selected outlines, secondary-button borders, modal borders.
- **Ember Copper** (#E8703A) — THE single accent: primary CTA fill, active step, progress fill, focus ring, checked controls, current-section eyebrow, key highlights.
- **Copper Hover** (#F28551) — hover state of accent fills.
- **Copper Pressed** (#CF5E2C) — pressed state of accent fills.
- **Copper Tint** (rgba(232,112,58,0.14)) — selected rows, active-step halo, tinted chips, focus halo.
- **Ink on Copper** (#180D07) — text and icons placed on copper fills.
- **Signal Green** (#63C99B) — verified, success, connected, completed status only.
- **Signal Amber** (#E3B25C) — warning, paused, pending attention, preflight notice only.
- **Signal Red** (#EF6E62) — errors, destructive actions, failed progress fill only.

Only these hues exist. Platform and device names are never brand-colored — they are neutral text with a 5px copper dot when a marker is needed. Never use purple, blue or teal as UI accents. Never pure black (#000000) or pure white (#FFFFFF). No gradients on text or buttons. Background texture: one radial copper glow (≤ 0.07 opacity) behind the primary workspace and a fixed SVG noise overlay at 3.5% opacity.

## 3. Typography Rules

- **Display / Headlines:** `Figtree` with Chinese set in DengXian (等线) on Windows (`Noto Sans SC` is the design/rendering fallback) — tight tracking (-0.01em), weight 600–700. App title 22px/28px; page/card title 15–16px/22px; section title 13px/20px. Chinese and Latin may mix in one line.
- **Body / UI:** `Figtree` for Latin and `Noto Sans SC` (DengXian in production) for Chinese — 13px/20px controls and body, 12px/18px captions, 11px/16px micro-labels. Secondary copy in Warm Mist.
- **Mono / Labels / Numerals:** `JetBrains Mono` — eyebrows, section numbering, version badges, IP:port, version comparisons, sizes, byte counts, percentages, speeds and hashes. Uppercase Latin eyebrows are 10–11px, letter-spacing 0.12em, in Ember Copper or Dim Ash. Table numerals and IP addresses use mono tabular figures.
- Rules: reading paragraphs max 65ch. Table/log copy never uses italics. No serif fonts anywhere. Never use Inter or system defaults as the identity. Smallest text is 11px (mono eyebrows and micro-labels only). No emoji.

## 4. Component Stylings

- **App Shell:** A 32px slim native-style dark title bar (Obsidian Stage, bottom Hairline): tiny app icon + "LinkHub Updater" 12px Warm Mist on the left, minimalist window controls on the right (minimize, maximize, close as 1px line glyphs, 32×32 hit areas, close hover turns Signal Red). Below: a 56px in-app dark header (Graphite Panel, bottom Hairline) with a 28px Ember Copper rounded-8 square brand mark containing a dark interlocked-link glyph, "LinkHub Updater" in Bone White 21px/28px weight 700, a mono version chip `v1.13.0`, and at far right a 36px language dropdown (globe icon + "简体中文" + chevron, Raised Graphite, radius 10px, Hairline Strong). No hamburger menus, no side navigation rail.
- **Workflow Stepper:** A 44px horizontal rail of three steps — `01 升级文件`, `02 选择设备`, `03 升级与验证` — sitting full-width below the header on Obsidian Stage. Each step has a 20px node + mono two-digit index + 12px label, connected by 1px Hairline lines. Done = Signal Green check node with Hairline Strong line; active = Ember Copper node/ring with a soft 2px Copper Tint halo and a slow 2s breathing ring; pending = Dim Ash outline node and Dim Ash label. Completed/active steps sit on a subtle Copper Tint or Raised Graphite rounded-10 capsule; pending steps stay flat on the canvas. No heavy filled progress pills.
- **Buttons:** Radius 11px; default height 38px, primary 42px; label 13px weight 600. Primary: Ember Copper fill with Ink on Copper text, no glow; hover Copper Hover; pressed Copper Pressed and 1px down. Secondary/ghost: Graphite surface or transparent, 1px Hairline Strong, Bone White text; hover Raised Graphite. Ghost text-only: Warm Mist, hover Bone White/Raised Graphite. Destructive: ghost with Signal Red text and 1px Signal Red border; hover Signal Red tint background. Disabled: Lifted Graphite fill, Dim Ash text, no border highlight. Icon buttons: 34×34, radius 9, ghost. Focus ring: 2px Ember Copper at 40% opacity, 2px offset.
- **Inputs:** Label above (12px Warm Mist), field 40px, Raised Graphite, 1px Hairline, radius 10px, placeholder Dim Ash; focus = copper border plus 3px Copper Tint halo. Inline error text is 12px Signal Red with an alert glyph.
- **Panels:** Graphite Panel fill, radius 16px, 1px Hairline, no drop shadows — depth comes from tone and hairlines only. Padding 16–20px. A panel header uses a mono eyebrow above a 15px Bone White title; optional chips/actions align to the top right.
- **Section Header Pattern:** eyebrow `01 — 升级文件` in Ember Copper mono 10–11px uppercase with 0.12em tracking, then title 15px Bone White, optional one-line Warm Mist description below, optional right-aligned mono meta or chip. Use on every module.
- **Chips / Badges:** 22–24px tall, radius 7px (pills only for status tags), 11–12px weight 600. Neutral = Lifted Graphite + Warm Mist; accent = Copper Tint + Ember Copper; success = rgba(99,201,155,0.14) + Signal Green; warning = rgba(227,178,92,0.14) + Signal Amber; danger = rgba(239,110,98,0.14) + Signal Red. Version badges are mono, neutral or copper tinted.
- **Progress:** 6px track in Lifted Graphite, radius full; fill Ember Copper with a subtle 2s breathing opacity loop (0.86 → 1). Percentage in JetBrains Mono (20–28px, Bone White) above the track at right or on the upgrade header; byte/size text 11–12px mono Warm Mist. Indeterminate: a 35%-wide copper bar sliding, plus skeleton rows for device scanning — never circular spinners. A failed transfer keeps its actual progress instead of jumping to 100% and turns the fill Signal Red. Paused turns the fill Signal Amber.
- **Checkboxes / Option Rows:** Custom 17px rounded-5 checkbox; unchecked = Raised Graphite with Hairline Strong; checked = Ember Copper fill with Ink on Copper check. Option row = full-width Raised Graphite rounded-10 card, 1px Hairline, 10–12px padding, 12px gap between rows. Label 13px Bone White, helper 12px Warm Mist directly below. Warning note row = transparent with Signal Amber 14px alert glyph and 12px Signal Amber text. Never use native blue checkboxes.
- **Tables:** No outer border, no vertical grid lines and no zebra striping. Header row 10–11px uppercase mono Dim Ash with 0.08em tracking; rows separated by Hairline; 10–12px vertical padding; 42px min row height. Selected/eligible row = subtle Copper Tint wash with a 2px Ember Copper bar on the left edge. Columns: Select (checkbox) · LinkHub (Bone White 13px weight 600, optional small copper dot) · IP 和端口 (mono 12px Warm Mist) · 版本比对 (mono `20091 → 22001`, updated target in Bone/Copper) · 状态 (Signal color icon + text) · 删除 Termux (copper checkbox where the package exists; Dim Ash em dash where absent). In progress/results views the Select and Remove Termux columns are hidden. Table sits inside a Graphite Panel with 16–20px header padding; rows span the panel width.
- **Device Result Summary Strip:** One continuous Raised Graphite rounded-12 panel divided by Hairline into four cells (验证通过 / 有提示 / 失败 / 已取消). Each cell: 16px Signal icon + 24px JetBrains Mono count + 11–12px Warm Mist label. Not four floating cards, no icon-in-circle badges, no drop shadows.
- **Modals:** Centered on Obsidian Stage scrim at ~72% opacity, no blur. Panel 420–460px wide, Graphite Panel, radius 18px, 1px Hairline Strong, padding 20–24px. Header: 32px icon disc in Signal Amber or Signal Red tint + 16px Bone White title. Body 13px Warm Mist/Bone White; device facts (model, endpoint, version change) inside a Raised Graphite rounded-10 strip with mono values. Footer right-aligned: secondary `取消` on the left, then a single action — destructive modal uses a Signal Red outline/filled destructive button, warning modal uses Ember Copper primary. Never stack two filled primary buttons.
- **Inline Notices:** Signal Amber tinted rounded-10 bar with 1px amber hairline, 16px alert glyph and 12px text; optional second line hint in Warm Mist/Bone. Used for Termux warning inside the options panel and for Clean install preflight reasons above the device table.
- **Empty States:** A composed inline SVG line illustration (device outline + radar arcs) in Dim Ash/Hairline Strong + 14px Bone White line + 12px Warm Mist hint + one secondary action `手动连接设备`. Never just "No data".
- **Toasts:** Bottom-center Lifted Graphite pill, Hairline, 13px Bone White with a 6px copper or Signal status dot, spring slide-up. Used for copy/scan/completion feedback.
- **Loading:** Skeleton blocks in Raised Graphite with shimmer that match final layout dimensions; never circular spinners.

## 5. Layout Principles

- Canvas: fixed compact desktop window 920×620 logical px at 100% scaling. Structure: 32px native title bar → 56px in-app header → 44px stepper → flexible content area → 56px footer. Content padding 14–16px horizontal, 14px vertical, gaps 12px. Zero page scroll; only device tables scroll internally.
- Step 1 (升级文件): asymmetric two-zone split — fluid main panel (~56%) and narrower connection panel (~44%) with 14px gap. Left is the primary anchor (update file status + progress + actions); right holds device connection status + manual/setup actions. Never centered marketing hero, never equal thirds.
- Step 2 (选择设备): a compact three-cell status strip (升级文件状态 · 连接设备调试端口 · 版本比对) in one Hairline-divided panel; one options panel with the 5555 and Clean install rows plus amber Termux warning; then a device table panel with title `设备（2）`, `全选` and `重新扫描` ghost buttons at right. Footer: `手动连接设备` on the left, primary `下一步 · 升级` on the right.
- Step 3 (升级与验证) progress: one upgrade panel with `正在升级 2 台设备…` + large mono percentage, 6px copper progress bar, Warm Mist hint `请保持 LinkHub 和电脑的网络连接。`; below it a compact device table with per-device status. Footer: primary `升级中` disabled in Lifted Graphite with a breathing dot.
- Results: a results panel with header `升级结果`, subtitle, and the single four-cell summary strip; below it the device result table (Status column shows `✓ 升级成功，已打开 App`, warnings in amber, failures in red with inline reason). Footer: primary `关闭` on the right with check glyph.
- Footer is a full-width strip on Obsidian Stage separated by a top Hairline, 56px tall, 24px horizontal padding; primary CTA always bottom right; secondary/contextual action bottom left when present. Long titles and notes wrap to at most two lines; endpoints and versions never wrap.
- Interactive targets at least 36px (primary 42px). Use CSS Grid/Flex; nothing overlaps; no absolutely stacked text over graphics.

## 6. Motion & Interaction

- Springs for interactive feedback: stiffness 100, damping 20 (about 320ms settle). Hover transitions 160ms ease-out. Active-step ring and active-progress breathing loop 2s infinite. Panels enter with 8px rise + fade; table rows cascade 40ms. Toasts rise 20px. Modal enters with 8px rise + fade 180ms and scrim fade.
- Animate only transform, opacity and color. No parallax, custom cursors or scroll-jacking.
- State changes are explicit: hovering a device row reveals a subtle raised treatment; selecting it adds Copper Tint + copper left bar; failing a step turns its hairline Signal Red and shows an inline reason; pausing turns the progress fill Signal Amber and shows a paused chip; disabled primary actions dim without disappearing; protocol errors show an amber inline notice, never a silent reset.
- Every clickable control has hover, pressed, focus-visible and disabled states. The language dropdown opens a Raised Graphite popup with a Hairline Strong border, 11-language list and copper check on the current language.

## 7. Anti-Patterns (Banned)

- No emojis anywhere in UI copy or icons — use inline SVG line icons only (stroke 1.6–1.8px, rounded caps).
- No blue primary buttons, no light gray/white panels, no gradient text or buttons, no outer glows, no glassmorphism blobs or lens flares. The light theme and theme toggle are permanently removed.
- No pure black (#000000) or pure white (#FFFFFF) surfaces or text.
- No Inter, Roboto, generic serif (Times, Georgia) or text shadows.
- No three or four equal floating cards in a row, no centered marketing hero, no oversized decorative numbers, no invented system metrics ("99.99% uptime", fake speeds).
- No all-caps paragraphs — uppercase only for short mono labels.
- No filler or AI-cliché copy ("Seamless", "Elevate", "Next-Gen", "Lorem ipsum").
- No real brand logos or trademark artwork; device names (A3, E3-DBB1) are plain text labels with a small copper dot.
- Never show real API keys, tokens or serial numbers; endpoints use documentation ranges (`192.0.2.x`).
- No full-grid table borders or zebra stripes.
- No circular loading spinners, no light native controls, no stock MessageBox look.
- No LinkHub App Manager references; that project has been removed from the repository.
- No theme switch, no settings gear, no navigation rail, no sidebar — this is a single four-stage workflow.

Implementation note for Stitch rendering: load Google Fonts `Figtree`, `Noto Sans SC` and `JetBrains Mono`. Production WinForms replaces Noto Sans SC with Windows DengXian (等线) for Chinese and bundles Figtree + JetBrains Mono under SIL OFL. Icons are inline SVG line glyphs.
