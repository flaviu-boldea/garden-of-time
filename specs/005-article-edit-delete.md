# GOT-005: Editing and deleting articles

Status: draft

## Intent
The site owner corrects, updates or removes an already published article without cloning the
repository, using GitHub issues and a Copilot pull request. Eligible edits and deletions merge
automatically and are published without a preview or separate approval; checks restrict changes
to the requested article and stop unsafe or ambiguous requests for manual attention.

## Acceptance criteria

### Requests
1. **GOT-005.1** [draft] The repository has an issue form for editing an article (`.github/ISSUE_TEMPLATE/articol-modificare.yml`) with fields: article (slug or URL), required desired changes, optional replacement text, optional new photos, optional photo descriptions and an optional dedicated `Noua dată a publicării (opțional)` field accepting `YYYY-MM-DD`. It applies the label `articol-modificare`.
2. **GOT-005.2** [draft] The repository has an issue form for deleting an article (`.github/ISSUE_TEMPLATE/articol-stergere.yml`) with fields: article (slug or URL), optional reason, and a required confirmation checkbox. It applies the label `articol-stergere`.
3. **GOT-005.3** [draft] Adding either label assigns Copilot to the issue with the same rules as GOT-003.17 and GOT-003.22: only issues opened by the repository owner or a collaborator are handled (manual check).
4. **GOT-005.4** [draft] The agent resolves the requested article against `articole/articles.json`; if the slug or URL identifies no article, it comments on the issue and opens no pull request (manual check).

### Editing
5. **GOT-005.5** [draft] An edit keeps the existing slug and URL even when the title changes; it never allocates a new slug or renames the article folder.
6. **GOT-005.6** [draft] An edit changes only that article's folder and the entry for that article in `articles.json`, the index and the RSS feed; the other articles, pages, workflows and configuration files are not changed.
7. **GOT-005.7** [draft] Replacing or removing a photo deletes the obsolete old file from the article folder, and every photo that remains has non-empty alt text and no orphaned staging file.
8. **GOT-005.8** [draft] The publication date does not change unless a new date is entered in the dedicated `Noua dată a publicării (opțional)` field in `YYYY-MM-DD` format.

### Deleting
9. **GOT-005.9** [draft] A delete removes the article folder (page and photos) and its entry in `articles.json`, the index and the RSS feed.
10. **GOT-005.10** [draft] A delete also removes `content/social/<slug>.md`, if it exists.
11. **GOT-005.11** [draft] After a delete the old URL `/articole/<slug>/` returns 404.
12. **GOT-005.12** A test fails when any page or the RSS feed links to an article URL whose slug is not in `articles.json`.

### Review and publishing
13. **GOT-005.13** [draft] A completed Copilot PR linked to one trusted owner or collaborator edit or confirmed delete issue is checked for the requested operation and article, allowed file scope and consistent article data, then merged automatically to `main` and published by the existing Azure workflow without preview or separate approval; ambiguous, out-of-scope, conflicting or otherwise blocked requests are not merged and are reported for manual attention, and branch protection is not bypassed (manual check).
14. **GOT-005.14** [draft] An edit that changes the title updates the title consistently in the article page, `articles.json`, the article index and the RSS feed while preserving the existing slug and URL.
15. **GOT-005.15** [draft] An edit leaves GOT-004 social drafts unchanged; a delete removes `content/social/<slug>.md` when it exists as required by GOT-005.10.

## Notes
- Depends on GOT-003 (articles, publishing workflow, collaborator-only assignment, image handling) and reuses its issue-form, assignment and WebP workflows.
- GOT-003.21 and GOT-005.12 fail when article folders, `articles.json`, the index or the RSS feed disagree, so a half-done edit or delete is caught.
- Not implemented before GOT-003.16 to GOT-003.23 are complete.
- Title changes do not rewrite social drafts; deleting an article removes its corresponding social draft if present.
