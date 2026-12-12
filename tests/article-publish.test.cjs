const { test } = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');

const workflow = fs.readFileSync(path.join(__dirname, '../.github/workflows/publish-article.yml'), 'utf8');
const script = workflow.split('          script: |\n')[1].split('\n')
  .map(line => line.startsWith('            ') ? line.slice(12) : line).join('\n');
const AsyncFunction = Object.getPrototypeOf(async function () {}).constructor;
const publish = new AsyncFunction('github', 'context', 'core', script);
const root = 'src/GardenOfTime.Web/wwwroot/articole/';
const articleFiles = ['index.html', 'articles.json', 'rss.xml']
  .map(filename => ({ filename: root + filename, status: 'modified' }))
  .concat([{ filename: root + 'exemplu/index.html', status: 'added' }]);

async function run({ files = articleFiles, staged = false, finished = true, trusted = true, changeHead = false, truncated = false } = {}) {
  let merged = 0;
  let ready = 0;
  const errors = [];
  let pr = {
    number: 7, body: 'Fixes #2', node_id: 'node', draft: true,
    head: { ref: 'copilot/example', sha: 'abc', repo: { full_name: 'owner/repo' } },
    base: { ref: staged ? 'articol-2-photos' : 'main', sha: 'base' },
    changed_files: files.length + (truncated ? 1 : 0)
  };
  const pulls = {
    list: async () => [pr],
    update: async () => {
      pr = { ...pr, head: { ...pr.head, sha: changeHead ? 'changed' : 'abc' }, base: { ref: 'main', sha: 'base' } };
      return { data: pr };
    },
    listFiles: async () => files,
    get: async () => ({ data: pr }),
    merge: async () => { merged++; }
  };
  const events = [
    { event: 'copilot_work_started', performed_via_github_app: { slug: 'copilot-swe-agent' } },
    { event: 'committed', sha: 'abc' }
  ];
  if (finished) events.push({ event: 'copilot_work_finished', performed_via_github_app: { slug: 'copilot-swe-agent' } });
  const issues = {
    get: async () => ({ data: {
      state: 'open', author_association: trusted ? 'OWNER' : 'NONE',
      labels: [{ name: 'articol' }], assignees: [{ login: 'Copilot' }]
    } }),
    listEventsForTimeline: async () => events,
    listComments: async () => [],
    createComment: async () => {}
  };
  const github = {
    rest: { pulls, issues },
    paginate: async (method, options) => method(options),
    graphql: async () => { ready++; }
  };
  const core = { info: () => {}, error: message => errors.push(message), setFailed: () => {} };
  await publish(github, { repo: { owner: 'owner', repo: 'repo' } }, core);
  return { merged, ready, errors };
}

test('publishes a finished article, including one based on the photo branch', async () => {
  assert.equal((await run()).merged, 1);
  assert.equal((await run({ staged: true })).merged, 1);
});

test('does not publish an unfinished or untrusted request', async () => {
  assert.equal((await run({ finished: false })).merged, 0);
  assert.equal((await run({ trusted: false })).merged, 0);
});

test('does not publish changed, uninspectable or out-of-scope changes', async () => {
  for (const options of [
    { staged: true, changeHead: true },
    { truncated: true },
    { files: [...articleFiles, { filename: '.github/workflows/other.yml', status: 'modified' }] }
  ]) {
    const result = await run(options);
    assert.equal(result.merged, 0);
    assert.equal(result.ready, 0);
    assert.ok(result.errors.length);
  }
});
