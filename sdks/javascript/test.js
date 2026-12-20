import assertModule from 'assert';
import fs from 'fs';
import { AlphaNumber, Xary, XaryError, xary20 } from './index.js';

const assert = assertModule.strict;
const { readFileSync } = fs;
const codecs = { xary20 };
const file = readFileSync(new URL('../../conformance/test-vectors.tsv', import.meta.url), 'utf8');
for (const line of file.split(/\r?\n/).filter((l) => l && !l.startsWith('#'))) {
  const raw = line.split('\t');
  if (raw[0] === '@define') {
    const [, name, digits, run] = raw;
    codecs[name] = new Xary(new AlphaNumber(digits),
      { runs: run === '-' ? null : new AlphaNumber(run) });
    continue;
  }
  const [name, input, canonical, list] = raw.map((f) => (f === '-' ? '' : f));
  if (canonical === '!') {
    assert.throws(() => codecs[name].decode(input), XaryError, line);
    continue;
  }
  const path = list ? list.split(',').map(Number) : [];
  assert.deepEqual(codecs[name].decode(input), path, line);
  assert.equal(codecs[name].encode(path), canonical, line);
}

const dec = codecs.dec;
const reason = (fn) => { try { fn(); } catch (e) { return e.reason; } return 'accepted'; };
assert.deepEqual(xary20.read('ab/c(ba)'), { path: [0, 1], end: 2 });
assert.deepEqual(xary20.read('ab/c(ba)', 3).path, [2, 20]);
assert.equal(reason(() => xary20.read('ab/3', 3)), 'BadRun');
assert.equal(reason(() => xary20.decode('a99999999999')), 'Overflow');
assert.equal(new Xary(new AlphaNumber('01'), { open: '[', close: ']' }).encode([1, 2]), '1[10]');
assert.equal(new AlphaNumber('0123456789abcdef').parse('FF'), 255);
assert.equal(reason(() => new AlphaNumber('0')), 'BadAlphabet');
assert.equal(reason(() => new Xary(new AlphaNumber('01'), { runs: new AlphaNumber('1x') })), 'BadAlphabet');
assert.deepEqual(['(100)', '(99)', '05', '0'].sort(dec.compare), ['0', '05', '(99)', '(100)']);
assert.equal(xary20.isAncestorOrSelf('a2', 'a3'), true);
assert.equal(xary20.isAncestorOrSelf('a3', 'a2'), false);
assert.equal(dec.parent('12(34)'), '12');
assert.equal(xary20.child('a', 0), 'a2');
assert.equal(xary20.child('a2', 1), 'a2b');
assert.equal(xary20.depth('a4b'), 5);
assert.equal(xary20.commonAncestor('a3b', 'a2c'), 'a2');
console.log('All passed');
