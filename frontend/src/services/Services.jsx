import { useState } from 'react';
import { ArrowDownUp, Download, Eye, Plus, Scissors, Upload } from 'lucide-react';
import { api } from '../api.js';
import Autocomplete from '../components/Autocomplete.jsx';
import { Badge, Busy, Dialog, ErrorBox, money, useDebounced, useRemote } from '../operations/shared.jsx';
import './services.css';

const root = '/operations';
const makeCode = () => `SVC-${crypto.randomUUID().replaceAll('-', '').slice(0, 12).toUpperCase()}`;
const initial = () => ({ name: '', code: makeCode(), categoryId: '', durationMinutes: 30, price: 0, membershipPrice: 0, rewardPoints: 0, audience: 'Everyone', hideOnWebsite: false, isActive: true });
const audienceLabel = value => value === 'Everyone' ? 'Men & Women' : value;
const statusLabels = { Ready: 'Ready', PossibleDuplicate: 'Review duplicate', AlreadyImported: 'Already imported', Invalid: 'Invalid', Conflict: 'Conflict' };

function ServiceForm({ record, onSaved, onClose }) {
  const [form, setForm] = useState(() => ({ ...initial(), ...record })); const [busy, setBusy] = useState(false); const [error, setError] = useState(''); const [errors, setErrors] = useState({});
  const prefix = record ? 'edit-service-' : 'new-service-'; const set = (key, value) => setForm(previous => ({ ...previous, [key]: value }));
  const attrs = key => ({ id: prefix + key, 'aria-invalid': errors[key] ? true : undefined, 'aria-describedby': errors[key] ? prefix + key + '-error' : undefined });
  function field(key, label, control) { return <div className="ops-field"><label htmlFor={prefix + key}>{label}</label>{control}{errors[key] && <span className="ops-field-error" id={prefix + key + '-error'}>{errors[key][0]}</span>}</div>; }
  async function save(e) {
    e.preventDefault(); setBusy(true); setError(''); setErrors({});
    try {
      const result = await api(`${root}/services${record ? `/${record.id}` : ''}`, { method: record ? 'PUT' : 'POST', body: { ...form,
        durationMinutes: Number(form.durationMinutes), price: Number(form.price), membershipPrice: Number(form.membershipPrice), rewardPoints: Number(form.rewardPoints) } });
      onSaved(result); if (!record) setForm(initial());
    } catch (e) { setError(e.message); setErrors(e.fieldErrors || {}); } finally { setBusy(false); }
  }
  return <form className="ops-form" onSubmit={save}><ErrorBox message={error} errors={errors} fieldPrefix={prefix} /><fieldset disabled={busy}><div className="service-form-grid">
    {field('name', 'Service name *', <input {...attrs('name')} required maxLength={120} value={form.name} onChange={e => set('name', e.target.value)} />)}
    <Autocomplete id={prefix + 'categoryId'} label="Category *" required value={form.categoryId} onChange={value => set('categoryId', value)} searchPath={`${root}/categories/search?active=true&pageSize=20`} itemPath={`${root}/categories`} placeholder="Search category name" />
    {field('durationMinutes', 'Duration (minutes) *', <input {...attrs('durationMinutes')} type="number" required min="0" max="480" value={form.durationMinutes} onChange={e => set('durationMinutes', e.target.value)} />)}
    {field('price', 'Price (exclusive of taxes) *', <input {...attrs('price')} type="number" required min="0" max="1000000" step="0.0001" value={form.price} onChange={e => set('price', e.target.value)} />)}
    {field('membershipPrice', 'Membership price *', <input {...attrs('membershipPrice')} type="number" required min="0" max="1000000" step="0.0001" value={form.membershipPrice} onChange={e => set('membershipPrice', e.target.value)} />)}
    {field('rewardPoints', 'Reward points', <input {...attrs('rewardPoints')} type="number" required min="0" max="1000000" value={form.rewardPoints} onChange={e => set('rewardPoints', e.target.value)} />)}
    {field('audience', 'Service for', <select {...attrs('audience')} value={form.audience} onChange={e => set('audience', e.target.value)}>{['Everyone', 'Men', 'Women'].map(x => <option key={x} value={x}>{audienceLabel(x)}</option>)}</select>)}
    {field('code', 'Service code', <input {...attrs('code')} required pattern="[A-Za-z0-9_\-]+" maxLength={30} value={form.code} onChange={e => set('code', e.target.value)} />)}
    <label className="ops-check"><input type="checkbox" checked={form.hideOnWebsite} onChange={e => set('hideOnWebsite', e.target.checked)} /> Hide on website</label>
  </div><p className="ops-hint">Zero-minute services can be billed. Set a positive duration before booking an appointment. A unique code is provided for each new service.</p></fieldset>
  <footer className="ops-form-footer">{onClose && <button type="button" className="button secondary" disabled={busy} onClick={onClose}>Cancel</button>}<button className="button primary" disabled={busy}>{!busy && <Plus size={16} />}{busy ? 'Saving…' : record ? 'Save service' : 'Add new service'}</button></footer></form>;
}

