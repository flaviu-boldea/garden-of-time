# Brochure design system (wwwroot/styles.css)

This file is the source of truth for the site's look. Every page must follow it.
If a page or component is not covered here, build it from the existing patterns below
(never from defaults), and add the new pattern to this file once the user approves it.

## Section types (reuse these, don't invent new ones)
- `.intro.section` — 2-col grid, copy + framed photo (`.intro-photo` + `.photo-note`); decorative `✳`. Alternate copy/photo order for variety (e.g. pentru-cine has photo left).
- `.experiences.section` — card grid; `.experience-grid` (3 cards, optional `card-large` first) or `.experience-grid.four-cols` (4 equal cards); cards: `.card-number`, h3, p over shaded photo. Optional `.experience-tags` chips below.
- `.testimonials.section` — `.testimonial-grid` of `<blockquote class="testimonial">` (p + cite).
- `.visit` (tarife), `.location` (cum-ajungi map), `.reservation` (CTA + `.reservation-links`), `.path-section` (dark split, aleea teaser).
- Articles list (articole) — see "Articles page" below.

## Section header pattern
```
<div class="section-index">NN <span>—</span> NAME</div>
<p class="eyebrow">...</p>          <!-- optional, see below -->
<h2>Line one<br><em>italic accent.</em></h2>
```
- section-index goes INSIDE `.intro-copy` / `.section-top` div — never absolute-positioned (user rejected left-margin placement).
- `.intro-copy .section-index` margin-bottom: 40px.
- Renumber ALL sections (NN) after inserting/removing a section.
- The eyebrow is optional. Use it only when it adds meaning beyond the section-index. Never stack two labels that say roughly the same thing.
- Every page title (h1) and section title (h2) uses the italic accent: a second line or phrase in `<em>`, in the lighter accent green. This is the site's signature; no page may skip it.

## Articles page
Header: same pattern as other pages, with the italic accent, e.g. `Articole <em>din grădină.</em>`; one faint `✳` in empty space near the title. Generous space (at least 64px) between the intro text and the first article.

Each article in the list:
- 2 columns: thumbnail left, text block right.
- Text block order: date (eyebrow style) → title (h2/h3) → excerpt → "Citește articolul →" link.
- The TOP of the text block (the date) aligns with the TOP of the thumbnail. The date never floats above the title column on its own.
- Thin divider line between articles.
- Thumbnails: same aspect ratio for all (e.g. 4:3), `object-fit: cover`, `loading="lazy"`, subtle thin border echoing the `.intro-photo` frame.
- Use a photo from the article itself. Never reuse the homepage hero photo as a thumbnail.
- Mobile (≤680px): thumbnail stacks above the text block.

## Typography & color
- Headings: the display serif, in heading green. Accent `<em>`: italic, lighter accent green.
- Body text: muted green, the same color, size and line height on every page. Never pure black.
- Secondary text (smaller/lighter paragraphs) must still meet WCAG AA contrast (4.5:1 against the background).
- Reading line length: 50–65 characters (`max-width: 60ch` or similar on text columns).
- Romanian diacritics (ă, â, î, ș, ț) must render correctly everywhere; use comma-below ș/ț, not cedilla ş/ţ.

## Links & CTAs
- Headings that are links (e.g. article titles): NO permanent underline; keep heading color. On hover only: thin underline with offset, so it never touches ș/ț:
  ```css
  text-decoration: none;
  /* :hover */
  text-decoration: underline;
  text-decoration-thickness: 1px;
  text-underline-offset: 0.25em;
  ```
- Text links / CTAs: small bold sans-serif + arrow (the "Vezi ce poți trăi aici" style). Same style on every page.
- Arrows: `→` for links inside the site; `↗` ONLY for links that leave the site (Google Maps, Instagram, booking platforms).
- The main CTA of a section must be clearly visible: near the text it follows, with enough space around it, not pushed to the bottom edge of the screen.

## Decorative elements
- `✳` motifs sit in empty space only: never overlapping photo frames, text, captions, or the fixed Chat button.
- At most two per screen; they must look placed on purpose.

## Photos & captions
- Crop to the subject (flowers, people, the garden); avoid cut-off objects at the edges.
- `.photo-note` caption either aligns exactly with the photo edge or breaks out clearly (≥ 24px). Never off by a few pixels. Text keeps padding from every edge.
- Alt texts must describe the actual photo; captions short, warm Romanian.

## Shared header & footer
- The header and footer are duplicated in every page; when changing either, update ALL pages and list which files were changed.
- Only the active menu item differs between pages; everything else in the header and footer must be identical.

## Navigation
- Menu items and the "Planifică o vizită" button never wrap onto two lines (`white-space: nowrap`). If space runs out, reduce gaps between items or switch to the mobile menu earlier.
- Active page: underline on the current item, same on every page.

## Fixed Chat button
- Must not cover content or decorations; leave enough page padding at the bottom/right so nothing important sits behind it.

## Spacing (user-approved tight rhythm)
- `.section` padding: 88px 12%; `.intro.section`: 48px vert, min-height 520px
- `.experiences`: 64px top / 88px bottom; `.testimonials` bottom: 88px; `.visit`: 88px
- Mobile (≤680px): `.section` 64px; experiences 56/64
- Keep min-height ≤ padding+content or padding won't take effect (min-height clamps).

## Conventions
- Every grid card image: `loading="lazy"`.
- 4-card sections: `.four-cols` CSS exists (4 → 2 → 1 cols responsive).

## Before saying a change is done
1. Check the page at desktop width AND at 375px (phone).
2. Compare it side by side with the Grădina page: same fonts, colors, link style, header pattern.
3. Check diacritics in headings and links.
4. Renumber section indexes if sections changed.
5. If a new pattern was created, add it to this file.
