# Character Battle Card Design QA

- Source visual truth: user-provided conversation attachment (three compact dark-fantasy character cards, 562 x 92 px)
- Implementation screenshot: `Assets/Screenshots/CharacterUI_ReferenceLayout_PlayMode.png`
- Viewport: Unity Game View, 1280 x 720 px, density 1x
- Source pixels: 562 x 92; implementation pixels: 1280 x 720. Compared by normalized card proportions and focused bottom-party-card region because the source is a cropped component reference.
- State: live battle, player turn, three populated character cards
- Primary interactions checked: cards populated at runtime; two active-skill buttons visible; HP values rendered; selected/action-state infrastructure preserved
- Console errors checked: 0

## Full-view comparison evidence

The party cards remain centered along the lower combat HUD and do not overlap the support panel, control panel, guide bar, or battlefield. Boss and reaction UI regions remain unchanged.

## Focused region comparison evidence

The bottom-party-card region was compared against the source crop. Both use three adjacent wide cards with a full-height left portrait, compact level/name stack, thin red HP bar with centered value, and two framed skill icons below. The implementation preserves the project's existing dark frame sprites and available character/skill art.

## Required fidelity surfaces

- Fonts and typography: compact hierarchy matches the source; level metadata is smaller/muted, name is larger and warm ivory, HP value remains legible.
- Spacing and layout rhythm: card height reduced from 220 to 170, party panel height reduced, 10 px inter-card spacing, portrait/content split and skill spacing match the reference proportions.
- Colors and visual tokens: existing dark MU panel/frame sprites, muted gold text, and red HP treatment retained.
- Image quality and asset fidelity: existing project sprites are used without placeholder drawings; preserve-aspect behavior remains enabled.
- Copy and content: runtime character names, level/class, and numeric HP values remain data-driven.

## Findings

- No actionable P0/P1/P2 mismatch found in the requested character-card scope.
- P3: project character portraits are equipment-themed sprites rather than face portraits; retained intentionally because no matching face-portrait assets exist in the current UI asset set.

## Comparison history

- Pass 1: no blocking layout, overlap, typography, color, asset, or content issue found. No P0/P1/P2 correction loop required.

## Implementation checklist

- [x] Update character-card prefab layout.
- [x] Update HUD party-panel footprint without changing other UI.
- [x] Mirror layout in automatic prefab generator.
- [x] Verify in Play Mode at 1280 x 720.
- [x] Exit Play Mode and verify prefab/scene persistence.
- [x] Confirm zero Unity console errors.

final result: passed
