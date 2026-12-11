# GOT-005: Editing and deleting articles

Status: draft

## Intent
The site owner corrects, updates or removes an already published article without cloning the
repository, using the same flow as for publishing: a GitHub issue, a Copilot agent that opens a
pull request, a preview, and her approval to merge.

## Acceptance criteria

### Requests
1. **GOT-005.1** [draft] The repository has an issue form for editing an article (`.github/ISSUE_TEMPLATE/articol-modificare.yml`) with fields: article (slug or URL), what to change, new text, new or replacement photos with alt text. It applies the label `articol-modificare`.
2. **GOT-005.2** [draft] The repository has an issue form for deleting an article (`.github/ISSUE_TEMPLATE/articol-stergere.yml`) with fields: article (slug or URL), optional reason, and a required confirmation checkbox. It applies the label `articol-stergere`.
3. **GOT-005.3** [draft] Adding either label assigns Copilot to the issue with the same rules as GOT-003.17 and GOT-003.22: only issues opened by the repository owner or a collaborator are handled (manual check).
4. **GOT-005.4** [draft] When the article named in the issue does not exist in `articles.json`, the agent comments on the issue and opens no pull request (manual check).

### Editing
5. **GOT-005.5** [draft] An edit keeps the slug and the URL of the article, even when the title changes.
6. **GOT-005.6** [draft] An edit changes only that article's folder and the entries for that article in `articles.json`, the index and the RSS feed; the other articles, pages, workflows and configuration files are not changed.
7. **GOT-005.7** [draft] Replacing or removing a photo deletes the old file from the article folder, and every photo that remains has non-empty alt text.
8. **GOT-005.8** [draft] The publication date does not change unless the issue asks for it.

### Deleting
9. **GOT-005.9** [draft] A delete removes the article folder (page and photos) and its entries in `articles.json`, the index and the RSS feed.
10. **GOT-005.10** [draft] A delete also removes `content/social/<slug>.md`, if it exists.
11. **GOT-005.11** [draft] After a delete the old URL `/articole/<slug>/` returns 404.
12. **GOT-005.12** [draft] A test fails when any page or the RSS feed links to an article URL whose slug is not in `articles.json`.

### Review and publishing
13. **GOT-005.13** [draft] Each edit and delete goes through a pull request with a preview, the owner's "Approve and run workflows" click and her approval, exactly as in GOT-003.19 and GOT-003.20 (manual check).

## Notes
- Depends on GOT-003 (articles, publishing workflow, collaborator-only assignment, image handling) and reuses its issue-form, assignment and WebP workflows.
- GOT-003.21 already fails when the article folder, `articles.json`, the index or the RSS feed disagree, so a half-done edit or delete is caught.
- Not implemented before GOT-003.16 to GOT-003.23 are done. When GOT-003 part B is merged, consider moving the publishing-workflow criteria (GOT-003.16 to GOT-003.23) into a separate spec together with these; do not renumber existing IDs.
- Open questions: whether an edited article shows an "Actualizat la" date; whether the old URL of a deleted article should redirect to the articles index instead of returning 404; whether an edit should also refresh the social drafts (GOT-004) or leave them as they are.
