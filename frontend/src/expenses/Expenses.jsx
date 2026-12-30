import { useState } from 'react';
import { Download, Filter, Plus, Receipt, Upload } from 'lucide-react';
import { api } from '../api.js';
import { Badge, Busy, Dialog, ErrorBox, branchToday, dayLabel, money, useDebounced, useRemote } from '../operations/shared.jsx';
import './expenses.css';

const modes = ['Cash', 'Card', 'UPI', 'BankTransfer', 'Other'];
const statusText = { Ready: 'Ready', PossibleDuplicate: 'Review duplicate', AlreadyImported: 'Already imported', Conflict: 'Source ID conflict', Invalid: 'Invalid' };
function ExpenseForm({ record, session, onSaved, onClose }) {
  const formId = record ? 'expense-edit' : 'expense';
  const [requestId] = useState(record?.requestId || crypto.randomUUID()); const [date, setDate] = useState(record?.spentOn || branchToday(session.selectedBranch.timeZoneId));
  const [type, setType] = useState(record?.type || ''); const term = useDebounced(type); const suggestions = useRemote(`/expenses/types?q=${encodeURIComponent(term)}`);
  const [amount, setAmount] = useState(record?.amount || ''); const [mode, setMode] = useState(record?.paymentMode || 'Cash'); const [recipient, setRecipient] = useState(record?.recipient || '');
  const [description, setDescription] = useState(record?.description || ''); const [busy, setBusy] = useState(false); const [error, setError] = useState(''); const [errors, setErrors] = useState({});
  async function save(e) {
    e.preventDefault(); setBusy(true); setError(''); setErrors({});
    try { const item = await api(`/expenses${record ? `/${record.id}` : ''}`, { method: record ? 'PUT' : 'POST', body: { requestId, version: record?.version || null, spentOn: date, type, amount: Number(amount), paymentMode: mode, recipient, description } });
      onSaved(item); if (!record) { setType(''); setAmount(''); setRecipient(''); setDescription(''); }
    } catch (e) { setError(e.message); setErrors(e.fieldErrors || {}); } finally { setBusy(false); }
  }
  const attrs = name => ({ id: `${formId}-${name}`, 'aria-invalid': errors[name] ? true : undefined, 'aria-describedby': errors[name] ? `${formId}-${name}-error` : undefined });
  const field = (name, label, control) => <div className="ops-field"><label htmlFor={`${formId}-${name}`}>{label}</label>{control}{errors[name] && <span className="ops-field-error" id={`${formId}-${name}-error`}>{errors[name][0]}</span>}</div>;
  return <form className="ops-form expense-form" onSubmit={save}><ErrorBox message={error} errors={errors} fieldPrefix={`${formId}-`} /><fieldset disabled={busy}><div className="expense-form-grid">
    {field('spentOn', 'Date *', <input {...attrs('spentOn')} type="date" min="1900-01-01" max="2100-12-31" required value={date} onChange={e => setDate(e.target.value)} />)}
    {field('type', 'Type of expense *', <><input {...attrs('type')} list={`${formId}-type-suggestions`} autoComplete="off" required maxLength={120} value={type} placeholder="Search or enter a new expense type" onChange={e => setType(e.target.value)} /><datalist id={`${formId}-type-suggestions`}>{suggestions.data?.map(item => <option key={item} value={item} />)}</datalist></>)}
    {field('amount', 'Amount paid *', <input {...attrs('amount')} type="number" min="0.01" max="1000000000" step="0.01" required value={amount} onChange={e => setAmount(e.target.value)} />)}
    {field('paymentMode', 'Mode of payment *', <select {...attrs('paymentMode')} required value={mode} onChange={e => setMode(e.target.value)}>{[...new Set([...modes, mode])].map(x => <option key={x}>{x}</option>)}</select>)}
    {field('recipient', 'Recipient name *', <input {...attrs('recipient')} required maxLength={120} value={recipient} onChange={e => setRecipient(e.target.value)} />)}
    {field('description', record?.importBatchId ? 'Description (if known)' : 'Description *', <textarea {...attrs('description')} required={!record?.importBatchId} maxLength={2000} rows={2} value={description} onChange={e => setDescription(e.target.value)} />)}
  </div><p className="ops-hint">Paid by: {record?.paidBy || session.user.displayName}. Amounts are in {session.selectedBranch.currencyCode}. Expense records do not initiate a payment.</p></fieldset>
  <footer className="ops-form-footer">{onClose && <button type="button" className="button secondary" disabled={busy} onClick={onClose}>Cancel</button>}<button className="button primary" disabled={busy}>{!busy && <Plus size={16} />}{busy ? 'Saving…' : record ? 'Save expense' : 'Add expense'}</button></footer></form>;
}

