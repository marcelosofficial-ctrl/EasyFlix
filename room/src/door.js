// How many rooms may be opened on one day: by one address, and by everyone together.
export const DOOR = { perVisitor: 20, perDay: 1000 };

/** Looks at the book of today. Visitors are only fingerprints that change every day, and the book of yesterday is thrown away. */
export function doorkeeper(book, today, visitor) {
  const page = book?.day === today ? book : { day: today, total: 0, visitors: {} };
  const mine = page.visitors[visitor] ?? 0;
  if (mine >= DOOR.perVisitor || page.total >= DOOR.perDay) return { open: false, book: page };
  return { open: true, book: { day: today, total: page.total + 1, visitors: { ...page.visitors, [visitor]: mine + 1 } } };
}

/** One home, one visitor: with IPv6 every home has billions of addresses, and the first half of them is the same. */
export function household(address) {
  if (!address?.includes(':')) return address ?? 'unknown';
  const [front, back] = address.split('::').map((part) => part.split(':').filter(Boolean));
  const groups = back ? [...front, ...Array(Math.max(0, 8 - front.length - back.length)).fill('0'), ...back] : front;
  return groups.slice(0, 4).join(':');
}
