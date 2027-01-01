import { useState } from 'react';
import { Download, RefreshCw } from 'lucide-react';
import { Busy, ErrorBox, branchToday, dayLabel, localInput, money, useDebounced, useRemote } from '../operations/shared.jsx';
import { downloadStock } from '../stock/StockImport.jsx';
import ReportsNav from './ReportsNav.jsx';
import '../stock/stock.css';
import './reports.css';

export default function ReceivedPendingReport({ session }) {
  const branch = session.selectedBranch, today = branchToday(branch.timeZoneId);
  const initial = new URLSearchParams(window.location.hash.split('?')[1] || '');
  const [range, setRange] = useState(initial.has('from') || initial.has('to') ? 'dates' : 'all');
  const [from, setFrom] = useState(initial.get('from') || initial.get('to') || today);
  const [to, setTo] = useState(initial.get('to') || initial.get('from') || today);
  const [currency, setCurrency] = useState(initial.get('currency') || branch.currencyCode);
  const [status, setStatus] = useState('Received');
  const [applied, setApplied] = useState(() => ({ currency: initial.get('currency') || branch.currencyCode, status: 'Received', ...(initial.has('from') || initial.has('to') ? { from: initial.get('from') || initial.get('to'), to: initial.get('to') || initial.get('from') } : {}) }));
  const [search, setSearch] = useState(''), q = useDebounced(search);
  const [sort, setSort] = useState('date'), [descending, setDescending] = useState(true);
  const [page, setPage] = useState(1), [size, setSize] = useState(10), [format, setFormat] = useState('xlsx');
  const [refresh, setRefresh] = useState(0), [busy, setBusy] = useState(false), [error, setError] = useState(''), [notice, setNotice] = useState('');
  const owner = session.user.roles.includes('Owner');
  const params = new URLSearchParams({ ...applied, q, sort, descending, page, pageSize: size });
  const remote = useRemote(owner ? `/reports/received-pending?${params}` : '/products/units', refresh), data = remote.data;
  function apply(e) {
    e.preventDefault(); if (range === 'dates' && from > to) { setError('From date must be on or before To date.'); return; }
    setApplied({ currency, status, ...(range === 'dates' ? { from, to } : {}) }); setPage(1); setError(''); setNotice(''); setRefresh(x => x + 1);
  }
  function clear() {
    setRange('all'); setFrom(today); setTo(today); setCurrency(branch.currencyCode); setStatus('Received');
    setApplied({ currency: branch.currencyCode, status: 'Received' }); setSearch(''); setPage(1); setSort('date'); setDescending(true); setError(''); setNotice(''); setRefresh(x => x + 1);
    window.history.replaceState(null, '', '#/workspace/received-pending-report');
  }
  function header(label, key) { return <th scope="col" aria-sort={sort === key ? descending ? 'descending' : 'ascending' : 'none'}><button className="text-button" onClick={() => { setDescending(sort === key ? !descending : false); setSort(key); setPage(1); }}>{label}{sort === key ? descending ? ' ↓' : ' ↑' : ''}</button></th>; }
  async function exportRows() {
    setBusy(true); setError(''); setNotice('');
    try { const p = new URLSearchParams(params); p.delete('page'); p.delete('pageSize'); p.set('format', format); await downloadStock(`/reports/received-pending/export?${p}`); setNotice('Received pending payments exported for all matching pages.'); }
    catch (e) { setError(e.message); } finally { setBusy(false); }
  }
  return <div className="stock-workspace report-workspace"><ReportsNav current="received" scope={{ ...(applied.from ? { from: applied.from, to: applied.to } : {}), currency: applied.currency }}/>
    {!owner ? <section className="ops-panel"><p className="ops-empty">Only the branch owner can view and export received pending payments.</p></section> : <section className="ops-panel">
      <div className="stock-heading"><div><span className="section-kicker">REPORTS</span><h2>Received pending payments</h2></div><button className="text-button" disabled={remote.loading} onClick={() => { setError(''); setNotice(''); setRefresh(x => x + 1); }}><RefreshCw size={16}/>Refresh report</button></div>
      <p className="report-balance-note">Payments collected for invoices issued on an earlier local day. Same-day payments and applications of existing advances are excluded.</p>
      <form className="report-filters" onSubmit={apply}>
        <label className="ops-field">Collection dates<select value={range} onChange={e => setRange(e.target.value)}><option value="all">All history</option><option value="dates">Date range</option></select></label>
        {range === 'dates' && <><label className="ops-field">From date *<input type="date" required min="1900-01-01" max={today} value={from} onChange={e => setFrom(e.target.value)}/></label><label className="ops-field">To date *<input type="date" required min="1900-01-01" max={today} value={to} onChange={e => setTo(e.target.value)}/></label></>}
        <label className="ops-field">Payment currency<select value={currency} onChange={e => setCurrency(e.target.value)}>{[...new Set([branch.currencyCode, currency, ...(data?.currencies || [])])].map(c => <option key={c}>{c}</option>)}</select></label>
        <label className="ops-field">Receipt status<select value={status} onChange={e => setStatus(e.target.value)}><option value="Received">Received</option><option value="All">All including reversed</option><option value="Reversed">Reversed</option></select></label>
        <div className="report-filter-actions"><button className="button primary compact" disabled={remote.loading}>Filter</button><button type="button" className="button secondary compact" onClick={clear}>Clear</button></div>
      </form>
      <div className="stock-toolbar"><label className="ops-field">Search received payments<input type="search" maxLength={200} value={search} onChange={e => { setSearch(e.target.value); setPage(1); }} placeholder="Invoice, client, contact, receipt or reference"/></label>
        <label className="ops-field">Payments per page<select value={size} onChange={e => { setSize(Number(e.target.value)); setPage(1); }}>{[10,25,50,100].map(n => <option key={n}>{n}</option>)}</select></label>
        <label className="ops-field">Payment report export format<select value={format} onChange={e => setFormat(e.target.value)}><option value="xlsx">Excel (.xlsx)</option><option value="csv">CSV</option><option value="json">JSON report</option></select></label>
        <button className="button secondary compact" disabled={busy || remote.loading || !!remote.error || !data?.items} onClick={exportRows}><Download size={16}/>{busy ? 'Exporting…' : 'Export'}</button>
      </div><ErrorBox message={error || remote.error}/>{notice && <p role="status" className="ops-notice">{notice}</p>}
      {remote.loading ? <Busy/> : data?.items && <>
        <p className="report-scope">{data.from ? `${dayLabel(data.from, {year:'numeric'})} – ${dayLabel(data.to, {year:'numeric'})}` : 'All collection history'} · {data.currencyCode} · {data.timeZoneId}<small>Current receipt status at {localInput(data.generatedAtUtc, branch.timeZoneId).replace('T',' ')}. Totals include all matching pages.</small></p>
        <div className="ops-table-wrap" role="region" aria-label="Received pending payments table" tabIndex={0}><table className="ops-table received-report-table"><caption className="sr-only">Direct payments collected for earlier-day invoices, with original amounts and current receipt status.</caption>
          <thead><tr>{header('Date','date')}{header('Invoice ID','invoice')}{header('Client name','client')}{header('Contact number','contact')}{header('Amount','amount')}{header('Payment method','method')}<th scope="col">Status</th><th scope="col">Action</th></tr></thead>
          <tbody>{data.items.map(r => <tr key={r.id}><td>{dayLabel(r.date,{year:'numeric'})}<small>{localInput(r.receivedAtUtc,branch.timeZoneId).slice(11)}</small></td>
            <td><a className="text-button" href={`#/workspace/billing?invoice=${r.invoiceId}`}>{r.invoiceNumber}</a><small>Issued {dayLabel(r.invoiceDate,{year:'numeric'})}</small></td><td>{r.clientName}</td><td>{r.clientPhone}</td><td>{money(r.amount,data.currencyCode)}{r.status === 'Reversed' && <small>Current received: {money(0,data.currencyCode)}</small>}</td><td>{r.method}<small>{r.reference}</small></td>
            <td>{r.status}{r.status === 'Reversed' ? <small>{r.reversalReason}</small> : r.allocationReleased && <small>Allocation released to credit</small>}</td>
            <td><a className="text-button" href={`#/workspace/billing?payment=${r.paymentReceiptId}`}>{r.status === 'Reversed' ? 'View receipt' : 'Review / reverse receipt'}</a><small>{r.receiptNumber}</small></td></tr>)}</tbody>
          <tfoot><tr><th scope="row" colSpan={4}>Total · all matching payments</th><td>{money(data.totals.amount,data.currencyCode)}</td><td colSpan={3}>Current received: {money(data.totals.received,data.currencyCode)}<small>Reversed: {money(data.totals.reversed,data.currencyCode)}</small></td></tr></tfoot>
        </table></div>{!data.items.length && <p className="ops-empty">No matching received pending payments. Clear the filters or change the collection dates/status.</p>}
        <footer className="stock-toolbar"><span>{data.total} payments · Page {page} of {Math.max(1,Math.ceil(data.total/size))}</span><button className="button secondary compact" disabled={page <= 1} onClick={() => setPage(x => x - 1)}>Previous</button><button className="button secondary compact" disabled={page * size >= data.total} onClick={() => setPage(x => x + 1)}>Next</button></footer>
        <p className="report-balance-note">To correct a receipt, open Review / reverse receipt in Billing. Reversing the whole receipt reopens its active invoice dues and keeps history; it does not issue a refund.</p>
        <details className="report-notes"><summary>Received pending payment definitions</summary><ul>{data.notes.map(n => <li key={n}>{n}</li>)}</ul></details>
      </>}
    </section>}
  </div>;
}
