import { cloneElement, useState } from 'react';
import { ArrowRight, ChevronLeft, ChevronRight, Pencil, Plus, Search, History, UserRoundCheck } from 'lucide-react';
import { api } from '../api.js';
import { Badge, Busy, Dialog, ErrorBox, dayLabel, localInput, money, timeLabel, useDebounced, useRemote } from './shared.jsx';

const sources = ['Walk-in', 'Phone', 'Website', 'Social media', 'Referral', 'Other'];
const text = (name, label, extra = {}) => ({ name, label, type: 'text', ...extra });
const select = (name, label, options, extra = {}) => ({ name, label, type: 'select', options, ...extra });
const number = (name, label, extra = {}) => ({ name, label, type: 'number', min: 0, ...extra });
const activeField = { name: 'isActive', label: 'Active record', type: 'checkbox' };
const definitions = {
  categories: { singular: 'category', defaults: { name: '', isActive: true }, fields: [text('name', 'Category name', { required: true, maxLength: 100 }), activeField] },
  services: {
    singular: 'service', defaults: { name: '', code: '', categoryId: '', durationMinutes: 30, price: 0, membershipPrice: 0, rewardPoints: 0, audience: 'Everyone', hideOnWebsite: false, isActive: true },
    fields: [text('name', 'Service name', { required: true, maxLength: 120 }), text('code', 'Service code', { required: true, maxLength: 30, pattern: '[A-Za-z0-9_-]+' }),
      select('categoryId', 'Category', 'categories', { required: true }), number('durationMinutes', 'Duration (minutes)', { min: 0, max: 480, required: true }),
      number('price', 'Price', { step: '0.01', max: 1000000, required: true }), number('membershipPrice', 'Membership price', { step: '0.01', max: 1000000, required: true }),
      number('rewardPoints', 'Reward points', { max: 1000000 }), select('audience', 'Service audience', ['Everyone', 'Men', 'Women']),
      { name: 'hideOnWebsite', label: 'Hide from future public booking', type: 'checkbox' }, activeField],
  },
  employees: {
    singular: 'team member', defaults: { name: '', code: '', kind: 'Provider', phone: '', email: '', department: '', speciality: '', startMinute: 540, endMinute: 1080, workingDays: '1,2,3,4,5,6', joinedOn: '', isActive: true },
    fields: [text('name', 'Full name', { required: true, maxLength: 120 }), text('code', 'Employee code', { required: true, maxLength: 30, pattern: '[A-Za-z0-9_-]+' }),
      select('kind', 'Team member type', ['Provider', 'Staff']), text('phone', 'Phone', { required: true, maxLength: 30, type: 'tel' }), text('email', 'Email', { type: 'email', maxLength: 256 }),
      text('department', 'Department', { maxLength: 80 }), text('speciality', 'Speciality', { maxLength: 120 }),
      { name: 'startMinute', label: 'Working hours start', type: 'minutes' }, { name: 'endMinute', label: 'Working hours end', type: 'minutes' },
      { name: 'workingDays', label: 'Working days', type: 'days' }, text('joinedOn', 'Joining date', { type: 'date' }), activeField],
  },
  clients: {
    singular: 'client', defaults: { name: '', phone: '', email: '', address: '', gender: 'Unspecified', source: 'Walk-in', dateOfBirth: '', anniversary: '', notes: '', isActive: true },
    fields: [text('name', 'Client name', { required: true, maxLength: 120 }), text('phone', 'Phone', { required: true, maxLength: 30, type: 'tel' }), text('email', 'Email', { type: 'email', maxLength: 256 }),
      select('gender', 'Gender', ['Unspecified', 'Male', 'Female', 'Other']), select('source', 'Source', sources), text('dateOfBirth', 'Date of birth', { type: 'date' }), text('anniversary', 'Anniversary', { type: 'date' }),
      text('address', 'Address', { maxLength: 500 }), text('notes', 'Client notes', { type: 'textarea', maxLength: 2000 }), activeField],
  },
  enquiries: {
    singular: 'enquiry', defaults: { name: '', phone: '', email: '', subject: '', followUpOn: '', temperature: 'Warm', status: 'Pending', source: 'Phone', response: '', assignedEmployeeId: '', clientId: null },
    fields: [text('name', 'Client name', { required: true, maxLength: 120 }), text('phone', 'Phone', { required: true, maxLength: 30, type: 'tel' }), text('email', 'Email', { type: 'email', maxLength: 256 }),
      text('subject', 'Enquiry about', { required: true, maxLength: 300 }), text('followUpOn', 'Follow-up date', { type: 'date', required: true }),
      select('temperature', 'Lead temperature', ['Hot', 'Warm', 'Cold']), select('status', 'Lead status', ['Pending', 'Closed', 'Converted']), select('source', 'Source', sources),
      select('assignedEmployeeId', 'Representative', 'employees'), text('response', 'Response / follow-up notes', { type: 'textarea', maxLength: 2000 })],
  },
};

