const { test } = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');

const templates = path.join(__dirname, '../.github/ISSUE_TEMPLATE');
const workflow = fs.readFileSync(
  path.join(__dirname, '../.github/workflows/assign-articol.yml'),
  'utf8'
);
const edit = fs.readFileSync(path.join(templates, 'articol-modificare.yml'), 'utf8');
const deletion = fs.readFileSync(path.join(templates, 'articol-stergere.yml'), 'utf8');
const testsWorkflow = fs.readFileSync(path.join(templates, '../workflows/tests.yml'), 'utf8');
const azureWorkflow = fs.readFileSync(
  path.join(templates, '../workflows/azure-static-web-apps-wonderful-moss-0448b2d10.yml'),
  'utf8'
);

test('edit and delete forms expose distinct automation labels and a required target', () => {
  assert.match(edit, /labels:\s*\["articol-modificare"\]/);
  assert.match(deletion, /labels:\s*\["articol-stergere"\]/);
  for (const form of [edit, deletion]) {
    assert.match(form, /label: URL-ul articolului sau slug[\s\S]*?required: true/);
  }
});

test('edit requests allow optional content and photo descriptions with accessible alt text', () => {
  assert.match(edit, /label: Modificările dorite[\s\S]*?required: true/);
  assert.match(edit, /label: Text nou sau înlocuitor \(opțional\)[\s\S]*?required: false/);
  assert.match(edit, /label: Fotografii noi \(opțional\)[\s\S]*?required: false/);
  assert.match(edit, /label: Descrieri ale fotografiilor \(opțional\)[\s\S]*?required: false/);
  assert.match(edit, /label: Noua dată a publicării \(opțional\)[\s\S]*?placeholder: YYYY-MM-DD[\s\S]*?required: false/);
  assert.match(edit, /text alternativ potrivit și accesibil/);
});

test('delete requests include an optional reason and mandatory confirmation', () => {
  assert.match(deletion, /label: Motiv \(opțional\)[\s\S]*?required: false/);
  assert.match(deletion, /type: checkboxes[\s\S]*?required: true/);
});

test('only trusted authors are assigned, and missing targets are reported without assignment', () => {
  assert.match(workflow, /github\.event\.label\.name == 'articol-modificare'/);
  assert.match(workflow, /github\.event\.label\.name == 'articol-stergere'/);
  assert.match(workflow, /github\.event\.issue\.author_association == 'OWNER'/);
  assert.match(workflow, /github\.event\.issue\.author_association == 'COLLABORATOR'/);
  assert.match(workflow, /URL-ul articolului sau slug/);
  assert.match(workflow, /src\/GardenOfTime\.Web\/wwwroot\/articole/);
  assert.ok(workflow.includes('gradinatimpului\\.ro/articole'));
  assert.match(workflow, /articles\.json/);
  assert.match(workflow, /matches != 1/);
  assert.match(workflow, /len\(target_fields\) != 1/);
  assert.match(workflow, /Noua dată a publicării \(opțional\)/);
  assert.match(workflow, /if not exists:[\s\S]*?article_exists=/);
  assert.match(workflow, /steps\.target\.outputs\.article_exists == 'true'/);
  assert.match(workflow, /invalidă, inexistentă sau ambiguă/i);
  assert.match(workflow, /nu va fi creat un PR/i);
});

test('social drafts are included in delete work and excluded from article-only CI and preview builds', () => {
  assert.match(workflow, /content\/social\/<slug>\.md draft if present/);
  assert.match(testsWorkflow, /content\/social\/\*\*/);
  assert.match(azureWorkflow, /content\/social\/\*\*/);
});