function Categories({ owner, onClose, onChanged }) {
  const [search, setSearch] = useState(''); const q = useDebounced(search); const [page, setPage] = useState(1); const [size, setSize] = useState(10); const [active, setActive] = useState('true');
  const [descending, setDescending] = useState(false); const [refresh, setRefresh] = useState(0); const [name, setName] = useState(''); const [editing, setEditing] = useState(null); const [confirmation, setConfirmation] = useState(null);
  const [busy, setBusy] = useState(false); const [error, setError] = useState('');
  const query = new URLSearchParams({ q, page, pageSize: size, descending }); if (active) query.set('active', active);
  const remote = useRemote(`${root}/categories/search?${query}`, refresh);
  async function save(e) {
    e.preventDefault(); setBusy(true); setError('');
    try { await api(`${root}/categories${editing ? `/${editing.id}` : ''}`, { method: editing ? 'PUT' : 'POST', body: { name, isActive: editing?.isActive ?? true, version: editing?.version || null } });
      setName(''); setEditing(null); setRefresh(x => x + 1); onChanged();
    } catch (e) { setError(e.message); } finally { setBusy(false); }
  }
  async function change(row, restore) {
    setBusy(true); setError(''); try { await api(`${root}/categories/${row.id}/${restore ? 'restore' : 'delete'}`, { method: 'POST', body: { version: row.version } }); setConfirmation(null); setRefresh(x => x + 1); onChanged(); }
    catch (e) { setError(e.message); } finally { setBusy(false); }
  }
  return <Dialog title="Manage categories" wide onClose={() => !busy && onClose()}><div className="ops-detail"><ErrorBox message={error || remote.error} />
    {owner && <form className="service-category-form" onSubmit={save}><div className="ops-field"><label htmlFor="category-name">{editing ? 'Rename category' : 'New category'}</label><input id="category-name" maxLength={100} required value={name} disabled={busy} onChange={e => setName(e.target.value)} /></div><button className="button primary compact" disabled={busy}>{editing ? 'Save category' : 'Add category'}</button>{editing && <button type="button" className="text-button" disabled={busy} onClick={() => { setEditing(null); setName(''); }}>Cancel rename</button>}</form>}
    <div className="ops-toolbar"><label className="sr-only" htmlFor="category-search">Search categories</label><input id="category-search" value={search} placeholder="Search categories" onChange={e => { setSearch(e.target.value); setPage(1); }} />
      <select aria-label="Category status" value={active} onChange={e => { setActive(e.target.value); setPage(1); }}><option value="true">Active categories</option><option value="false">Deleted categories</option><option value="">All categories</option></select>
      <select aria-label="Categories per page" value={size} onChange={e => { setSize(Number(e.target.value)); setPage(1); }}>{[10, 25, 50].map(x => <option key={x} value={x}>{x} per page</option>)}</select></div>
    {remote.loading ? <Busy /> : <div className="ops-table-wrap" role="region" aria-label="Categories table" tabIndex={0}><table className="ops-table"><thead><tr><th aria-sort={descending ? 'descending' : 'ascending'}><button onClick={() => setDescending(x => !x)}>Categories <ArrowDownUp size={14} /></button></th><th>Active services</th><th>Status</th>{owner && <th>Action</th>}</tr></thead><tbody>{remote.data?.items.map(row => <tr key={row.id}><td><strong>{row.name}</strong></td><td>{row.serviceCount}</td><td><Badge value={row.isActive ? 'Active' : 'Deleted'} /></td>{owner && <td><div className="ops-row-actions"><button disabled={busy} onClick={() => { setEditing(row); setName(row.name); }}>Rename {row.name}</button>{row.isActive ? <button disabled={busy} onClick={() => setConfirmation(row)}>Delete {row.name}</button> : <button disabled={busy} onClick={() => change(row, true)}>Restore {row.name}</button>}</div></td>}</tr>)}</tbody></table>{!remote.data?.items.length && <p className="ops-hint">No matching categories.</p>}</div>}
    <div className="service-pagination"><span>{remote.data?.total || 0} categories · Page {page}</span><button className="button secondary compact" disabled={page <= 1 || remote.loading} onClick={() => setPage(x => x - 1)}>Previous category page</button><button className="button secondary compact" disabled={page * size >= (remote.data?.total || 0) || remote.loading} onClick={() => setPage(x => x + 1)}>Next category page</button></div>
    {confirmation && <section className="service-confirm"><h3>Delete {confirmation.name}?</h3><p>Active services must be moved or deleted first. The category remains recoverable from Deleted categories.</p><div className="ops-form-footer"><button className="button secondary" disabled={busy} onClick={() => setConfirmation(null)}>Keep category</button><button className="button danger" disabled={busy} onClick={() => change(confirmation, false)}>Confirm category deletion</button></div></section>}
  </div></Dialog>;
}

