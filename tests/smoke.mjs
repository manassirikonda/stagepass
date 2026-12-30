import assert from 'node:assert/strict';
const base = process.env.API_URL || 'http://localhost:8080';
async function request(path, method = 'GET', body) {
  return fetch(base + path, { method, headers: { 'Content-Type': 'application/json' }, body: body === undefined ? undefined : JSON.stringify(body) });
}
const events = await (await request('/api/events')).json();
assert.ok(events.length > 0);
const eventId = events[0].id;
const seats = await (await request(`/api/events/${eventId}/seats`)).json();
const [first, second] = seats.filter(s => s.status === 'AVAILABLE');
assert.ok(first && second, 'Two available seats required');
const hold = label => request('/api/holds', 'POST', { eventId, seats: [label] });
const attempts = await Promise.all([hold(first.label), hold(first.label)]);
assert.deepEqual(attempts.map(r => r.status).sort(), [201, 409]);
const winner = await attempts.find(r => r.status === 201).json();
const orders = await Promise.all([request(`/api/holds/${winner.id}/checkout`, 'POST'), request(`/api/holds/${winner.id}/checkout`, 'POST')]);
assert.deepEqual(orders.map(r => r.status), [200, 200]);
const [a,b] = await Promise.all(orders.map(r => r.json()));
assert.equal(a.id,b.id);
assert.equal(a.totalCents,first.priceCents);
const other = await (await hold(second.label)).json();
assert.equal((await request(`/api/holds/${other.id}`, 'DELETE')).status,204);
const updated = await (await request(`/api/events/${eventId}/seats`)).json();
assert.equal(updated.find(s=>s.label===first.label).status,'SOLD');
assert.equal(updated.find(s=>s.label===second.label).status,'AVAILABLE');
assert.equal((await request('/api/holds','POST',{eventId,seats:[second.label,second.label]})).status,400);
console.log('API smoke checks passed: concurrent holds, idempotent checkout, price, release, validation.');