export function minutesText(minutes) { return `${String(Math.floor(minutes / 60)).padStart(2, '0')}:${String(minutes % 60).padStart(2, '0')}`; }
export function RecordForm({ kind, record, lookups, onClose, onSaved }) {
  const definition = definitions[kind];
  const [form, setForm] = useState({ ...definition.defaults, ...record });
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [fieldErrors, setFieldErrors] = useState({});
  function set(name, value) { setForm(old => ({ ...old, [name]: value })); setFieldErrors(old => ({ ...old, [name]: undefined })); }
  async function submit(event) {
    event.preventDefault(); setBusy(true); setError(''); setFieldErrors({});
    const body = { ...form };
    for (const field of definition.fields) {
      if (field.type === 'number' || field.type === 'minutes') body[field.name] = Number(form[field.name]);
      if (field.type === 'date' && !body[field.name]) body[field.name] = null;
    }
    if (kind === 'enquiries') body.assignedEmployeeId ||= null;
    try { await api(`/operations/${kind}${record?.id ? `/${record.id}` : ''}`, { method: record?.id ? 'PUT' : 'POST', body }); onSaved(); }
    catch (error) { setError(error.message); setFieldErrors(error.fieldErrors || {}); } finally { setBusy(false); }
  }
  return <Dialog title={`${record?.id ? 'Edit' : 'Add'} ${definition.singular}`} onClose={() => !busy && onClose()} wide>
    <form className="ops-form" onSubmit={submit}><ErrorBox message={error} errors={Object.fromEntries(Object.entries(fieldErrors).filter(([, value]) => value))} fieldPrefix="record-" /><fieldset disabled={busy}><div className="ops-form-grid">
      {definition.fields.map(field => {
        const id = `record-${field.name}`;
        const value = form[field.name] ?? '';
        if (field.type === 'checkbox') return <label className="ops-check" key={id}><input type="checkbox" checked={Boolean(value)} onChange={event => set(field.name, event.target.checked)} />{field.label}</label>;
        if (field.type === 'days') return <fieldset className="ops-days-field" key={id}><legend>{field.label}</legend><div className="ops-weekdays">{['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun'].map((day, index) => {
          const dayId = String(index + 1); const chosen = value.split(',').includes(dayId);
          return <label key={day}><input type="checkbox" checked={chosen} onChange={() => set(field.name, (chosen ? value.split(',').filter(x => x !== dayId) : [...value.split(',').filter(Boolean), dayId]).sort().join(','))} /><span>{day}</span></label>;
        })}</div></fieldset>;
        let control;
        if (field.type === 'select') {
          const options = typeof field.options === 'string' ? (lookups[field.options] || []).filter(x => x.isActive || x.id === value).map(x => ({ value: x.id, label: x.name })) : field.options.map(x => ({ value: x, label: x }));
          control = <select id={id} value={value} required={field.required} disabled={field.name === 'status' && record?.status === 'Converted'} onChange={event => set(field.name, event.target.value)}>
            {typeof field.options === 'string' && <option value="">{field.required ? 'Select an option' : 'Unassigned'}</option>}
            {options.filter(x => !(field.name === 'status' && x.value === 'Converted' && record?.status !== 'Converted')).map(option => <option value={option.value} key={option.value}>{option.label}</option>)}
          </select>;
        } else if (field.type === 'minutes') control = <input id={id} type="time" required value={minutesText(value)} onChange={event => { const [hours, minutes] = event.target.value.split(':').map(Number); set(field.name, hours * 60 + minutes); }} />;
        else if (field.type === 'textarea') control = <textarea id={id} rows={3} maxLength={field.maxLength} value={value} onChange={event => set(field.name, event.target.value)} />;
        else control = <input id={id} type={field.type} value={value} min={field.min} max={field.max} step={field.step} maxLength={field.maxLength} pattern={field.pattern} required={field.required} onChange={event => set(field.name, event.target.value)} />;
        return <div className={`ops-field ${field.type === 'textarea' ? 'full-width' : ''}`} key={id}><label htmlFor={id}>{field.label}{field.required && <span aria-hidden="true"> *</span>}</label>{cloneElement(control, { 'aria-invalid': Boolean(fieldErrors[field.name]), 'aria-describedby': fieldErrors[field.name] ? `${id}-error` : undefined })}{fieldErrors[field.name] && <p className="ops-field-error" id={`${id}-error`}>{fieldErrors[field.name][0]}</p>}</div>;
      })}
    </div></fieldset><footer className="ops-form-footer"><button type="button" className="button secondary" onClick={onClose} disabled={busy}>Cancel</button><button className="button primary" disabled={busy}>{busy ? 'Saving…' : `Save ${definition.singular}`}</button></footer></form>
  </Dialog>;
}

