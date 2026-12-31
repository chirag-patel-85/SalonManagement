import { useState } from 'react';
import { api } from '../api.js';
import Autocomplete from '../components/Autocomplete.jsx';
import { ErrorBox } from '../operations/shared.jsx';

export const sourceKey = value => value ? btoa(String.fromCharCode(...new TextEncoder().encode(value))).replaceAll('+', '-').replaceAll('/', '_').replaceAll('=', '') : '';
const defaults = { name: '', phone: '', dateOfBirth: '', anniversary: '', gender: 'Unspecified', email: '', source: 'Walk-in', address: '', notes: '', assignedEmployeeId: '' };
export default function ClientForm({ record, onSaved, onClose, onBusy }) {
  const [form, setForm] = useState(() => ({ ...defaults, ...record })); const [busy, setBusy] = useState(false); const [error, setError] = useState(''); const [errors, setErrors] = useState({});
  const prefix = record ? 'edit-client-' : 'new-client-'; const set = (key, value) => setForm(old => ({ ...old, [key]: value }));
  const fields = [['name', 'Client name', 'text', true, 120], ['phone', 'Contact', 'tel', true, 30], ['dateOfBirth', 'Date of birth', 'date'], ['anniversary', 'Anniversary', 'date'], ['email', 'Email', 'email', false, 256], ['address', 'Address', 'text', false, 500]];
  async function save(event) {
    event.preventDefault(); setBusy(true); onBusy(true); setError(''); setErrors({});
    try { const item = await api(`/operations/clients${record ? `/${record.id}` : ''}`, { method: record ? 'PUT' : 'POST', body: { name: form.name, phone: form.phone, dateOfBirth: form.dateOfBirth || null, anniversary: form.anniversary || null, gender: form.gender, email: form.email, source: form.source || 'Walk-in', address: form.address, notes: form.notes, assignedEmployeeId: form.assignedEmployeeId || null, version: record?.version, isActive: record?.isActive ?? true } }); onSaved(item); }
    catch (error) { setError(error.message); setErrors(error.fieldErrors || {}); } finally { setBusy(false); onBusy(false); }
  }
  return <form onSubmit={save}><ErrorBox message={error} errors={errors} fieldPrefix={prefix} /><fieldset disabled={busy}><div className="client-form-grid">{fields.map(([key, label, type, required, maxLength]) => <div className="ops-field" key={key}><label htmlFor={prefix + key}>{label}{required ? ' *' : ''}</label><input id={prefix + key} type={type} required={required} maxLength={maxLength} value={form[key] || ''} aria-invalid={!!errors[key]} aria-describedby={errors[key] ? prefix + key + '-error' : undefined} onChange={e => set(key, e.target.value)} />{errors[key] && <p className="ops-field-error" id={prefix + key + '-error'}>{errors[key][0]}</p>}</div>)}
    <div className="ops-field"><label htmlFor={prefix + 'gender'}>Gender</label><select id={prefix + 'gender'} value={form.gender} onChange={e => set('gender', e.target.value)}>{['Unspecified', 'Male', 'Female', 'Other'].map(x => <option key={x}>{x}</option>)}</select></div>
    <Autocomplete id={prefix + 'source'} label="Source of client" value={sourceKey(form.source)} onChange={(_, item) => set('source', item?.name || '')} searchPath="/operations/client-sources?pageSize=20" itemPath="/operations/client-sources" />
    <Autocomplete id={prefix + 'assignedEmployeeId'} label="Assigned to" value={form.assignedEmployeeId || ''} onChange={value => set('assignedEmployeeId', value)} searchPath="/operations/employees?active=true&pageSize=20" itemPath="/operations/employees" secondary={item => item.kind === 'Provider' ? 'Service provider' : 'Staff'} />
    <div className="ops-field client-wide"><label htmlFor={prefix + 'notes'}>Notes</label><textarea id={prefix + 'notes'} rows={3} maxLength={2000} value={form.notes} onChange={e => set('notes', e.target.value)} /></div></div><p className="ops-hint">Contact numbers support 7–15 digits with common formatting. An unselected source defaults to Walk-in. Imported visit and points summaries are retained separately.</p><footer className="ops-form-footer"><button type="button" className="button secondary" onClick={onClose}>Close</button><button className="button primary">{busy ? 'Saving…' : record ? 'Save client' : 'Add new client'}</button></footer></fieldset></form>;
}
