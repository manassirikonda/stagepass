'use client';

import { useEffect, useState } from 'react';
import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr';
import { api, ApiError, eventDate, money, type Event, type Seat, type Hold, type Order } from '../lib/api';

export default function BookingPanel({ event, onBack }: { event: Event; onBack: () => void }) {
  const [seats, setSeats] = useState<Seat[]>([]);
  const [selected, setSelected] = useState<string[]>([]);
  const [hold, setHold] = useState<Hold | null>(null);
  const [order, setOrder] = useState<Order | null>(null);
  const [busy, setBusy] = useState(false);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [now, setNow] = useState(Date.now());
  const [refresh, setRefresh] = useState(0);
  useEffect(() => {
    const controller = new AbortController();
    async function load() {
      try {
        const data = await api<Seat[]>(`/events/${event.id}/seats`, { signal: controller.signal });
        if (controller.signal.aborted) return;
        setSeats(data);
        setSelected(previous => previous.filter(label => data.some(s => s.label === label && s.status === 'AVAILABLE')));
      } catch (e) { if (!controller.signal.aborted) setError((e as Error).message); }
      finally { if (!controller.signal.aborted) setLoading(false); }
    }
    void load();
    const timer = setInterval(load, 10000);
    return () => { controller.abort(); clearInterval(timer); };
  }, [event.id, refresh]);
  useEffect(() => {
    const connection = new HubConnectionBuilder()
      .withUrl(`http://${window.location.hostname}:8080/hubs/inventory`)
      .withAutomaticReconnect().configureLogging(LogLevel.Error).build();
    connection.on('InventoryChanged', (id: number) => {
      if (id === event.id) setRefresh(n => n + 1);
    });
    void connection.start().catch(() => { /* Polling remains active. */ });
    return () => { void connection.stop().catch(() => {}); };
  }, [event.id]);
  useEffect(() => { if (!hold) return; const timer = setInterval(() => setNow(Date.now()), 1000); return () => clearInterval(timer); }, [hold]);
  const remaining = hold ? Math.max(0, Math.ceil((Date.parse(hold.expiresAt) - now) / 1000)) : 0;
  const total = seats.filter(s => selected.includes(s.label)).reduce((sum, s) => sum + s.priceCents, 0);
  function toggle(label: string) { setSelected(prev => prev.includes(label) ? prev.filter(s => s !== label) : prev.length < 6 ? [...prev, label] : prev); }
  async function reserve() {
    setBusy(true); setError('');
    try { const result = await api<Hold>('/holds', { method: 'POST', body: JSON.stringify({ eventId: event.id, seats: selected }) }); setHold(result); setNow(Date.now()); }
    catch (e) { setError((e as Error).message); setRefresh(n => n + 1); }
    finally { setBusy(false); }
  }
  async function checkout() {
    if (!hold) return;
    setBusy(true); setError('');
    try { setOrder(await api<Order>(`/holds/${hold.id}/checkout`, { method: 'POST' })); }
    catch (e) { setError((e as Error).message); if (e instanceof ApiError && e.status === 409) setRefresh(n => n + 1); }
    finally { setBusy(false); }
  }
  async function release() {
    if (!hold) return;
    setBusy(true); setError('');
    try { await api<void>(`/holds/${hold.id}`, { method: 'DELETE' }); setHold(null); setSelected([]); setRefresh(n => n + 1); }
    catch (e) { setError((e as Error).message); }
    finally { setBusy(false); }
  }
  return <section className="section booking">
    <button className="link" disabled={busy} onClick={onBack}>← All events</button>
    <p className="eyebrow">{event.category} / {eventDate(event.startsAt)} PT</p><h1>{event.title}</h1><p className="muted">{event.venue} · {event.city}</p><p>{event.description}</p>
    {error && <p className="notice error" role="alert">{error}</p>}
    {order ? <div className="panel confirmation" role="status"><p className="eyebrow">BOOKING CONFIRMED</p><h2>You're on the list.</h2><p>Seats {order.seats.join(', ')} · {money(order.totalCents)}</p><p className="muted">Order reference</p><code className="reference">{order.id}</code><p>No payment was collected. This is a demo.</p><button className="primary" onClick={onBack}>Browse more events</button></div> : <div className="booking-grid">
      <div className="panel"><div className="section-heading"><h2>Choose your seats</h2><button className="link" disabled={busy} onClick={() => setRefresh(n => n + 1)}>Refresh</button></div><p className="muted">Up to six seats per order. Availability updates live, with a 10-second refresh fallback.</p>
        <div className="stage">STAGE</div>
        {loading ? <p role="status">Loading seats…</p> : <div className="seat-map" aria-label="Available seats">{seats.map(seat => <button key={seat.label} className={`seat ${hold?.seats.includes(seat.label) || selected.includes(seat.label) ? 'chosen' : seat.status.toLowerCase()}`} aria-pressed={Boolean(hold?.seats.includes(seat.label) || selected.includes(seat.label))} aria-label={`Seat ${seat.label}, ${money(seat.priceCents)}, ${seat.status.toLowerCase()}`} disabled={busy || !!hold || seat.status !== 'AVAILABLE'} onClick={() => toggle(seat.label)}>{seat.label}</button>)}</div>}
        <div className="legend"><span><i className="available"/> Available</span><span><i className="chosen"/> Selected</span><span><i className="held"/> Held</span><span><i className="sold"/> Sold</span></div>
      </div>
      <aside className="panel order-panel"><h2>{hold ? 'Reservation' : 'Your selection'}</h2>{hold ? <><p className="countdown" role="timer" aria-label="Reservation time remaining">{Math.floor(remaining/60)}:{String(remaining%60).padStart(2,'0')}</p><p>{remaining ? 'Seats are held while you check out.' : 'Reservation expired. Release it to select seats again.'}</p></> : <p className="muted">Select your seats on the map.</p>}
        <div className="selection">{(hold?.seats ?? selected).length ? (hold?.seats ?? selected).map(label => <div key={label}><span>Seat {label}</span><strong>{money(seats.find(s => s.label === label)?.priceCents ?? 0)}</strong></div>) : <span className="muted">No seats selected</span>}</div>
        <div className="total"><span>Total</span><strong>{money(hold?.totalCents ?? total)}</strong></div><p className="muted small">Demo only. No fees or card details.</p>
        {hold ? <><button className="primary full" disabled={busy} onClick={checkout}>{busy ? 'Working…' : remaining ? 'Confirm demo booking' : 'Check booking status'}</button><button className="secondary full" disabled={busy} onClick={release}>Release seats</button></> : <button className="primary full" disabled={busy || selected.length === 0} onClick={reserve}>{busy ? 'Reserving…' : 'Reserve seats'}</button>}
      </aside>
    </div>}
  </section>;
}
