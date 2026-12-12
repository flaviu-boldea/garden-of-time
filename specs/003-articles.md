# GOT-003: Articles

Status: draft

## Intent
The site owner publishes blog-style articles (Romanian text and photos) without a CMS and
without cloning the repository. She submits the content as a GitHub issue, a Copilot agent
turns it into static pages in a pull request, which is merged automatically to publish.

## Acceptance criteria

### Pages
1. **GOT-003.1** Each article is a static page at `/articole/<slug>/` (file `articole/<slug>/index.html` under `wwwroot`), with `<html lang="ro">`.
2. **GOT-003.2** For a newly published article, the slug is lowercase ASCII derived from the title (diacritics removed, words separated by `-`) and is unique across articles; on a collision the agent appends `-2`, `-3`, and so on. The slug is assigned once at creation and remains the stable article identifier after title or publication-date changes; it is never recalculated from an edited title.
3. **GOT-003.3** An article page shows the title, publication date in Romanian format, the body text and its photos, and uses the site header, footer and design system.
4. **GOT-003.4** An article may have no photos or several photos shown as a gallery; the first photo is the cover.
5. **GOT-003.5** Every photo has non-empty alt text and may have a caption.
6. **GOT-003.6** [draft] An article may list sources ("Surse") as links; the section is omitted when there are none.
7. **GOT-003.7** [draft] An article may optionally belong to a series (name and number, for example "Rețeta de natură, 1 din 8"); articles without a series render normally.

### Index, feed and metadata
8. **GOT-003.8** `articole/index.html` lists every article, newest first, with title, date, summary, optional cover image and a link to the article.
9. **GOT-003.9** `articole/articles.json` is the single list of articles (slug, title, date, summary, cover or null); the index and the RSS feed are consistent with it.
10. **GOT-003.10** `articole/rss.xml` is a valid RSS 2.0 feed with one item per article.
11. **GOT-003.11** Each article page has title, description and Open Graph tags (title, description, and cover image when present) for sharing; the cover image URL is absolute, on the production domain.

### Images
12. **GOT-003.12** [draft] Photos are stored next to the article as WebP, at most 1600 px wide (see GOT-003.23).

### Indexing while the site is under construction
13. **GOT-003.13** Every URL except `construction.html` is served with `X-Robots-Tag: noindex, nofollow`, including article pages (directory URLs), the articles index, images and the RSS feed. The header is set in `globalHeaders` of `staticwebapp.config.json`, and a `construction.html` route clears it.
14. **GOT-003.14** Until launch there is no `sitemap.xml` and no `robots.txt` (a `Disallow` would stop crawlers from seeing `noindex`); the RSS feed is generated but not linked from any page.
15. **GOT-003.15** [draft] A launch checklist documents the steps to enable indexing: remove the global `noindex` header, create `sitemap.xml` (existing pages plus all articles from `articles.json`), add `robots.txt` pointing to it, link the RSS feed.

### Publishing workflow
16. **GOT-003.16** The repository has an issue form (`.github/ISSUE_TEMPLATE/articol-nou.yml`) with fields: summary, text, publication date, optional photos (drag and drop), optional sources and optional series. Descriptions may be added beside photos; Copilot supplies alt text. The article title is the issue title, prefilled with "Articol: " (the prefix is not part of the title). It applies the label `articol`.
17. **GOT-003.17** [draft] A GitHub Actions workflow assigns Copilot to an issue when the label `articol` is added (manual check).
18. **GOT-003.18** [draft] The agent opens a pull request that adds the article folder and updates `articles.json`, the index and the RSS feed; it does not change other pages, workflows or configuration files.
19. **GOT-003.19** [draft] Article-only pull requests do not require preview deployment or the code test workflow.
20. **GOT-003.20** [draft] A completed Copilot PR for a trusted article issue, limited to a new article and its index, list and feed entries, is merged automatically to `main`; the existing Azure workflow then publishes it. Repository branch rules still apply.
21. **GOT-003.21** A test fails when an article folder is missing from `articles.json`, or when an entry is missing from the index page or the RSS feed.
22. **GOT-003.22** [draft] The assignment workflow runs only when the issue author is the repository owner or a collaborator (checked with the author association); issues from anyone else are ignored.
23. **GOT-003.23** [draft] The assignment workflow converts issue photos to WebP and resizes them to at most 1600 px wide, so the owner can upload full-size photos.
24. **GOT-003.24** The main navigation of every site page (except the `index.html` landing page) has an "Articole" link to the articles index; on the articles index it is the current page.

## Notes
- No CMS and no build step: the agent generates plain HTML from one article template.
- The assignment workflow stages issue-attached photos on a branch because the agent cannot download the redirected attachments; the article PR removes the staging folder.
- The owner needs a GitHub account with write access. Assigning Copilot costs premium requests on a paid Copilot plan.
- GOT-003.17 is unverified: assigning Copilot from Actions is expected to need a token (PAT) of a user with a Copilot licence, not `GITHUB_TOKEN`. Verify before implementing; fallback is the maintainer assigning Copilot manually.
- Languages: Romanian only for now.
- First article (acceptance sample): "Rețeta de natură, Dimensiunea 1 din 8: Liniștea" (LinkedIn post, four photos, source: Frontiers in Psychology study on the eight perceived sensory dimensions of green spaces).
- Article publishing uses a scheduled workflow on the default branch and does not require approving workflows on the Copilot PR. It does not bypass branch protection.
- Out of scope: social posts (GOT-004), comments, search, tags, multiple languages.
- Open questions: whether the agent may lightly edit the owner's text (typos only, by default).
