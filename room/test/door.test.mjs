import test from 'node:test';
import assert from 'node:assert/strict';
import { DOOR, doorkeeper, household } from '../src/door.js';

function knock(times, visitor, book = null, day = '2027-01-02') {
  let last = { open: null, book };
  for (let i = 0; i < times; i++) last = doorkeeper(last.book, day, typeof visitor === 'function' ? visitor(i) : visitor);
  return last;
}

test('one address may open a number of rooms, then not today any more', () => {
  assert.equal(knock(DOOR.perVisitor, 'a').open, true);
  const full = knock(DOOR.perVisitor + 1, 'a');
  assert.equal(full.open, false);
  assert.equal(doorkeeper(full.book, '2027-01-02', 'b').open, true);
  assert.equal(doorkeeper(full.book, '2027-01-03', 'a').open, true);
});

test('all together may open a number of rooms, whoever asks', () => {
  const full = knock(DOOR.perDay, (i) => `v${i}`);
  assert.equal(full.open, true);
  assert.equal(doorkeeper(full.book, '2027-01-02', 'someone new').open, false);
});

test('the book of yesterday is thrown away', () => assert.deepEqual(Object.keys(doorkeeper(knock(3, 'a').book, '2027-01-03', 'b').book.visitors), ['b']));

test('a home has billions of IPv6 addresses, but counts as one visitor', () => {
  const home = household('2001:db8:1:2:aaaa:bbbb:cccc:dddd');
  assert.equal(household('2001:db8:1:2::7'), home);
  assert.notEqual(household('2001:db8:1:3::7'), home);
  assert.equal(household('2001:db8::1:2:3:4'), household('2001:db8:0:0:9:9:9:9'));
  assert.equal(household('2001:db8::5:1:2:3:4'), household('2001:db8:0:5::1'));
  assert.equal(household('203.0.113.7'), '203.0.113.7');
  assert.equal(household(null), 'unknown');
});