function ImportExpenses({ session, onClose, onImported }) {
  const [file, setFile] = useState(null); const [source, setSource] = useState('legacy-salon'); const [dateFormat, setDateFormat] = useState('DayFirst'); const [remap, setRemap] = useState(false);
  const [preview, setPreview] = useState(null); const [selected, setSelected] = useState(new Set()); const [page, setPage] = useState(1); const [requestId] = useState(crypto.randomUUID());
  const [busy, setBusy] = useState(false); const [error, setError] = useState('');
  async function inspect(e) {
    e.preventDefault(); setError(''); if (!file) { setError('Choose a report file first.'); return; }
    if (file.size > 2000000) { setError('Import files must be at most 2 MB. Split a larger export into smaller batches.'); return; }
    setBusy(true); try {
      const content = await file.text();
      const result = await api('/expenses/imports/preview', { method: 'POST', body: { fileName: file.name, content, sourceSystem: source, dateFormat, allowBranchRemap: remap } });
      setPreview(result); setPage(1); setSelected(new Set(result.rows.filter(row => row.status === 'Ready').map(row => row.row)));
    } catch (e) { setError(e.message); } finally { setBusy(false); }
  }
  async function commit() {
    setBusy(true); setError(''); try { const result = await api(`/expenses/imports/${preview.previewId}/commit`, { method: 'POST', body: { requestId, selectedRows: [...selected].sort((a, b) => a - b) } }); onImported(result); }
    catch (e) { setError(e.message); } finally { setBusy(false); }
  }
  function reset() { setPreview(null); setSelected(new Set()); setError(''); }
  const selectedAmount = preview?.rows.filter(row => selected.has(row.row)).reduce((total, row) => total + row.amount, 0) || 0;
  return <Dialog title="Import expenses" wide onClose={() => !busy && onClose()}><div className="ops-form"><ErrorBox message={error} />
    <p className="ops-hint">Import into <strong>{session.selectedBranch.name}</strong>. Supports CSV/TSV, JSON backups and legacy HTML-table .xls reports. No rows are saved until you review and import the selection. Maximum 2 MB / 5,000 rows per file.</p>
    <form onSubmit={inspect}><fieldset disabled={busy}><div className="ops-form-grid">
      <div className="ops-field"><label htmlFor="expense-file">Report file *</label><input id="expense-file" type="file" accept=".csv,.tsv,.json,.xls,.html,.htm" aria-required="true" onChange={e => { setFile(e.target.files[0] || null); reset(); }} /></div>
      <div className="ops-field"><label htmlFor="expense-source">Source system *</label><input id="expense-source" required pattern="[A-Za-z0-9_.-]+" maxLength={80} value={source} onChange={e => { setSource(e.target.value); reset(); }} /><small>Keep this name consistent across exports from the same site.</small></div>
      <div className="ops-field"><label htmlFor="expense-date-format">Source date format</label><select id="expense-date-format" value={dateFormat} onChange={e => { setDateFormat(e.target.value); reset(); }}><option value="DayFirst">Day / month / year</option><option value="MonthFirst">Month / day / year</option><option value="ISO">ISO: year-month-day</option></select><small>ISO dates are accepted with every option.</small></div>
      <label className="expense-check"><input type="checkbox" checked={remap} onChange={e => { setRemap(e.target.checked); reset(); }} /> Map a different source branch to this selected branch</label>
    </div><footer className="ops-form-footer"><button className="button secondary" disabled={busy || !file}>{busy ? 'Processing…' : 'Preview import'}</button></footer></fieldset></form>
    {preview && <section className="expense-preview"><div className="expense-preview-heading"><h3>Review {preview.total} rows</h3><span>{selected.size} selected · {money(selectedAmount, session.selectedBranch.currencyCode)}</span></div>
      {preview.warnings.length > 0 && <div className="expense-warnings" role="note"><ul>{preview.warnings.map((warning, index) => <li key={index}>{warning}</li>)}</ul></div>}
      <p className="ops-hint">Ready rows are selected. Possible duplicates require individual selection if they are separate real expenses. Invalid/conflicting rows are blocked; already imported rows are skipped. Deselected rows will not be imported.</p>
      <div className="expense-selection-actions"><button className="text-button" disabled={busy} onClick={() => setSelected(new Set(preview.rows.filter(row => row.status === 'Ready').map(row => row.row)))}>Select ready rows</button><button className="text-button" disabled={busy} onClick={() => setSelected(new Set())}>Clear selection</button></div>
      <div className="ops-table-wrap" role="region" aria-label="Expense import preview" tabIndex={0}><table className="ops-table"><thead><tr><th>Import</th><th>Row / date</th><th>Type / recipient</th><th>Amount / payment</th><th>Review</th></tr></thead><tbody>{preview.rows.slice((page - 1) * 25, page * 25).map(row => <tr key={row.row}>
        <td><input type="checkbox" aria-label={`Import row ${row.row}`} checked={selected.has(row.row)} disabled={busy || !['Ready', 'PossibleDuplicate'].includes(row.status)} onChange={e => setSelected(previous => { const next = new Set(previous); e.target.checked ? next.add(row.row) : next.delete(row.row); return next; })} /></td>
        <td>{row.row}<small>{row.spentOn}</small></td><td><strong>{row.type}</strong><small>{row.recipient} · {row.paidBy || 'Paid by not supplied'}</small>{row.description && <small>{row.description}</small>}</td><td>{money(row.amount, session.selectedBranch.currencyCode)}<small>{row.paymentMode}</small></td>
        <td><Badge value={statusText[row.status]} />{[...row.errors, ...row.warnings].map((message, index) => <small className={row.errors.includes(message) ? 'ops-field-error' : ''} key={index}>{message}</small>)}</td>
      </tr>)}</tbody></table></div>
      <div className="expense-pagination"><button type="button" className="button secondary compact" disabled={page <= 1} onClick={() => setPage(x => x - 1)}>Previous preview page</button><span>Page {page} of {Math.max(1, Math.ceil(preview.total / 25))}</span><button type="button" className="button secondary compact" disabled={page * 25 >= preview.total} onClick={() => setPage(x => x + 1)}>Next preview page</button></div>
      <footer className="ops-form-footer"><button type="button" className="button secondary" disabled={busy} onClick={onClose}>Cancel</button><button className="button primary" disabled={busy || selected.size === 0} onClick={commit}>{busy ? 'Importing…' : `Import ${selected.size} selected rows`}</button></footer>
    </section>}
  </div></Dialog>;
}