function ClientHistory({ record, branch, onClose }) {
  const { data, loading, error } = useRemote(`/operations/clients/${record.id}/history`);
  return <Dialog title={`${record.name} · history`} onClose={onClose} wide><div className="ops-detail"><ErrorBox message={error} />{loading && <Busy />}{data && <>
    <p className="muted">{record.phone} · {record.email || 'No email recorded'}</p><h3>Appointments</h3>
    {data.appointments.length === 0 && <p className="muted">No appointments yet.</p>}
    {data.appointments.map(item => <article className="ops-history" key={item.id}><strong>{dayLabel(localInput(item.startsAtUtc, branch.timeZoneId).slice(0, 10))} · {timeLabel(item.startsAtUtc, branch.timeZoneId)}</strong><Badge value={item.status} /><p>{item.items.map(x => x.serviceName).join(', ')} · {money(item.total, branch.currencyCode)}</p></article>)}
    <h3>Linked enquiries</h3>{data.enquiries.length === 0 && <p className="muted">No linked enquiries.</p>}{data.enquiries.map(item => <article className="ops-history" key={item.id}><strong>{item.subject}</strong><Badge value={item.status} /><p>Follow-up {dayLabel(item.followUpOn)}</p></article>)}
    <a className="button secondary" href={`#/workspace/billing?client=${record.id}`}>Invoices, payments & balances</a>
    <p className="ops-hint">Most recent 100 records per section. Loyalty history will arrive in a later phase.</p>
  </>}</div></Dialog>;
}

export default function Catalogue({ kind, session }) {
  const [tab, setTab] = useState('services');
  const resource = kind === 'services' ? tab : kind;
  return <>{kind === 'services' && <div className="ops-tabs" role="group" aria-label="Service catalogue view">{['services', 'categories'].map(value => <button key={value} aria-pressed={tab === value} className={tab === value ? 'selected' : ''} onClick={() => setTab(value)}>{value === 'services' ? 'Services' : 'Categories'}</button>)}</div>}
    <RecordList key={`${resource}-${session.selectedBranch.id}`} kind={resource} session={session} /></>;
}

function EnquiryDetail({ id, onClose }) {
  const remote = useRemote(`/operations/enquiries/${encodeURIComponent(id)}`);
  const row = remote.data;
  return <Dialog title="Enquiry details" onClose={onClose}><div className="ops-detail"><ErrorBox message={remote.error}/>{remote.loading && <Busy/>}{row && <><h3>{row.subject}</h3><p>{row.name} · {row.phone}</p><Badge value={row.status}/><p>Follow-up: {dayLabel(row.followUpOn)}</p><p>Source: {row.source}</p><p>{row.response || 'No response recorded.'}</p>{row.clientId ? <a className="button secondary" href={`#/workspace/clients?profile=${row.clientId}`}>View linked client</a> : <p>No explicitly linked client.</p>}<p className="ops-hint">This enquiry is related through its saved client ID. It is not attributed to the provider of a completed service.</p></>}</div></Dialog>;
}

