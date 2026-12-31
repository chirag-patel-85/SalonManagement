import { useState } from 'react';
import { Package, Plus, Trash2 } from 'lucide-react';
import { api } from '../api.js';
import Autocomplete from '../components/Autocomplete.jsx';
import { Busy, Dialog, ErrorBox, money, useDebounced, useRemote } from '../operations/shared.jsx';
import './packages.css';

const root = '/operations/packages';
const newLine = () => ({ key: crypto.randomUUID(), serviceId: '', categoryId: '', quantity: 1, unitPrice: 0 });
const initial = () => ({ name: '', durationDays: 60, validUntil: '', price: 0, items: [newLine()] });
const number = value => Number(value) || 0;
const dateLabel = value => new Intl.DateTimeFormat('en-GB', { day: '2-digit', month: 'short', year: 'numeric', timeZone: 'UTC' }).format(new Date(`${value}T00:00:00Z`));
function Totals({ worth, price, currency }) {
  const savings = worth - price; const percent = worth === 0 ? 0 : savings / worth * 100;
  return <dl className="package-totals" aria-live="polite"><div><dt>Package worth</dt><dd>{money(worth, currency)}</dd></div><div><dt>Total savings</dt><dd>{money(savings, currency)}</dd></div><div><dt>Total savings (%)</dt><dd>{percent.toFixed(2)}%</dd></div></dl>;
}

function PackageForm({ record, currency, onSaved, onClose, onBusyChange }) {
  const [form, setForm] = useState(() => record ? { ...record, items: record.items.map(x => ({ ...x, key: crypto.randomUUID() })) } : initial());
  const [busy, setBusy] = useState(false); const [error, setError] = useState('');
  const prefix = record ? 'edit-package' : 'new-package';
  const change = (name, value) => setForm(old => ({ ...old, [name]: value }));
  const lineChange = (key, patch) => setForm(old => ({ ...old, items: old.items.map(x => x.key === key ? { ...x, ...patch } : x) }));
  const worth = form.items.reduce((sum, x) => sum + number(x.quantity) * Math.round(number(x.unitPrice) * 10000), 0) / 10000;
  async function submit(event) {
    event.preventDefault(); setError(''); setBusy(true); onBusyChange?.(true);
    try {
      const saved = await api(record ? `${root}/${record.id}` : root, { method: record ? 'PUT' : 'POST', body: { name: form.name, durationDays: number(form.durationDays), validUntil: form.validUntil, price: number(form.price), version: record?.version,
        items: form.items.map(x => ({ serviceId: x.serviceId, quantity: number(x.quantity), unitPrice: number(x.unitPrice) })) } });
      if (!record) setForm(initial()); onSaved(saved);
    } catch (e) { setError([e.message, ...Object.values(e.fieldErrors || {}).flat()].join(' ')); } finally { setBusy(false); onBusyChange?.(false); }
  }
  return <form onSubmit={submit}><ErrorBox message={error} /><fieldset disabled={busy} className="ops-fieldset"><div className="ops-form-grid package-header-fields">
    <div className="ops-field"><label htmlFor={`${prefix}-name`}>Name of package *</label><input id={`${prefix}-name`} required maxLength={120} value={form.name} onChange={e => change('name', e.target.value)} /></div>
    <div className="ops-field"><label htmlFor={`${prefix}-days`}>Duration from purchase (days) *</label><input id={`${prefix}-days`} required type="number" min="1" max="3650" step="1" value={form.durationDays} onChange={e => change('durationDays', e.target.value)} /></div>
    <div className="ops-field"><label htmlFor={`${prefix}-until`}>Package valid until *</label><input id={`${prefix}-until`} required type="date" value={form.validUntil} onChange={e => change('validUntil', e.target.value)} /></div>
    <div className="ops-field"><label htmlFor={`${prefix}-price`}>Package price *</label><input id={`${prefix}-price`} required type="number" min="0" max="1000000" step="0.0001" value={form.price} onChange={e => change('price', e.target.value)} /></div>
  </div><p className="ops-hint">Duration is measured from purchase. The valid-until date is a separate catalogue cutoff. Past dates are retained and marked expired.</p>
    <div className="package-lines">{form.items.map((line, index) => <section className="package-line" key={line.key} aria-label={`Package service ${index + 1}`}><div className="package-line-heading"><strong>Service {index + 1}</strong><button type="button" className="text-button" disabled={form.items.length === 1} aria-label={`Remove service ${index + 1}`} onClick={() => change('items', form.items.filter(x => x.key !== line.key))}><Trash2 size={15} /> Remove</button></div><div className="package-line-fields">
      <Autocomplete id={`${prefix}-${line.key}-category`} label={`Category ${index + 1}`} value={line.categoryId} onChange={id => lineChange(line.key, { categoryId: id, serviceId: '', unitPrice: 0 })} searchPath="/operations/categories/search?active=true&pageSize=20" itemPath="/operations/categories" placeholder="All categories · type to filter" />
      <Autocomplete id={`${prefix}-${line.key}-service`} label={`Service ${index + 1} *`} value={line.serviceId} required onChange={(id, item) => lineChange(line.key, { serviceId: id, ...(item ? { categoryId: item.categoryId, unitPrice: item.price } : { unitPrice: 0 }) })} searchPath={`/operations/services?active=true&pageSize=20${line.categoryId ? `&categoryId=${line.categoryId}` : ''}`} itemPath="/operations/services" secondary={item => `${item.categoryName} · ${item.code} · ${money(item.price, currency)}`} />
      <div className="ops-field"><label htmlFor={`${prefix}-${line.key}-qty`}>Quantity {index + 1} *</label><input id={`${prefix}-${line.key}-qty`} required type="number" min="1" max="1000" step="1" value={line.quantity} onChange={e => lineChange(line.key, { quantity: e.target.value })} /></div>
      <div className="ops-field"><label htmlFor={`${prefix}-${line.key}-unit`}>Unit price {index + 1} *</label><input id={`${prefix}-${line.key}-unit`} required type="number" min="0" max="1000000" step="0.0001" value={line.unitPrice} onChange={e => lineChange(line.key, { unitPrice: e.target.value })} /></div>
    </div><p className="package-line-total">Line total <strong>{money(number(line.quantity) * number(line.unitPrice), currency)}</strong></p></section>)}</div>
    <div className="package-add-row"><button type="button" className="button secondary compact" disabled={form.items.length >= 100} onClick={() => change('items', [...form.items, newLine()])}><Plus size={16} /> Add more service</button></div>
    <p className="ops-hint">Unit price starts at the service's current price and can be adjusted. Use quantity for repeated visits; each service may appear once.</p>
    <Totals worth={worth} price={number(form.price)} currency={currency} />{worth < number(form.price) && <p className="ops-hint" role="status">Package price exceeds its service worth; savings are negative.</p>}
    <footer className="ops-form-footer">{onClose && <button type="button" className="button secondary" onClick={onClose}>Cancel</button>}<button className="button primary" disabled={busy}>{busy ? 'Saving…' : record ? 'Save package' : 'Create package'}</button></footer>
  </fieldset></form>;
}

