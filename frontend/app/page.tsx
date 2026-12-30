'use client';

import { useEffect, useState } from 'react';
import { api, eventDate, money, type Event } from '../lib/api';
import BookingPanel from '../components/BookingPanel';
import SalesSummary from '../components/SalesSummary';

export default function Home() {
  const [events, setEvents] = useState<Event[]>([]);
  const [selected, setSelected] = useState<Event | null>(null);
  const [query, setQuery] = useState('');
  const [category, setCategory] = useState('All');
  const [view, setView] = useState<'events' | 'summary'>('events');
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(true);
  const [refresh, setRefresh] = useState(0);
  useEffect(() => {
    const controller = new AbortController();
    api<Event[]>('/events', { signal: controller.signal }).then(data => {
      setEvents(data); setError('');
    }).catch(e => { if (!controller.signal.aborted) setError(e.message); })
      .finally(() => { if (!controller.signal.aborted) setLoading(false); });
    return () => controller.abort();
  }, [refresh]);
  const filtered = events.filter(e => (category === 'All' || e.category === category) && `${e.title} ${e.city} ${e.venue}`.toLowerCase().includes(query.trim().toLowerCase()));
  function navigate(next: 'events' | 'summary') { setSelected(null); setView(next); }
  return <>
    <a className="skip" href="#main">Skip to content</a>
    <header className="topbar"><div className="shell header-inner">
      <a className="brand" href="/" aria-label="StagePass home"><span className="brand-mark">S</span>stagepass<span className="brand-dot">.</span></a>
      <nav aria-label="Main navigation"><button aria-current={view === 'events' ? 'page' : undefined} onClick={() => navigate('events')}>Explore</button><button aria-current={view === 'summary' ? 'page' : undefined} onClick={() => navigate('summary')}>Sales overview</button></nav>
      <span className="demo-tag">DEMO</span>
    </div></header>
    <main id="main" className="shell">
      {view === 'summary' ? <SalesSummary /> : selected ? <BookingPanel key={selected.id} event={selected} onBack={() => setSelected(null)} /> : <>
        <section className="hero">
          <div className="hero-copy">
            <p className="eyebrow">SOUTHERN CALIFORNIA / LIVE EVENTS</p>
            <h1>Make a night of it.</h1>
            <p>Discover music, comedy, sports and the arts. Find your next show and choose the seats that suit you.</p>
            <a className="hero-link" href="#events">Explore upcoming events <span aria-hidden="true">↓</span></a>
          </div>
          <div className="hero-art" aria-hidden="true"><span className="ticket-caption">STAGEPASS / LIVE</span><span>GOOD<br/>NIGHTS<br/>AHEAD.</span><span className="ticket-caption">SOUTHERN CALIFORNIA</span></div>
        </section>
        <section className="section" id="events"><div className="section-heading"><h2>Upcoming events</h2><span className="muted" aria-live="polite">{filtered.length} {filtered.length === 1 ? 'event' : 'events'}</span></div>
          <div className="filters"><label className="search-label">Search events<input type="search" placeholder="Artist, event or city" value={query} onChange={e => setQuery(e.target.value)} /></label><label>Category<select value={category} onChange={e => setCategory(e.target.value)}>{['All', ...new Set(events.map(e => e.category))].map(c => <option key={c}>{c}</option>)}</select></label></div>
          {loading && <p role="status">Loading events…</p>}
          {error && <div role="alert" className="notice error">{error} <button className="link" onClick={() => {setLoading(true);setRefresh(n => n+1);}}>Retry</button></div>}
          {!loading && !error && filtered.length === 0 && <p>No matching events. Try a different search.</p>}
          <div className="events-grid">{filtered.map(e => <article className="event-card" key={e.id}>
            <div className={`event-art art-${e.category.toLowerCase()}`} aria-hidden="true"><span>{e.category}</span><b>{e.title}</b><i /></div>
            <div className="event-body"><p className="date">{eventDate(e.startsAt)} PT</p><h3>{e.title}</h3><p className="muted">{e.venue} · {e.city}</p><p className="event-description">{e.description}</p><div className="event-footer"><span>From <strong>{money(e.fromCents)}</strong></span><button className="primary" onClick={() => setSelected(e)}>Find seats <span aria-hidden="true">→</span></button></div></div>
          </article>)}</div>
        </section>
      </>}
    </main>
    <footer className="shell footer"><span>StagePass / Independent portfolio demo</span><span>Fictional events. No real payments.</span></footer>
  </>;
}