function ExpenseRegister({ session }) {
  const today = branchToday(session.selectedBranch.timeZoneId); const [from, setFrom] = useState(today); const [to, setTo] = useState(today); const [mode, setMode] = useState('');
  const [filter, setFilter] = useState({ from: today, to: today, paymentMode: '' }); const [search, setSearch] = useState(''); const q = useDebounced(search);
  const [page, setPage] = useState(1); const [pageSize, setSize] = useState(25); const [refresh, setRefresh] = useState(0); const [editing, setEditing] = useState(null); const [importing, setImporting] = useState(false);
  const [notice, setNotice] = useState(''); const [error, setError] = useState(''); const [format, setFormat] = useState('xls'); const [scope, setScope] = useState('filtered'); const [exporting, setExporting] = useState(false);
  const params = new URLSearchParams({ page, pageSize, q }); Object.entries(filter).forEach(([key, value]) => { if (value) params.set(key, value); });
  const remote = useRemote(`/expenses?${params}`, refresh);
  function saved() { setNotice('Expense saved. If it is outside the current dates, choose All dates to see it.'); setRefresh(x => x + 1); setEditing(null); }
  function allDates() { setFrom(''); setTo(''); setMode(''); setSearch(''); setFilter({ from: '', to: '', paymentMode: '' }); setPage(1); }
  async function exportFile() {
    setExporting(true); setError('');
    try {
      const query = scope === 'all' ? new URLSearchParams() : new URLSearchParams(params); query.delete('page'); query.delete('pageSize'); query.set('format', format);
      const result = await api(`/expenses/export?${query}`, { responseType: 'download' }); const url = URL.createObjectURL(result.blob); const anchor = document.createElement('a');
      anchor.href = url; anchor.download = result.fileName; document.body.appendChild(anchor); anchor.click(); anchor.remove(); setTimeout(() => URL.revokeObjectURL(url), 1000);
      setNotice('Export downloaded. JSON is recommended for complete migration; CSV and Excel include the report fields plus source metadata.');
    } catch (e) { setError(e.message); } finally { setExporting(false); }
  }
  return <div className="expense-workspace"><section className="ops-panel"><div className="expense-heading"><div><span className="section-kicker">ADD & MANAGE</span><h2>Add new expense</h2></div><Receipt size={25} /></div><ExpenseForm session={session} onSaved={saved} /></section>
    {notice && <p className="ops-notice" role="status">{notice}</p>}<ErrorBox message={error || remote.error} />
    <section className="ops-panel"><div className="expense-heading"><div><span className="section-kicker">EXPENSE REGISTER</span><h2>Manage expenses</h2></div><button className="button secondary compact" onClick={() => setImporting(true)}><Upload size={16} /> Import</button></div>
      <form className="expense-filters" onSubmit={e => { e.preventDefault(); setFilter({ from, to, paymentMode: mode }); setPage(1); }}>
        <div className="ops-field"><label htmlFor="expense-from">From date</label><input id="expense-from" type="date" value={from} onChange={e => setFrom(e.target.value)} /></div>
        <div className="ops-field"><label htmlFor="expense-to">To date</label><input id="expense-to" type="date" value={to} onChange={e => setTo(e.target.value)} /></div>
        <div className="ops-field"><label htmlFor="expense-mode-filter">Payment mode</label><select id="expense-mode-filter" value={mode} onChange={e => setMode(e.target.value)}><option value="">All modes</option>{modes.map(x => <option key={x}>{x}</option>)}</select></div>
        <button className="button primary compact"><Filter size={16} /> Filter</button><button type="button" className="text-button" onClick={allDates}>All dates</button>
      </form>
      <div className="expense-export"><div className="ops-field"><label htmlFor="expense-export-format">Export format</label><select id="expense-export-format" value={format} onChange={e => setFormat(e.target.value)}><option value="xls">Excel-compatible (.xls)</option><option value="csv">CSV</option><option value="json">JSON migration backup</option></select></div>
        <div className="ops-field"><label htmlFor="expense-export-scope">Export scope</label><select id="expense-export-scope" value={scope} onChange={e => setScope(e.target.value)}><option value="filtered">Current filters · all matching rows</option><option value="all">All expense data in this branch</option></select></div>
        <button className="button secondary compact" disabled={exporting} onClick={exportFile}><Download size={16} /> {exporting ? 'Exporting…' : 'Export'}</button></div>
      <div className="ops-toolbar"><label className="sr-only" htmlFor="expense-search">Search expenses</label><input id="expense-search" placeholder="Search type, recipient, payer or description" value={search} onChange={e => { setSearch(e.target.value); setPage(1); }} />
        <select aria-label="Expenses per page" value={pageSize} onChange={e => { setSize(Number(e.target.value)); setPage(1); }}>{[10, 25, 50, 100].map(x => <option key={x} value={x}>{x} per page</option>)}</select>
        <strong className="expense-total">Filtered total: {remote.loading ? '…' : money(remote.data?.totalAmount, session.selectedBranch.currencyCode)}</strong></div>
      {remote.loading ? <Busy /> : remote.data?.items.length ? <div className="ops-table-wrap" role="region" aria-label="Expense records" tabIndex={0}><table className="ops-table"><thead><tr><th>Date</th><th>Type / description</th><th>Amount</th><th>Payment mode</th><th>Recipient</th><th>Paid by</th><th>Action</th></tr></thead><tbody>{remote.data.items.map(item => <tr key={item.id}>
        <td>{dayLabel(item.spentOn, { year: 'numeric' })}</td><td><strong>{item.type}</strong><small>{item.description || 'Description not supplied in source'}</small>{item.importBatchId && <small>Imported · {item.sourceSystem}</small>}</td><td>{money(item.amount, item.currencyCode)}</td><td>{item.paymentMode}</td><td>{item.recipient}</td><td>{item.paidBy || 'Not supplied'}</td><td><button className="text-button" onClick={() => setEditing(item)}>Edit expense</button></td>
      </tr>)}</tbody></table></div> : <div className="ops-empty"><Receipt size={28} /><h3>No expenses in this view</h3><p>Add an expense, import a report, or change the filters.</p></div>}
      <div className="expense-pagination"><span>{remote.data?.total || 0} records · Page {page} of {Math.max(1, Math.ceil((remote.data?.total || 0) / pageSize))}</span><button className="button secondary compact" disabled={page <= 1 || remote.loading} onClick={() => setPage(x => x - 1)}>Previous</button><button className="button secondary compact" disabled={page * pageSize >= (remote.data?.total || 0) || remote.loading} onClick={() => setPage(x => x + 1)}>Next</button></div>
    </section>
    {editing && <Dialog title="Edit expense" onClose={() => setEditing(null)} wide><ExpenseForm record={editing} session={session} onSaved={saved} onClose={() => setEditing(null)} /></Dialog>}
    {importing && <ImportExpenses session={session} onClose={() => setImporting(false)} onImported={result => { setImporting(false); allDates(); setRefresh(x => x + 1); setNotice(`Import complete: ${result.imported} expenses imported; ${result.skipped} already imported rows skipped. Showing all dates.`); }} />}
  </div>;
}

export default function Expenses({ session }) {
  return session.user.roles.includes('Owner') ? <ExpenseRegister session={session} /> : <ErrorBox message="Expenses are available to branch owners only." />;
}