export default function Packages({ session }) {
  const owner = session.user.roles.includes('Owner'); const currency = session.selectedBranch.currencyCode;
  const [search, setSearch] = useState(''); const q = useDebounced(search); const [page, setPage] = useState(1); const [size, setSize] = useState(10);
  const [active, setActive] = useState('true'); const [validity, setValidity] = useState('all'); const [sort, setSort] = useState('name'); const [descending, setDescending] = useState(false);
  const [edit, setEdit] = useState(null); const [detail, setDetail] = useState(null); const [deleting, setDeleting] = useState(null); const [busy, setBusy] = useState(false); const [error, setError] = useState(''); const [notice, setNotice] = useState('');
  const query = `${root}?q=${encodeURIComponent(q)}&page=${page}&pageSize=${size}&validity=${validity}&sort=${sort}&descending=${descending}${active ? `&active=${active}` : ''}`;
  const [refresh, setRefresh] = useState(0);
  const reload = () => setRefresh(x => x + 1);
  const { data, loading, error: loadError } = useRemote(query, refresh);
  function saved() { setEdit(null); setNotice('Package saved.'); setError(''); setPage(1); reload(); }
  async function setStatus(record, restore) {
    setBusy(true); setError('');
    try { await api(`${root}/${record.id}/${restore ? 'restore' : 'delete'}`, { method: 'POST', body: { version: record.version } }); setDeleting(null); setNotice(restore ? 'Package restored.' : 'Package deleted. You can restore it from Deleted packages.'); reload(); }
    catch (e) { setError(e.message); } finally { setBusy(false); }
  }
  function heading(label, value) { return <th aria-sort={sort === value ? descending ? 'descending' : 'ascending' : 'none'}><button className="package-sort" onClick={() => { setSort(value); setDescending(sort === value ? !descending : false); setPage(1); }}>{label}<span aria-hidden="true">{sort === value ? descending ? ' ↓' : ' ↑' : ' ↕'}</span></button></th>; }
  return <div className="packages-workspace">{owner && <section className="ops-panel"><div className="section-heading ops-section-heading"><h2>Add new package</h2><Package size={21} /></div><div className="package-form-pad"><PackageForm currency={currency} onSaved={saved} /></div></section>}
    <ErrorBox message={error || loadError} />{notice && <div className="ops-notice" role="status">{notice}</div>}
    <section className="ops-panel"><div className="section-heading ops-section-heading"><h2>Edit / manage packages</h2></div><div className="package-toolbar">
      <div className="ops-field"><label htmlFor="package-search">Search packages</label><input id="package-search" type="search" placeholder="Search package name" value={search} onChange={e => { setSearch(e.target.value); setPage(1); }} /></div>
      <div className="ops-field"><label htmlFor="package-active">Package status</label><select id="package-active" value={active} onChange={e => { setActive(e.target.value); setPage(1); }}><option value="true">Active packages</option><option value="false">Deleted packages</option><option value="">All packages</option></select></div>
      <div className="ops-field"><label htmlFor="package-validity">Validity</label><select id="package-validity" value={validity} onChange={e => { setValidity(e.target.value); setPage(1); }}><option value="all">All dates</option><option value="current">Current</option><option value="expired">Expired</option></select></div>
      <div className="ops-field"><label htmlFor="package-size">Show entries</label><select id="package-size" value={size} onChange={e => { setSize(Number(e.target.value)); setPage(1); }}>{[10, 25, 50, 100].map(x => <option key={x} value={x}>{x} per page</option>)}</select></div>
    </div>{loading ? <Busy /> : <><div className="ops-table-wrap" role="region" aria-label="Packages table" tabIndex={0}><table className="ops-table"><thead><tr>{heading('Package', 'name')}{heading('Duration (days)', 'durationDays')}{heading('Valid until', 'validUntil')}{heading('Price', 'price')}<th>Status</th><th>Manage</th></tr></thead><tbody>{data?.items.map(record => <tr key={record.id}><td><strong>{record.name}</strong><small>{record.items.length} services · Worth {money(record.worth, currency)}</small></td><td>{record.durationDays}</td><td>{dateLabel(record.validUntil)}</td><td>{money(record.price, currency)}</td><td>{!record.isActive ? 'Deleted' : record.isExpired ? 'Expired' : 'Active'}</td><td><div className="package-actions"><button className="text-button" aria-label={`View ${record.name}`} onClick={() => setDetail(record)}>View</button>{owner && (record.isActive ? <><button className="text-button" aria-label={`Edit ${record.name}`} onClick={() => setEdit(record)}>Edit</button><button className="text-button" aria-label={`Delete ${record.name}`} onClick={() => { setError(''); setDeleting(record); }}>Delete</button></> : <button className="text-button" aria-label={`Restore ${record.name}`} disabled={busy} onClick={() => setStatus(record, true)}>Restore</button>)}</div></td></tr>)}{data?.items.length === 0 && <tr><td colSpan={6}><div className="ops-empty">No packages match these filters.</div></td></tr>}</tbody></table></div>
      <footer className="package-pagination"><span>{data?.total || 0} packages · Page {page} of {Math.max(1, Math.ceil((data?.total || 0) / size))}</span><button className="button secondary compact" disabled={page === 1} onClick={() => setPage(x => x - 1)}>Previous</button><button className="button secondary compact" disabled={page * size >= (data?.total || 0)} onClick={() => setPage(x => x + 1)}>Next</button></footer></>}
    </section>
    {edit && <Dialog title="Edit package" onClose={() => !busy && setEdit(null)}><PackageForm record={edit} currency={currency} onSaved={saved} onBusyChange={setBusy} onClose={() => setEdit(null)} /></Dialog>}
    {deleting && <Dialog title="Delete package" onClose={() => !busy && setDeleting(null)}><p>Delete <strong>{deleting.name}</strong>? Its service definition is retained. You can restore it from Deleted packages.</p><ErrorBox message={error} /><footer className="ops-form-footer"><button className="button secondary" disabled={busy} onClick={() => setDeleting(null)}>Cancel</button><button className="button primary" disabled={busy} onClick={() => setStatus(deleting, false)}>{busy ? 'Deleting…' : 'Delete package'}</button></footer></Dialog>}
    {detail && <Dialog title={detail.name} onClose={() => setDetail(null)}><p>{detail.durationDays} days from purchase · Valid until {dateLabel(detail.validUntil)}</p><div className="ops-table-wrap" role="region" aria-label="Package details" tabIndex={0}><table className="ops-table"><thead><tr><th>Category</th><th>Service</th><th>Quantity</th><th>Unit price</th><th>Total</th></tr></thead><tbody>{detail.items.map(x => <tr key={x.serviceId}><td>{x.categoryName}</td><td>{x.serviceName}</td><td>{x.quantity}</td><td>{money(x.unitPrice, currency)}</td><td>{money(x.lineTotal, currency)}</td></tr>)}</tbody></table></div><p>Package price: <strong>{money(detail.price, currency)}</strong></p><Totals worth={detail.worth} price={detail.price} currency={currency} /></Dialog>}
  </div>;
}
