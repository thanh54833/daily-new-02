---
name: daily-new web
description: PCB / engineering-drawing design system (solder-mask green, silkscreen, ENIG gold, one lit orange net), cloned from impeccable gallery 42d9852f2e6eb2d2.
colors:
  mask: "#14432c"
  mask-deep: "#0d3020"
  mask-hi: "#1b5238"
  trace: "#2e7550"
  trace-lake: "#4f9a70"
  silk: "#eef3ec"
  silk-2: "#b7cfbf"
  gold: "#d9ab4c"
  gold-hi: "#ecc36b"
  net: "#ff6b3d"
  net-text: "#ff9467"
  paper: "#e3eae1"
  ink: "#0f2c1e"
  ink-2: "#3d5a4a"
typography:
  display:
    fontFamily: "Sofia Sans Extra Condensed, Arial Narrow, sans-serif"
    fontSize: "clamp(3.1rem, 5.3vw, 5.6rem)"
    fontWeight: 800
    lineHeight: 0.88
  body:
    fontFamily: "Sofia Sans Semi Condensed, Helvetica Neue, sans-serif"
    fontSize: "1.0625rem"
    fontWeight: 400
    lineHeight: 1.55
  label:
    fontFamily: "Martian Mono, ui-monospace, monospace"
    fontSize: "0.75rem"
    fontWeight: 500
    letterSpacing: "0.08em"
rounded:
  sm: "3px"
  pill: "999px"
spacing:
  gutter: "clamp(1rem, 3vw, 2.5rem)"
components:
  button-pad:
    backgroundColor: "{colors.gold}"
    textColor: "{colors.ink}"
    rounded: "{rounded.sm}"
    padding: ".72rem 1rem"
  button-pad-hover:
    backgroundColor: "{colors.gold-hi}"
  button-line:
    backgroundColor: "transparent"
    textColor: "{colors.silk}"
    rounded: "{rounded.sm}"
---

# Design System: daily-new web

## Overview
A printed-circuit-board / engineering-drawing world. Dark solder-mask green canvas, silkscreen text, gold pads as the single action color, and one lit orange "net" reserved for the thing being traced (emphasis, errors, deltas). Sections alternate with a light "printed drawing" paper variant (`.print`). Frames are 1.5px silkscreen rules; inner dividers 1px `trace`. Zone-marker rulers and a title block (sheet / rev / net cells) frame the page like a schematic.

## Colors
Mask greens are surfaces (`mask` page, `mask-deep` panels/code, `mask-hi` hover/pour). `silk` is primary text, `silk-2` secondary. `gold` / `gold-hi` = actions and focus ring. `net` / `net-text` = the one highlighted signal; never decorative. `paper` + `ink` / `ink-2` only inside `.print` sections.

## Typography
Display: Sofia Sans Extra Condensed 800, uppercase, line-height .88. Body: Sofia Sans Semi Condensed. Labels/data: Martian Mono at font-stretch 80%, uppercase, letter-spacing .06–.08em, tabular numbers. Fonts self-hosted in `apps/web/public/fonts`.

## Layout
Max width 1560px, fluid gutter. Hero = 1.62fr board / 1fr title block with a 1.5px frame. Collapses to one column at 1100px; zone markers hide at 760px.

## Shapes
Square, technical: 3px radius on buttons, 2px on code blocks, pill only for segmented controls.

## Components
Header strip (sticky, blurred mask-deep), `.btn-pad` / `.btn-line`, `.seg` segmented control, `.panel` code panel with `.panel-h` header, title block (`.tb-row`, `.tb-cell`, `.tb-meta`), `.probe` status line. All defined in `apps/web/src/index.css`.

## Do's and Don'ts
- Do use gold for the one primary action per view; orange only for the lit signal.
- Do keep mono labels uppercase and condensed; headings uppercase condensed.
- Don't add shadows, gradients (other than the dot grid), or rounded cards.
- Don't introduce new colors or fonts outside the tokens above.