function RecordList({ kind, session }) {
  const [enquiryDetail, setEnquiryDetail] = useState(() => kind === 'enquiries' ? new URLSearchParams(window.location.hash.split('?')[1] || '').get('enquiry') : null);
  function closeEnquiry() { setEnquiryDetail(null); window.history.replaceState(null, '', '#/workspace/enquiries'); }
  const [q, setQ] = useState(''); const [filter, setFilter] = useState(''); const [heat, setHeat] = useState('');
  const [page, setPage] = useState(1); const [refresh, setRefresh] = useState(0); const [editing, setEditing] = useState(null); const [history, setHistory] = useState(null);
  const [error, setError] = useState(''); const [notice, setNotice] = useState(''); const [convertedClient, setConvertedClient] = useState(null); const [converting, setConverting] = useState(null);
  const search = useDebounced(q);
  const params = new URLSearchParams({ q: search, page: String(page), pageSize: '25' });
  if (kind === 'enquiries') { if (filter) params.set('status', filter); if (heat) params.set('temperature', heat); }
  else if (kind === 'employees') { if (filter) params.set('kind', filter); }
  else if (filter) params.set('active', filter);
  const remote = useRemote(`/operations/${kind}${kind === 'categories' ? '' : `?${params}`}`, refresh);
  const lookup = useRemote('/operations/lookups', refresh);
  const items = Array.isArray(remote.data) ? remote.data : remote.data?.items || [];
  const total = Array.isArray(remote.data) ? remote.data.length : remote.data?.total || 0;
  const editable = ['clients', 'enquiries'].includes(kind) || session.user.roles.includes('Owner');
  const categoryView = kind === 'categories';
  async function convert(item) {
    setConverting(item.id); setError(''); setNotice('');
    try { const result = await api(`/operations/enquiries/${item.id}/convert`, { method: 'POST', body: { version: item.version } }); setNotice(`Converted into client ${result.client.name}.`); setConvertedClient(result.client.id); setRefresh(old => old + 1); }
    catch (error) { setError(error.message); } finally { setConverting(null); }
  }
  function saved() { setEditing(null); setNotice('Changes saved.'); setConvertedClient(null); setRefresh(old => old + 1); }
  return <section className="ops-panel"><div className="ops-toolbar"><div className="ops-search"><Search size={16} /><input aria-label={`Search ${kind}`} value={q} placeholder={`Search ${kind}…`} onChange={event => { setQ(event.target.value); setPage(1); }} /></div>
    {!categoryView && <select aria-label={`Filter ${kind}`} value={filter} onChange={event => { setFilter(event.target.value); setPage(1); }}><option value="">{kind === 'enquiries' ? 'All statuses' : kind === 'employees' ? 'Providers & staff' : 'All records'}</option>{(kind === 'enquiries' ? ['Pending', 'Converted', 'Closed'] : kind === 'employees' ? ['Provider', 'Staff'] : ['true', 'false']).map(value => <option key={value} value={value}>{value === 'true' ? 'Active' : value === 'false' ? 'Archived' : value}</option>)}</select>}
    {kind === 'enquiries' && <select aria-label="Lead temperature filter" value={heat} onChange={event => { setHeat(event.target.value); setPage(1); }}><option value="">All temperatures</option>{['Hot', 'Warm', 'Cold'].map(x => <option key={x}>{x}</option>)}</select>}
    <button className="button secondary compact" onClick={() => setRefresh(old => old + 1)}>Refresh</button>
    {editable && <button className="button primary compact" disabled={!lookup.data} onClick={() => { setError(''); setEditing({}); }}><Plus size={16} /> Add {definitions[kind].singular}</button>}
  </div>
  {!editable && <p className="ops-hint">You can view these records. Owners manage the service catalogue and team.</p>}
  <ErrorBox message={error || remote.error || lookup.error} />{notice && <div className="ops-notice" role="status">{notice}{convertedClient && <a href={`#/workspace/appointments?client=${convertedClient}`}>Book appointment <ArrowRight size={14} /></a>}</div>}
  {remote.loading ? <Busy /> : items.length === 0 ? <div className="ops-empty"><Search size={28} /><h2>No matching records</h2><p>Try a different filter or add your first {definitions[kind].singular}.</p></div> : <div className="ops-table-wrap" role="region" aria-label="Records table" tabIndex={0}><table className="ops-table"><thead><tr><th>{kind === 'enquiries' ? 'Contact / enquiry' : 'Name'}</th>{kind === 'services' ? <><th>Category</th><th>Duration</th><th>Price</th></> : kind === 'employees' ? <><th>Type</th><th>Contact</th><th>Working hours</th></> : kind === 'clients' ? <><th>Contact</th><th>Source</th></> : kind === 'enquiries' ? <><th>Follow-up</th><th>Temperature</th><th>Representative</th></> : null}<th>Status</th><th>Actions</th></tr></thead><tbody>
    {items.filter(item => !categoryView || !search || item.name.toLowerCase().includes(search.toLowerCase())).map(item => <tr key={item.id}><td><strong>{item.name}</strong><small>{item.code || (kind === 'enquiries' ? `${item.phone} · ${item.subject}` : item.email)}</small></td>
      {kind === 'services' ? <><td>{item.categoryName}</td><td>{item.durationMinutes} min</td><td>{money(item.price, session.selectedBranch.currencyCode)}<small>Member {money(item.membershipPrice, session.selectedBranch.currencyCode)}</small></td></> : kind === 'employees' ? <><td>{item.kind}<small>{item.speciality || item.department}</small></td><td>{item.phone}</td><td>{minutesText(item.startMinute)} – {minutesText(item.endMinute)}<small>{item.workingDays.split(',').map(x => ['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun'][Number(x) - 1]).join(', ')}</small></td></> : kind === 'clients' ? <><td>{item.phone}<small>{item.gender}</small></td><td>{item.source}</td></> : kind === 'enquiries' ? <><td>{dayLabel(item.followUpOn)}</td><td><Badge value={item.temperature} /></td><td>{item.assignedEmployeeName || 'Unassigned'}</td></> : null}
      <td><Badge value={kind === 'enquiries' ? item.status : item.isActive ? 'Active' : 'Archived'} /></td><td><div className="ops-row-actions">{editable && <button aria-label={`Edit ${item.name}`} onClick={() => setEditing(item)}><Pencil size={14} /> Edit</button>}{kind === 'clients' && <><button aria-label={`History for ${item.name}`} onClick={() => setHistory(item)}><History size={14} /> History</button>{item.isActive && <a href={`#/workspace/appointments?client=${item.id}`}>Book <ArrowRight size={13} /></a>}</>}{kind === 'enquiries' && <button onClick={() => setEnquiryDetail(item.id)}>View enquiry</button>}{kind === 'enquiries' && item.status === 'Pending' && <button onClick={() => convert(item)} disabled={converting === item.id}><UserRoundCheck size={14} />{converting === item.id ? 'Converting…' : 'Convert to client'}</button>}</div></td></tr>)}
  </tbody></table></div>}
  <footer className="ops-pagination"><span>{total} {kind}{!categoryView && ` · Page ${page} of ${Math.max(1, Math.ceil(total / 25))}`}</span>{!categoryView && <div><button aria-label="Previous page" disabled={page === 1} onClick={() => setPage(page - 1)}><ChevronLeft size={16} /></button><button aria-label="Next page" disabled={page * 25 >= total} onClick={() => setPage(page + 1)}><ChevronRight size={16} /></button></div>}</footer>
  {editing && <RecordForm key={editing.id || 'new'} kind={kind} record={editing} lookups={lookup.data || {}} onClose={() => setEditing(null)} onSaved={saved} />}
  {enquiryDetail && <EnquiryDetail id={enquiryDetail} onClose={closeEnquiry}/>}
  {history && <ClientHistory record={history} branch={session.selectedBranch} onClose={() => setHistory(null)} />}
  </section>;
}