async function fileContent(file) {
  if (!file.name.toLowerCase().endsWith('.xlsx')) return file.text();
  const bytes = new Uint8Array(await file.arrayBuffer()); let binary = '';
  for (let offset = 0; offset < bytes.length; offset += 32768) binary += String.fromCharCode(...bytes.subarray(offset, offset + 32768));
  return btoa(binary);
}
function ServiceImport({ onClose, onImported, branch }) {
  const [file, setFile] = useState(null); const [source, setSource] = useState('legacy-salon'); const [sheet, setSheet] = useState(''); const [remap, setRemap] = useState(false);
  const [preview, setPreview] = useState(null); const [selected, setSelected] = useState(new Set()); const [page, setPage] = useState(1); const [requestId] = useState(crypto.randomUUID());
  const [busy, setBusy] = useState(false); const [error, setError] = useState(''); const reset = () => { setPreview(null); setSelected(new Set()); setError(''); };
  async function inspect(e) {
    e.preventDefault(); if (!file) return; setError(''); if (file.size > 5000000) { setError('Use a file no larger than 5 MB.'); return; } setBusy(true);
    try { const result = await api(`${root}/services/imports/preview`, { method: 'POST', body: { fileName: file.name, content: await fileContent(file), sourceSystem: source, sheetName: sheet, allowBranchRemap: remap } });
      setPreview(result); setSelected(new Set(result.rows.filter(x => x.status === 'Ready').map(x => x.row))); setPage(1);
    } catch (e) { setError(e.message); } finally { setBusy(false); }
  }
  async function commit() {
    setBusy(true); setError(''); try { const result = await api(`${root}/services/imports/${preview.previewId}/commit`, { method: 'POST', body: { requestId, selectedRows: [...selected].sort((a, b) => a - b) } }); onImported(result); }
    catch (e) { setError(e.message); } finally { setBusy(false); }
  }
  return <Dialog title="Import services" wide onClose={() => !busy && onClose()}><div className="ops-form"><ErrorBox message={error} /><p className="ops-hint">Import into <strong>{branch.name}</strong>. Supports native XLSX, CSV/TSV, JSON and legacy HTML-table XLS. Review before saving. Maximum 5 MB / 5,000 records.</p>
    <form onSubmit={inspect}><fieldset disabled={busy}><div className="ops-form-grid"><div className="ops-field"><label htmlFor="service-file">Service file *</label><input id="service-file" type="file" aria-required="true" accept=".xlsx,.csv,.tsv,.json,.xls,.html" onChange={e => { setFile(e.target.files[0] || null); reset(); }} /></div>
      <div className="ops-field"><label htmlFor="service-source">Source system *</label><input id="service-source" value={source} required maxLength={80} pattern="[A-Za-z0-9_.\-]+" onChange={e => { setSource(e.target.value); reset(); }} /></div>
      <div className="ops-field"><label htmlFor="service-sheet">Worksheet name (optional)</label><input id="service-sheet" maxLength={31} value={sheet} placeholder="Automatic for a single-sheet workbook" onChange={e => { setSheet(e.target.value); reset(); }} /></div>
      <label className="ops-check"><input type="checkbox" checked={remap} onChange={e => { setRemap(e.target.checked); reset(); }} /> Map a different source branch to this branch</label></div>
      <footer className="ops-form-footer"><button className="button secondary" disabled={busy || !file}>{busy ? 'Processing…' : 'Preview service import'}</button></footer></fieldset></form>
    {preview && <section className="service-preview"><h3>{preview.services} services · {preview.newCategories.length} new categories</h3><p className="ops-hint">{preview.newCategories.length > 0 ? `Categories to create as needed for selected rows: ${preview.newCategories.slice(0, 10).join(', ')}${preview.newCategories.length > 10 ? '…' : ''}.` : 'No new categories required.'}</p>
      {preview.warnings.length > 0 && <div className="service-warnings" role="note"><ul>{preview.warnings.map((warning, i) => <li key={i}>{warning}</li>)}</ul></div>}
      <p className="ops-hint">{selected.size} selected. Ready rows are selected automatically; possible duplicates require review. Conflicts and invalid rows are blocked. Existing source IDs are never silently overwritten.</p>
      <div className="service-selection"><button className="text-button" disabled={busy} onClick={() => setSelected(new Set(preview.rows.filter(x => x.status === 'Ready').map(x => x.row)))}>Select ready rows</button><button className="text-button" disabled={busy} onClick={() => setSelected(new Set())}>Clear selection</button></div>
      <div className="ops-table-wrap" role="region" aria-label="Service import preview" tabIndex={0}><table className="ops-table"><thead><tr><th>Import</th><th>Service / category</th><th>Duration / price</th><th>Review</th></tr></thead><tbody>{preview.rows.slice((page - 1) * 25, page * 25).map(row => <tr key={row.row}>
        <td><input type="checkbox" aria-label={`Import service row ${row.row}`} checked={selected.has(row.row)} disabled={busy || !['Ready', 'PossibleDuplicate'].includes(row.status)} onChange={e => setSelected(old => { const next = new Set(old); e.target.checked ? next.add(row.row) : next.delete(row.row); return next; })} /></td>
        <td><strong>{row.categoryOnly ? 'Category only' : row.name}</strong><small>{row.category}</small>{!row.categoryOnly && <small>{audienceLabel(row.audience)} · {row.code}</small>}</td><td>{!row.categoryOnly && <>{row.durationMinutes} min<small>{money(row.price, branch.currencyCode)} · Member {money(row.membershipPrice, branch.currencyCode)}</small></>}</td>
        <td><span className={`ops-badge service-status-${row.status.toLowerCase()}`}>{statusLabels[row.status]}</span>{row.status === 'Conflict' && <small>Code, source ID or category status conflicts with existing data.</small>}{[...row.errors, ...row.warnings].map((message, i) => <small key={i}>{message}</small>)}</td>
      </tr>)}</tbody></table></div>
      <div className="service-pagination"><button className="button secondary compact" disabled={page <= 1} onClick={() => setPage(x => x - 1)}>Previous preview page</button><span>Page {page} of {Math.max(1, Math.ceil(preview.total / 25))}</span><button className="button secondary compact" disabled={page * 25 >= preview.total} onClick={() => setPage(x => x + 1)}>Next preview page</button></div>
      <footer className="ops-form-footer"><button className="button secondary" disabled={busy} onClick={onClose}>Cancel</button><button className="button primary" disabled={busy || !selected.size} onClick={commit}>{busy ? 'Importing…' : `Import ${selected.size} selected records`}</button></footer>
    </section>}
  </div></Dialog>;
}

