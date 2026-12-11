# GOT-004: Social posts for articles

Status: draft

## Intent
For each published article, the owner gets ready-to-copy post drafts, in Romanian, tailored to
LinkedIn, Instagram and Facebook, pointing back to the full article on the website.

## Acceptance criteria
1. **GOT-004.1** [draft] For each article the agent writes `content/social/<slug>.md` (outside `wwwroot`) in the same pull request as the article.
2. **GOT-004.2** [draft] The draft file has one section per network: LinkedIn, Instagram and Facebook.
3. **GOT-004.3** [draft] Every section is in Romanian and contains the full URL of the article on the production domain (`https://<domain>/articole/<slug>/`); the URL works even while the page is `noindex`.
4. **GOT-004.4** [draft] The LinkedIn draft is a longer professional post with hashtags.
5. **GOT-004.5** [draft] The Instagram draft is a short caption with hashtags, and names which photos to use and in what order (the link goes in the bio or story, not the caption).
6. **GOT-004.6** [draft] The Facebook draft is a conversational post with the link.
7. **GOT-004.7** [draft] The drafts do not state facts that are not in the article (manual check).
8. **GOT-004.8** [draft] The draft file is not deployed as part of the website and is not listed in the sitemap or RSS feed.
9. **GOT-004.9** [draft] The article issue form has an optional field for network preferences or extra hashtags.

## Notes
- Depends on GOT-003 (articles and the publishing workflow).
- Drafts only: nothing is posted automatically. The owner copies and pastes each draft.
- Automatic posting would need each platform's API access and approval; out of scope.
- Image resizing and cropping for each network is out of scope.
- Open questions: owner's preferred tone and standard hashtags.
