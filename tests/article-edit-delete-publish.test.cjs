const { test } = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');

const workflow = fs.readFileSync(path.join(__dirname, '../.github/workflows/publish-article.yml'), 'utf8');
const script = workflow.split('          script: |\n')[1].split('\n')
  .map(line => line.startsWith('            ') ? line.slice(12) : line).join('\n');
const publish = new (Object.getPrototypeOf(async function () {}).constructor)('github', 'context', 'core', script);
const root = 'src/GardenOfTime.Web/wwwroot/articole/';
const slug = 'primul';
const social = `content/social/${slug}.md`;
const article = (name, title, date = '2026-01-01') => `  <article>\n    <time datetime="${date}"></time><h2><a href="/articole/${name}/">${title}</a></h2><p>Rezumat</p>\n  </article>\n`;
const item = (name, title, date = '2026-01-01') => `  <item>\n    <link>https://gradinatimpului.ro/articole/${name}/</link><title>${title}</title><description>Rezumat</description><pubDate>${date}T00:00:00Z</pubDate>\n  </item>\n`;

async function run(options = {}) {
  const operation = options.operation || 'edit';
  const deleting = operation === 'delete';
  const date = options.newDate || '2026-01-01';
  const oldList = [{ slug, title: 'Vechi', date: '2026-01-01', summary: 'Rezumat', cover: null }, { slug: 'altul', title: 'Altul' }];
  const newEntry = { slug, title: 'Nou', date, summary: 'Rezumat', cover: null };
  const otherEntry = options.otherJson ? { slug: 'altul', title: 'Schimbat' } : oldList[1];
  const newList = deleting ? [otherEntry] : options.reorder ? [otherEntry, newEntry] : [newEntry, otherEntry];
  const before = {
    [root + 'articles.json']: JSON.stringify(oldList),
    [root + 'index.html']: article(slug, 'Vechi') + article('altul', 'Altul'),
    [root + 'rss.xml']: item(slug, 'Vechi') + item('altul', 'Altul')
  };
  const after = {
    [root + 'articles.json']: JSON.stringify(newList),
    [root + 'index.html']: options.reorder ? article('altul', 'Altul') + article(slug, 'Nou', date) :
      (deleting ? '' : article(slug, options.badTargetIndex ? 'Greșit' : 'Nou', date)) + article('altul', options.otherIndex ? 'Schimbat' : 'Altul'),
    [root + 'rss.xml']: options.reorder ? item('altul', 'Altul') + item(slug, 'Nou', date) :
      (deleting ? '' : item(slug, options.badTargetRss ? 'Greșit' : 'Nou', date)) + item('altul', options.otherRss ? 'Schimbat' : 'Altul'),
    [`${root}${slug}/index.html`]: options.pageHtml ?? `<time datetime="${options.pageDate || date}">Data</time>`
  };
  const directory = [
    { type: 'file', name: 'index.html', path: `${root}${slug}/index.html` },
    { type: 'file', name: '01.webp', path: `${root}${slug}/01.webp` }
  ];
  let files = ['articles.json', 'index.html', 'rss.xml'].map(name => ({ filename: root + name, status: 'modified' }));
  files.push({ filename: `${root}${slug}/index.html`, status: deleting ? 'removed' : 'modified' });
  if (deleting) files.push({ filename: `${root}${slug}/01.webp`, status: 'removed' }, { filename: social, status: 'removed' });
  if (options.files) files = options.files(files);
  const label = deleting ? 'articol-stergere' : 'articol-modificare';
  const body = `### URL-ul articolului sau slug\n\n${options.target || slug}\n\n### Noua dată a publicării (opțional)\n\n${options.requestedDate || '_No response_'}\n\n### Confirmare\n\n${options.confirmation ?? '- [x] Confirm că articolul indicat trebuie șters din site.'}\n`;
  const issue = {
    body: options.issueBody || body, state: 'open', author_association: options.trusted === false ? 'NONE' : 'OWNER',
    labels: (options.labels || [label]).map(name => ({ name })), assignees: [{ login: 'Copilot' }]
  };
  const pr = {
    number: 7, body: options.prBody || 'Fixes #2', node_id: 'node', draft: true,
    head: { ref: 'copilot/example', sha: 'head', repo: { full_name: 'owner/repo' } },
    base: { ref: 'main', sha: 'base' }, changed_files: files.length + (options.truncated ? 1 : 0),
    mergeable: options.conflict ? false : true, mergeable_state: options.conflict ? 'dirty' : 'draft'
  };
  let merged = 0, ready = 0, failed = 0;
  const errors = [], comments = [];
  const events = [
    { event: 'copilot_work_started', performed_via_github_app: { slug: 'copilot-swe-agent' } },
    { event: 'committed', sha: 'head' },
    { event: 'copilot_work_finished', performed_via_github_app: { slug: 'copilot-swe-agent' } }
  ];
  const github = {
    rest: {
      pulls: {
        list: async () => [pr], listFiles: async () => files, get: async () => ({ data: pr }),
        merge: async () => { merged++; return { data: { merged: true } }; }
      },
      issues: {
        get: async () => ({ data: issue }), listEventsForTimeline: async () => events,
        listComments: async () => comments, createComment: async ({ body }) => { comments.push({ body }); }
      },
      repos: {
        getBranch: async () => ({ data: { protected: !!options.protected, commit: { sha: options.baseChanged ? 'other' : 'base' } } }),
        getBranchProtection: async () => ({ data: {
          enforce_admins: { enabled: !!options.enforced },
          required_pull_request_reviews: options.bypass ? { bypass_pull_request_allowances: { users: [{}], teams: [], apps: [] } } : null
        } }),
        getContent: async ({ path, ref }) => {
          const contents = ref === 'base' ? before : after;
          if (path === root + slug) {
            if (ref === 'base' || !deleting || options.folderRemains) return { data: directory };
          } else if (path === social && (ref === 'base' || options.socialRemains)) {
            return { data: { type: 'file' } };
          } else if (Object.hasOwn(contents, path)) {
            return { data: { type: 'file', encoding: 'base64', content: Buffer.from(contents[path]).toString('base64') } };
          }
          const error = new Error('Not found'); error.status = 404; throw error;
        }
      }
    },
    paginate: async (method, options_) => typeof method === 'string' ? (options.rules || []) : method(options_),
    graphql: async () => { ready++; pr.draft = false; pr.mergeable_state = options.afterReadyBlocked ? 'blocked' : 'clean'; }
  };
  await publish(github, { repo: { owner: 'owner', repo: 'repo' } }, {
    info: () => {}, error: message => errors.push(message), setFailed: () => { failed++; }
  });
  return { merged, ready, errors, comments, failed };
}