export default function Services({ session }) {
  const owner = session.user.roles.includes('Owner'); const branch = session.selectedBranch; const [search, setSearch] = useState(''); const q = useDebounced(search);
  const [active, setActive] = useState('true'); const [categoryId, setCategory] = useState(''); const [audience, setAudience] = useState(''); const [page, setPage] = useState(1); const [size, setSize] = useState(10);
  const [sort, setSort] = useState('name'); const [descending, setDescending] = useState(false); const [refresh, setRefresh] = useState(0); const [categories, setCategories] = useState(false); const [editing, setEditing] = useState(null); const [deleting, setDeleting] = useState(null); const [importing, setImporting] = useState(false);
  const [format, setFormat] = useState('xlsx'); const [scope, setScope] = useState('filtered'); const [busy, setBusy] = useState(false); const [error, setError] = useState(''); const [notice, setNotice] = useState('');
  const params = new URLSearchParams({ q, page, pageSize: size, sort, descending }); if (active) params.set('active', active); if (categoryId) params.set('categoryId', categoryId); if (audience) params.set('audience', audience);
  const remote = useRemote(`${root}/services?${params}`, refresh);
  const changed = () => { setRefresh(x => x + 1); setNotice('Service catalogue saved.'); setEditing(null); };
  async function state(row, restore) { setBusy(true); setError(''); try { await api(`${root}/services/${row.id}/${restore ? 'restore' : 'delete'}`, { method: 'POST', body: { version: row.version } }); setDeleting(null); changed(); } catch (e) { setError(e.message); } finally { setBusy(false); } }
  async function exportFile() {
    setBusy(true); setError(''); try {
      const query = scope === 'all' ? new URLSearchParams() : new URLSearchParams(params); ['page', 'pageSize', 'sort', 'descending'].forEach(key => query.delete(key)); query.set('format', format);
      const result = await api(`${root}/services/export?${query}`, { responseType: 'download' }); const url = URL.createObjectURL(result.blob); const anchor = document.createElement('a'); anchor.href = url; anchor.download = result.fileName; document.body.appendChild(anchor); anchor.click(); anchor.remove(); setTimeout(() => URL.revokeObjectURL(url), 1000); setNotice('Service export downloaded. JSON also includes categories without services.');
    } catch (e) { setError(e.message); } finally { setBusy(false); }
  }
  function order(key) { if (sort === key) setDescending(x => !x); else { setSort(key); setDescending(false); } setPage(1); }
  const columns = [['name', 'Name'], ['audience', 'Service for'], ['category', 'Category'], ['duration', 'Duration'], ['price', 'Price'], ['membershipPrice', 'Membership price'], ['rewardPoints', 'Reward point']];
  return <div className="services-workspace">{owner && <section className="ops-panel"><div className="service-heading"><h2>Add service</h2><Scissors size={24} /></div><ServiceForm onSaved={changed} /></section>}
    {notice && <p className="ops-notice" role="status">{notice}</p>}<ErrorBox message={error || remote.error} />
    <section className="ops-panel"><div className="service-heading"><h2>Manage services</h2><div className="service-actions"><button className="button secondary compact" onClick={() => setCategories(true)}><Eye size={16} /> View category</button>{owner && <button className="button secondary compact" onClick={() => setImporting(true)}><Upload size={16} /> Import</button>}</div></div>
      <div className="service-filters"><Autocomplete id="service-category-filter" label="Filter by category" value={categoryId} onChange={value => { setCategory(value); setPage(1); }} searchPath={`${root}/categories/search?pageSize=20`} itemPath={`${root}/categories`} placeholder="All categories · type to search" />
        <button className="text-button" onClick={() => { setCategory(''); setPage(1); }}>All categories</button>
        <div className="ops-field"><label htmlFor="service-audience">Service audience</label><select id="service-audience" value={audience} onChange={e => { setAudience(e.target.value); setPage(1); }}><option value="">All audiences</option>{['Everyone', 'Men', 'Women'].map(x => <option value={x} key={x}>{audienceLabel(x)}</option>)}</select></div>
        <div className="ops-field"><label htmlFor="service-status">Service status</label><select id="service-status" value={active} onChange={e => { setActive(e.target.value); setPage(1); }}><option value="true">Active services</option><option value="false">Deleted services</option><option value="">All services</option></select></div>
      </div>
      {owner && <div className="service-export"><div className="ops-field"><label htmlFor="service-export-format">Export format</label><select id="service-export-format" value={format} onChange={e => setFormat(e.target.value)}><option value="xlsx">Excel workbook (.xlsx)</option><option value="csv">CSV</option><option value="json">JSON migration backup</option></select></div><div className="ops-field"><label htmlFor="service-export-scope">Export scope</label><select id="service-export-scope" value={scope} onChange={e => setScope(e.target.value)}><option value="filtered">Current filters · all matching services</option><option value="all">All services and categories in branch</option></select></div><button className="button secondary compact" disabled={busy} onClick={exportFile}><Download size={16} /> {busy ? 'Working…' : 'Export'}</button></div>}
      <div className="ops-toolbar"><label className="sr-only" htmlFor="service-search">Search services</label><input id="service-search" value={search} placeholder="Search name, code or category" onChange={e => { setSearch(e.target.value); setPage(1); }} /><select aria-label="Services per page" value={size} onChange={e => { setSize(Number(e.target.value)); setPage(1); }}>{[10, 25, 50, 100].map(x => <option value={x} key={x}>{x} per page</option>)}</select></div>
      {remote.loading ? <Busy /> : <div className="ops-table-wrap" role="region" aria-label="Services table" tabIndex={0}><table className="ops-table"><thead><tr>{columns.map(([key, label]) => <th key={key} aria-sort={sort === key ? descending ? 'descending' : 'ascending' : 'none'}><button onClick={() => order(key)}>{label}<ArrowDownUp size={14} /></button></th>)}<th>Status / visibility</th>{owner && <th>Action</th>}</tr></thead><tbody>{remote.data?.items.map(row => <tr key={row.id}>
        <td><strong>{row.name}</strong><small>{row.code}</small></td><td>{audienceLabel(row.audience)}</td><td>{row.categoryName}</td><td>{row.durationMinutes} min{row.durationMinutes === 0 && <small>Set duration to schedule</small>}</td><td>{money(row.price, branch.currencyCode)}</td><td>{money(row.membershipPrice, branch.currencyCode)}</td><td>{row.rewardPoints}</td><td><Badge value={row.isActive ? 'Active' : 'Deleted'} /><small>{row.hideOnWebsite ? 'Hidden on website' : 'Website visible'}</small></td>
        {owner && <td><div className="ops-row-actions"><button disabled={busy} onClick={() => setEditing(row)}>Edit {row.name}</button>{row.isActive ? <button disabled={busy} onClick={() => setDeleting(row)}>Delete {row.name}</button> : <button disabled={busy} onClick={() => state(row, true)}>Restore {row.name}</button>}</div></td>}
      </tr>)}</tbody></table>{!remote.data?.items.length && <p className="ops-hint">No matching services. Change filters or add/import a service.</p>}</div>}
      <div className="service-pagination"><span>{remote.data?.total || 0} services · Page {page} of {Math.max(1, Math.ceil((remote.data?.total || 0) / size))}</span><button className="button secondary compact" disabled={page <= 1 || remote.loading} onClick={() => setPage(x => x - 1)}>Previous</button><button className="button secondary compact" disabled={page * size >= (remote.data?.total || 0) || remote.loading} onClick={() => setPage(x => x + 1)}>Next</button></div>
    </section>
    {categories && <Categories owner={owner} onClose={() => setCategories(false)} onChanged={() => setRefresh(x => x + 1)} />}
    {editing && <Dialog title="Edit service" wide onClose={() => setEditing(null)}><ServiceForm record={editing} onSaved={changed} onClose={() => setEditing(null)} /></Dialog>}
    {deleting && <Dialog title="Delete service" onClose={() => !busy && setDeleting(null)}><div className="ops-detail"><ErrorBox message={error} /><p>Delete <strong>{deleting.name}</strong> from the active catalogue? Existing appointments and invoices keep their saved details. You can restore this service from Deleted services.</p><footer className="ops-form-footer"><button className="button secondary" disabled={busy} onClick={() => setDeleting(null)}>Keep service</button><button className="button danger" disabled={busy} onClick={() => state(deleting, false)}>Confirm service deletion</button></footer></div></Dialog>}
    {importing && <ServiceImport branch={branch} onClose={() => setImporting(false)} onImported={result => { setImporting(false); setActive(''); setCategory(''); setAudience(''); setSearch(''); setPage(1); setRefresh(x => x + 1); setNotice(`Import complete: ${result.imported} services imported; ${result.categoriesCreated} categories created.`); }} />}
  </div>;
}
