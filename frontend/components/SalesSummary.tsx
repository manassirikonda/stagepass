'use client';
import { useEffect, useState } from 'react';
import { api, money, type Summary } from '../lib/api';
export default function SalesSummary() {
  const [rows, setRows] = useState<Summary[]>([]);
  const [error,setError] = useState('');
  const [loading,setLoading] = useState(true);
  useEffect(() => { const c = new AbortController(); api<Summary[]>('/summary',{signal:c.signal}).then(setRows).catch(e=>{if(!c.signal.aborted)setError(e.message);}).finally(()=>{if(!c.signal.aborted)setLoading(false);}); return ()=>c.abort(); },[]);
  return <section className="section"><p className="eyebrow">DEMO OPERATIONS</p><h1>Sales overview</h1><p className="muted">Aggregate data only. Refresh the page or reopen this view for current totals.</p>
    {error && <p role="alert" className="notice error">{error}</p>}{loading && <p role="status">Loading summary…</p>}
    {!loading && !error && <><div className="metrics"><div className="panel"><span>Tickets sold</span><strong>{rows.reduce((s,r)=>s+r.sold,0)}</strong></div><div className="panel"><span>Demo revenue</span><strong>{money(rows.reduce((s,r)=>s+r.revenueCents,0))}</strong></div><div className="panel"><span>Event capacity</span><strong>{rows.reduce((s,r)=>s+r.capacity,0)}</strong></div></div><div className="panel table-wrap"><table><thead><tr><th>Event</th><th>Sold / Capacity</th><th>Revenue</th></tr></thead><tbody>{rows.map(r=><tr key={r.eventId}><td>{r.title}</td><td>{r.sold} / {r.capacity}</td><td>{money(r.revenueCents)}</td></tr>)}</tbody></table></div></>}
  </section>;
}