test('publishes a scoped edit or confirmed complete deletion', async () => {
  for (const options of [
    {}, { target: 'https://gradinatimpului.ro/articole/primul/?source=x#part' },
    { operation: 'delete' }, { protected: true, enforced: true },
    { newDate: '2025-01-01', requestedDate: '2025-01-01', reorder: true }
  ]) {
    const result = await run(options);
    assert.equal(result.merged, 1, result.errors.join('\n'));
    assert.equal(result.ready, 1);
  }
});

test('blocks unconfirmed or ambiguous requests and reports them', async () => {
  for (const options of [
    { operation: 'delete', confirmation: '- [ ] Confirm că articolul indicat trebuie șters din site.' },
    { operation: 'delete', confirmation: '- [x] Confirm că articolul indicat trebuie șters din site.\n- [ ] Altceva' },
    { target: 'primul\naltul' },
    { target: 'https://other.example/articole/primul/' },
    { labels: ['articol-modificare', 'articol-stergere'] },
    { prBody: 'Fixes #2 and closes #2' },
    { target: 'inexistent' },
    { issueBody: '### URL-ul articolului sau slug\nprimul\n### URL-ul articolului sau slug\naltul\n' }
  ]) {
    const result = await run(options);
    assert.equal(result.merged, 0, JSON.stringify(options));
    assert.equal(result.ready, 0);
    assert.ok(result.errors.length && result.failed && result.comments.length, JSON.stringify(options));
  }
});

test('blocks changes to other entries and incomplete deletes', async () => {
  for (const options of [
    { otherJson: true }, { otherIndex: true }, { otherRss: true }, { badTargetIndex: true }, { badTargetRss: true },
    { newDate: '2025-01-01' }, { newDate: '2025-01-01', requestedDate: '2024-01-01' },
    { requestedDate: 'schimbă data' }, { reorder: true },
    { files: files => [...files, { filename: root + 'altul/index.html', status: 'modified' }] },
    { files: files => [...files, { filename: root + 'primul/new.webp', status: 'added', previous_filename: root + 'altul/old.webp' }] },
    { operation: 'delete', folderRemains: true }, { operation: 'delete', socialRemains: true },
    { operation: 'delete', files: files => files.filter(file => file.filename !== social) },
    { truncated: true }
  ]) {
    const result = await run(options);
    assert.equal(result.merged, 0, JSON.stringify(options));
    assert.equal(result.ready, 0);
    assert.ok(result.errors.length);
  }
});

test('does not bypass conflicts, branch protection, rulesets or changing base', async () => {
  for (const options of [{ conflict: true }, { protected: true }, { protected: true, enforced: true, bypass: true }, { rules: [{ type: 'required_status_checks' }] }, { baseChanged: true }]) {
    const result = await run(options);
    assert.equal(result.merged, 0, JSON.stringify(options));
    assert.equal(result.ready, 0);
    assert.ok(result.errors.length);
  }
  const blocked = await run({ afterReadyBlocked: true });
  assert.equal(blocked.ready, 1);
  assert.equal(blocked.merged, 0);
  assert.ok(blocked.errors.length);
  assert.equal((await run({ trusted: false })).merged, 0);
});

test('requires one unambiguous article page date matching the metadata', async () => {
  for (const options of [
    { pageDate: '2024-01-01' },
    { newDate: '2025-01-01', requestedDate: '2025-01-01', pageDate: '2026-01-01' },
    { pageHtml: '<time>Data</time>' },
    { pageHtml: '<time datetime="2026-01-01" datetime="2024-01-01">Data</time>' },
    { pageHtml: '<time datetime="2026-01-01">Data</time><time datetime="2024-01-01">Data</time>' }
  ]) {
    const result = await run(options);
    assert.equal(result.merged, 0, JSON.stringify(options));
    assert.equal(result.ready, 0);
    assert.ok(result.errors.length && result.comments.length);
  }
});
