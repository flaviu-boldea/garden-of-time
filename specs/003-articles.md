# GOT-003: Articles

Status: draft

## Intent
The site owner publishes blog-style articles (Romanian text and photos) without a CMS and
without cloning the repository. She submits the content as a GitHub issue, a Copilot agent
turns it into static pages in a pull request, and she approves the merge to publish.

## Acceptance criteria

### Pages
1. **GOT-003.1** [draft] Each article is a static page at `/articole/<slug>/` (file `articole/<slug>/index.html` under `wwwroot`), with `<html lang="ro">`.
2. **GOT-003.2** [draft] The slug is lowercase ASCII derived from the title (diacritics removed, words separated by `-`) and is unique across articles.
3. **GOT-003.3** [draft] An article page shows the title, publication date in Romanian format, the body text and its photos, and uses the site header, footer and design system.
4. **GOT-003.4** [draft] An article may contain several photos (for example four) shown as a gallery; the first photo is the cover.
5. **GOT-003.5** [draft] Every photo has non-empty alt text and may have a caption.
6. **GOT-003.6** [draft] An article may list sources ("Surse") as links; the section is omitted when there are none.
7. **GOT-003.7** [draft] An article may optionally belong to a series (name and number, for example "Rețeta de natură, 1 din 8"); articles without a series render normally.

### Index, feed and metadata
8. **GOT-003.8** [draft] `articole/index.html` lists every article, newest first, with title, date, summary, cover image and a link to the article.
9. **GOT-003.9** [draft] `articole/articles.json` is the single list of articles (slug, title, date, summary, cover); the index, the RSS feed and the sitemap are consistent with it.
10. **GOT-003.10** [draft] `articole/rss.xml` is a valid RSS 2.0 feed with one item per article.
11. **GOT-003.11** [draft] Each article page has title, description and Open Graph tags (title, description, cover image) for sharing.

### Images
12. **GOT-003.12** [draft] Photos are stored next to the article as WebP, at most 1600 px wide.

### Indexing while the site is under construction
13. **GOT-003.13** [draft] Every page except `construction.html` is served with `noindex` (global header in `staticwebapp.config.json`), including articles and the articles index.
14. **GOT-003.14** [draft] `sitemap.xml` and `robots.txt` exist but list no pages and are not linked until launch; the RSS feed is generated but not linked from any page.
15. **GOT-003.15** [draft] A launch checklist documents the steps to enable indexing: remove `noindex`, fill the sitemap (existing pages plus all articles), publish `robots.txt`, link the RSS feed.

### Publishing workflow
16. **GOT-003.16** [draft] The repository has an issue form (`.github/ISSUE_TEMPLATE/articol-nou.yml`) with fields: title, summary, text, publication date, photos (drag and drop) with alt text, optional sources, optional series. It applies the label `articol`.
17. **GOT-003.17** [draft] A GitHub Actions workflow assigns Copilot to an issue when the label `articol` is added.
18. **GOT-003.18** [draft] The agent opens a pull request that adds the article folder and updates `articles.json`, the index and the RSS feed; it does not change other pages.
19. **GOT-003.19** [draft] Each pull request gets a preview environment so the owner can review the article before merging.
20. **GOT-003.20** [draft] Merging to `main` publishes the article through the existing Azure Static Web Apps workflow; `main` requires the owner's approval.
21. **GOT-003.21** [draft] A test fails when an article folder is missing from `articles.json`, or when an entry is missing from the index page or the RSS feed.

## Notes
- No CMS and no build step: the agent generates plain HTML from one article template.
- The owner needs a GitHub account with write access. Assigning Copilot costs premium requests on a paid Copilot plan.
- GOT-003.17 is unverified: assigning Copilot from Actions is expected to need a token (PAT) of a user with a Copilot licence, not `GITHUB_TOKEN`. Verify before implementing; fallback is the maintainer assigning Copilot manually.
- Languages: Romanian only for now.
- First article (acceptance sample): "Rețeta de natură, Dimensiunea 1 din 8: Liniștea" (LinkedIn post, four photos, source: Frontiers in Psychology study on the eight perceived sensory dimensions of green spaces).
- Out of scope: social posts (GOT-004), comments, search, tags, multiple languages.
- Open questions: image resizing by the agent or by an Action; whether the agent may lightly edit the owner's text (typos only, by default).
