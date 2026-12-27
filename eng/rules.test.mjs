// Checks the input rules of the ASP.NET Core package with the cases that C# and Angular use too. Run: node --test eng/rules.test.mjs
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import * as rules from '../src/Subhu.UI.AspNetCore/wwwroot/subhu-rules.js';

const cases = JSON.parse(readFileSync(new URL('./rule-cases.json', import.meta.url), 'utf8'));

for (const item of cases.parse) {
  test(`parse '${item.text}' in ${item.culture}`, () => {
    const { value, error } = rules.parseNumber(item.text, item, cases.formats[item.culture]);
    assert.equal(error, item.error ?? null);
    assert.equal(value, item.value ?? null);
  });
}

for (const item of cases.format) {
  test(`format ${item.value} in ${item.culture}`, () =>
    assert.equal(rules.formatNumber(item.value, item, cases.formats[item.culture]), item.text));
}

for (const item of cases.step) {
  test(`step ${item.up ? 'up' : 'down'} from ${item.value}`, () =>
    assert.equal(rules.compareNumbers(rules.stepNumber(item.value, item.up, item), item.result), 0));
}

for (const item of cases.mask) {
  test(`mask ${item.mask} with '${item.text}'`, () => {
    const { text, isComplete } = rules.applyMask(rules.parseMask(item.mask, cases.formats['en-US']), item.text);
    assert.equal(text, item.result);
    assert.equal(isComplete, item.complete);
  });
}

for (const item of cases.filter) {
  test(`filter '${item.item}' by '${item.query}'`, () =>
    assert.equal(rules.isMatch(item.item, item.query, item.mode.toLowerCase()), item.match));
}
