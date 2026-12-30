export type Event = { id: number; title: string; category: string; venue: string; city: string; startsAt: string; description: string; fromCents: number };
export type Seat = { label: string; priceCents: number; status: 'AVAILABLE' | 'HELD' | 'SOLD' };
export type Hold = { id: string; eventId: number; seats: string[]; totalCents: number; expiresAt: string };
export type Order = { id: string; eventId: number; seats: string[]; totalCents: number; createdAt: string };
export type Summary = { eventId: number; title: string; capacity: number; sold: number; revenueCents: number };

export class ApiError extends Error {
  constructor(public status: number, message: string) { super(message); }
}
export async function api<T>(path: string, init: RequestInit = {}): Promise<T> {
  const response = await fetch(`/api${path}`, { ...init, cache: 'no-store', headers: { 'Content-Type': 'application/json', ...init.headers } });
  if (!response.ok) {
    const body = await response.json().catch(() => null);
    throw new ApiError(response.status, body?.message || `Request failed (${response.status}).`);
  }
  if (response.status === 204) return undefined as T;
  return response.json();
}
export const money = (cents: number) => new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD', maximumFractionDigits: 2 }).format(cents / 100);
export const eventDate = (date: string) => new Intl.DateTimeFormat('en-US', { weekday: 'short', month: 'short', day: 'numeric', hour: 'numeric', minute: '2-digit', timeZone: 'America/Los_Angeles' }).format(new Date(date));
