import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { placeAt, cleanText, readMessage } from '../src/rules.js';

const vectors = JSON.parse(readFileSync(new URL('../vectors.json', import.meta.url), 'utf8'));
const read = (message) => readMessage(JSON.stringify(message));
const film = { key: 'movie:tmdb:1', title: 'Night Ferry', year: 2026, season: null, episode: null, name: null, length: 5400 };

for (const v of vectors.places)
  test(`place: ${v.name}`, () => assert.equal(placeAt({ playing: v.playing, place: v.place, at: v.at }, v.now, v.length), v.expected));

test('names lose control characters, direction tricks and extra spaces, and are cut', () => {
  assert.equal(cleanText('  Sleepy\u0000\n  Otter\u202E ', 24), 'Sleepy Otter');
  assert.equal(cleanText('x'.repeat(50), 24), 'x'.repeat(24));
  assert.equal(cleanText('ゆき', 24), 'ゆき');
  assert.equal(cleanText('\u200B\u2066', 24), '');
  assert.equal(cleanText(7, 24), '');
});

test('an emoji at the cut is not torn apart', () => assert.equal(cleanText('ab😀', 3), 'ab😀'));

test('good messages pass, with only the known fields', () => {
  assert.deepEqual(read({ t: 'play', place: 12.5, secret: 1 }), { t: 'play', place: 12.5 });
  assert.deepEqual(read({ t: 'time', sent: 5 }), { t: 'time', sent: 5 });
  assert.deepEqual(read({ t: 'film', film: { ...film, path: 'D:\\Films\\a.mkv' } }), { t: 'film', film });
});

for (const [name, message] of Object.entries({
  'no kind': {},
  'unknown kind': { t: 'format' },
  'a kind from the prototype': { t: 'constructor' },
  'place as text': { t: 'pause', place: '12' },
  'place below zero': { t: 'jump', place: -1 },
  'place without end': { t: 'jump', place: 1e9 },
  'no place': { t: 'jump' },
  'film without a title': { t: 'film', film: { ...film, title: '\n' } },
  'film with a path as key': { t: 'film', film: { ...film, key: 'D:\\Films\\a.mkv' } },
  'film with a negative length': { t: 'film', film: { ...film, length: -3 } },
  'right for nobody': { t: 'right', person: 5, on: true },
  'switch that is not a switch': { t: 'everyone', on: 'yes' },
  'mascot that is a link': { t: 'profile', name: 'Kai', picture: 'https://example.com/a.png' },
}))
  test(`refused: ${name}`, () => assert.equal(read(message), null));

test('refused: not JSON, a list, nothing, too long', () => {
  for (const text of ['{', '[]', 'null', '"play"', '', undefined, JSON.stringify({ t: 'time', sent: 1, x: 'y'.repeat(5000) })])
    assert.equal(readMessage(text), null);
});
