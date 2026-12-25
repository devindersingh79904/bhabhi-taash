# Bhabhi Taash Design System: Emerald Felt & Brushed Gold

Source: Stitch project `1059993572687175109`, design system `assets/7273311299508062083`. Screens: [docs/ui-spec.md](docs/ui-spec.md).

## Colours
| Token | Hex | Use |
|:--|:--|:--|
| `neutral` | `#072416` | Page background, panels (at reduced opacity over felt) |
| `secondary` | `#0D4A2E` | Table felt |
| `primary` | `#F5C443` | Main action, selection, active turn, table ring |
| `brand` | `#C9A227` | Muted gold: outlines and icons only, never text on felt |
| `tertiary` | `#FFFDF8` | Card face, primary text on dark |
| `onPrimary` | `#072416` | Text on gold |
| `danger` | `#F2A0A0` | Bhabhi row, conceding (text on a dark red panel) |

Suits: ♠ `#111827`, ♥ `#B91C1C`, ♦ `#B91C1C`, ♣ `#111827`. Four-colour deck: ♦ `#1D4ED8`, ♣ `#166534`.
Suits always show their symbol as well, so colour is never the only cue.

## Table themes
| Theme | Felt | Background | Pop-up |
|:--|:--|:--|:--|
| Classic | `#1F5A3A` | `#12301F` | `#173D28` |
| Green (default) | `#0D4A2E` | `#072416` | `#0B2F1E` |
| Midnight | `#1B2A4A` | `#0B1220` | `#16223A` |

The background and pop-up colour apply to every page, menu, pop-up and the privacy shield.

## Type
Poppins (Regular, SemiBold, Bold) everywhere: one family covers Latin and Devanagari, so all three languages match. SIL Open Font License.
Sizes (dp): title 28, heading 20, button 17, body 15, caption 13. Leave 35% spare width for translations.

## Shape and spacing
Spacing 4, 8, 12, 16, 24, 32. Radius: cards 8, panels 20, buttons and pills fully rounded.

## Components
- **Button:** primary (gold), secondary (dark with outline), danger. Height 52dp. States: normal, pressed (90% brightness), disabled (45% opacity).
- **Choice pills:** one selected in gold, the rest dark.
- **Toggle:** gold when on, grey when off.
- **Playing card:** rank and suit in the top-left corner, the only part visible in an overlapped hand. States: legal (raised 8dp), illegal (grey face), selected (raised 18dp with gold outline).
- **Seat:** drawn face in the avatar colour, name, card count, gold ring on turn, `SAFE #N` badge. A bot's mouth changes and a white speech bubble shows above it for 1.6 s.
- **Table:** felt lit in the middle, a wooden rim (`#6B3F22` on `#2B170C`) and a thin `brand` gold line inside it.
- **Card back:** dark red with a gold line and a gold spade, inside a white border.

## Motion
A played card takes 0.3 s and eases out; it shrinks from hand size to table size. Hand cards slide 180 ms to their new places. Pages and pop-ups fade in over 150 ms. A card let go too early returns in 160 ms. With "Reduce motion" none of these move.

## Accessibility
Text contrast at least 4.5:1, touch targets at least 48dp, everything interactive inside the safe area.

## Decisions
- All three themes are dark. A light theme was considered under BHABI-3 and left out: white cards need a dark table to stand out.
