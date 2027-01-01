import { useRef, useState } from 'react';
import { CalendarDays, Check, ChevronLeft, ChevronRight, Clock, Plus, Trash2 } from 'lucide-react';
import { api } from '../api.js';
import { Badge, Busy, Dialog, ErrorBox, branchToday, dateShift, dayLabel, localInput, money, timeLabel, useDebounced, useRemote, zonedIso } from './shared.jsx';

function rangeFor(date, mode) {
  if (mode === 'day' || mode === 'list') return { from: date, to: dateShift(date, mode === 'list' ? 7 : 1) };
  if (mode === 'week') {
    const day = new Date(`${date}T12:00:00Z`).getUTCDay(); const from = dateShift(date, -(day === 0 ? 6 : day - 1));
    return { from, to: dateShift(from, 7) };
  }
  const first = date.slice(0, 8) + '01'; const weekday = new Date(`${first}T12:00:00Z`).getUTCDay();
  const from = dateShift(first, -(weekday === 0 ? 6 : weekday - 1)); return { from, to: dateShift(from, 42) };
}

export function BookingForm({ record, initialClient, date, branch, lookups, onClose, onSaved }) {
  const [clientId, setClientId] = useState(record?.clientId || initialClient || '');
  const [search, setSearch] = useState(''); const query = useDebounced(search);
  const clients = useRemote(`/operations/clients?active=true&pageSize=100&q=${encodeURIComponent(query)}`);
  const selected = useRemote(clientId ? `/operations/clients/${clientId}` : '/operations/clients?active=true&pageSize=1');
  const [items, setItems] = useState(record?.items.map(item => ({ serviceId: item.serviceId, providerId: item.providerId, startsAt: localInput(item.startsAtUtc, branch.timeZoneId) })) || [{ serviceId: '', providerId: '', startsAt: `${date}T10:00` }]);
  const [source, setSource] = useState(record?.source || 'Phone'); const [notes, setNotes] = useState(record?.notes || '');
  const [requestId] = useState(record?.requestId || crypto.randomUUID()); const [busy, setBusy] = useState(false); const [error, setError] = useState(''); const [notice, setNotice] = useState('');
  const form = useRef();
  const services = (lookups.services || []).filter(x => x.isActive && (lookups.categories || []).some(c => c.id === x.categoryId && c.isActive));
  const providers = (lookups.employees || []).filter(x => x.isActive && x.kind === 'Provider');
  const choices = [...(clients.data?.items || [])];
  if (selected.data?.id && !choices.some(x => x.id === selected.data.id)) choices.unshift(selected.data);
  function change(index, key, value) { setNotice(''); setItems(previous => previous.map((item, position) => position === index ? { ...item, [key]: value } : item)); }
  async function submit(event, checkOnly = false) {
    event.preventDefault(); if (!form.current.reportValidity()) return;
    setBusy(true); setError(''); setNotice('');
    try {
      const body = { clientId, requestId, source, notes, version: record?.version, items: items.map(item => ({ ...item, startsAt: zonedIso(item.startsAt, branch.timeZoneId) })) };
      const path = checkOnly ? `/operations/appointments/check${record ? `?excludeId=${record.id}` : ''}` : `/operations/appointments${record ? `/${record.id}` : ''}`;
      const result = await api(path, { method: record && !checkOnly ? 'PUT' : 'POST', body });
      if (checkOnly) setNotice(result.message); else onSaved(result);
    } catch (error) { setError(error.message); } finally { setBusy(false); }
  }
  function addService() {
    const last = items[items.length - 1];
    const minutes = services.find(x => x.id === last.serviceId)?.durationMinutes || 30;
    const next = new Date(Date.parse(`${last.startsAt}:00Z`) + minutes * 60000).toISOString().slice(0, 16);
    setItems(previous => [...previous, { serviceId: '', providerId: last.providerId, startsAt: next }]); setNotice('');
  }
  return <Dialog title={record ? 'Reschedule appointment' : 'New appointment'} onClose={() => !busy && onClose()} wide><form className="ops-form" ref={form} onSubmit={submit}>
    <ErrorBox message={error || clients.error} />{notice && <p className="ops-notice" role="status"><Check size={16} />{notice}</p>}
    <p className="ops-hint">Times are in {branch.timeZoneId}. Durations and prices come from the service catalogue. No payment is collected here.</p>
    <fieldset disabled={busy}><div className="ops-form-grid"><div className="ops-field"><label htmlFor="booking-search">Find client by name or phone</label><input id="booking-search" value={search} onChange={event => setSearch(event.target.value)} placeholder="Search your client directory" /></div>
      <div className="ops-field"><label htmlFor="booking-client">Client *</label><select id="booking-client" required value={clientId} onChange={event => { setClientId(event.target.value); setNotice(''); }}><option value="">Select a client</option>{choices.map(client => <option key={client.id} value={client.id}>{client.name} · {client.phone}</option>)}</select></div></div>
    {!clients.loading && choices.length === 0 && <p className="ops-hint">No matching clients. Add a client from the Clients screen before booking.</p>}
    <div className="booking-lines">{items.map((item, index) => <div className="booking-line" key={index}><strong className="booking-line-number">{String(index + 1).padStart(2, '0')}</strong>
      <div className="ops-field"><label htmlFor={`booking-service-${index}`}>Service *</label><select id={`booking-service-${index}`} required value={item.serviceId} onChange={event => change(index, 'serviceId', event.target.value)}><option value="">Select service</option>{services.map(service => <option key={service.id} value={service.id}>{service.name} · {service.durationMinutes} min · {money(service.price, branch.currencyCode)}</option>)}</select></div>
      <div className="ops-field"><label htmlFor={`booking-provider-${index}`}>Provider *</label><select id={`booking-provider-${index}`} required value={item.providerId} onChange={event => change(index, 'providerId', event.target.value)}><option value="">Select provider</option>{providers.map(provider => <option key={provider.id} value={provider.id}>{provider.name}</option>)}</select></div>
      <div className="ops-field"><label htmlFor={`booking-time-${index}`}>Start date & time *</label><input id={`booking-time-${index}`} type="datetime-local" required value={item.startsAt} onChange={event => change(index, 'startsAt', event.target.value)} /></div>
      <button type="button" className="icon-button remove-line" aria-label={`Remove service ${index + 1}`} disabled={items.length === 1} onClick={() => { setItems(previous => previous.filter((_, position) => index !== position)); setNotice(''); }}><Trash2 size={16} /></button>
    </div>)}</div>
    <button type="button" className="text-button" disabled={items.length >= 20 || !items[items.length - 1].startsAt} onClick={addService}><Plus size={16} /> Add another service</button>
    <div className="ops-form-grid"><div className="ops-field"><label htmlFor="booking-source">Booking source</label><select id="booking-source" value={source} onChange={event => setSource(event.target.value)}>{['Phone', 'Walk-in', 'Website', 'Referral', 'Other'].map(x => <option key={x}>{x}</option>)}</select></div>
      <div className="booking-estimate"><span>Service estimate</span><strong>{money(items.reduce((total, item) => total + Number(services.find(x => x.id === item.serviceId)?.price || 0), 0), branch.currencyCode)}</strong></div>
      <div className="ops-field full-width"><label htmlFor="booking-notes">Appointment notes</label><textarea id="booking-notes" rows={3} maxLength={2000} value={notes} onChange={event => setNotes(event.target.value)} /></div></div>
    </fieldset><footer className="ops-form-footer"><button type="button" className="button secondary" disabled={busy} onClick={onClose}>Cancel</button><button type="button" className="button secondary" disabled={busy} onClick={event => submit(event, true)}>Check availability</button><button className="button primary" disabled={busy}>{busy ? 'Checking…' : record ? 'Save appointment' : 'Book appointment'}</button></footer>
  </form></Dialog>;
}

function AppointmentDetail({ appointment, branch, onClose, onEdit, onChanged }) {
  const [busy, setBusy] = useState(false); const [error, setError] = useState('');
  async function status(value) {
    setBusy(true); setError('');
    try { await api(`/operations/appointments/${appointment.id}/status`, { method: 'POST', body: { status: value, version: appointment.version } }); onChanged(); }
    catch (error) { setError(error.message); } finally { setBusy(false); }
  }
  return <Dialog title={appointment.clientName} onClose={() => !busy && onClose()} wide><div className="ops-detail"><ErrorBox message={error} /><div className="appointment-title"><Badge value={appointment.status} /><span>{appointment.clientPhone}</span><strong>{money(appointment.total, branch.currencyCode)}</strong></div>
    <p className="ops-hint">{appointment.source} · Times in {branch.timeZoneId}. Prices are saved booking estimates, not issued invoices.</p>
    {appointment.items.map(item => <article className="appointment-service" key={item.id}><CalendarDays size={20} /><div><strong>{item.serviceName}</strong><p>{item.providerName} · {dayLabel(localInput(item.startsAtUtc, branch.timeZoneId).slice(0, 10))}</p><p>{timeLabel(item.startsAtUtc, branch.timeZoneId)} – {timeLabel(item.endsAtUtc, branch.timeZoneId)} · {item.durationMinutes} minutes</p></div><strong>{money(item.price, branch.currencyCode)}</strong></article>)}
    {appointment.notes && <p className="appointment-notes">{appointment.notes}</p>}
    <footer className="ops-form-footer">{appointment.status === 'Completed' && <a className="button primary" href={`#/workspace/billing?appointment=${appointment.id}`}>Create invoice</a>}{appointment.status === 'Pending' && <><button className="button secondary" onClick={onEdit} disabled={busy}>Edit / reschedule</button><button className="button primary" onClick={() => status('CheckedIn')} disabled={busy}>Check in</button></>}{appointment.status === 'CheckedIn' && <button className="button primary" onClick={() => status('Completed')} disabled={busy}>Complete appointment</button>}{['Pending', 'CheckedIn'].includes(appointment.status) && <button className="button danger" onClick={() => status('Cancelled')} disabled={busy}>Cancel appointment</button>}</footer>
  </div></Dialog>;
}

function LinkedAppointment({ id, branch, onClose, onEdit, onChanged }) {
  const remote = useRemote(`/operations/appointments/${encodeURIComponent(id)}`);
  return remote.data ? <AppointmentDetail appointment={remote.data} branch={branch} onClose={onClose} onEdit={() => onEdit(remote.data)} onChanged={onChanged}/> : <Dialog title="Linked appointment" onClose={onClose}><ErrorBox message={remote.error}/>{remote.loading && <Busy/>}</Dialog>;
}

export default function Bookings({ session, calendar = false }) {
  const branch = session.selectedBranch; const [date, setDate] = useState(branchToday(branch.timeZoneId)); const [mode, setMode] = useState(calendar ? 'week' : 'list');
  const [provider, setProvider] = useState(''); const [status, setStatus] = useState(''); const [refresh, setRefresh] = useState(0); const [detail, setDetail] = useState(null);
  const [linkedAppointment,setLinkedAppointment] = useState(() => new URLSearchParams(window.location.hash.split('?')[1] || '').get('appointment'));
  function closeLinkedAppointment() { setLinkedAppointment(null); window.history.replaceState(null,'',window.location.hash.split('?')[0]); }
  const initialClient = new URLSearchParams(window.location.hash.split('?')[1] || '').get('client');
  const [editing, setEditing] = useState(initialClient ? {} : null); const [notice, setNotice] = useState('');
  const range = rangeFor(date, mode); const params = new URLSearchParams({ ...range });
  if (provider) params.set('providerId', provider); if (status) params.set('status', status);
  const remote = useRemote(`/operations/${calendar ? 'calendar' : 'appointments'}?${params}`, refresh);
  const lookup = useRemote('/operations/lookups', refresh);
  const appointments = remote.data?.items || [];
  const providers = (lookup.data?.employees || []).filter(x => x.kind === 'Provider' && (x.isActive || appointments.some(a => a.items.some(i => i.providerId === x.id))));
  function move(direction) {
    if (mode === 'month') { const next = new Date(`${date.slice(0, 8)}01T12:00:00Z`); next.setUTCMonth(next.getUTCMonth() + direction); setDate(next.toISOString().slice(0, 10)); }
    else setDate(dateShift(date, direction * (mode === 'week' || mode === 'list' ? 7 : 1)));
  }
  function closeBooking() {
    setEditing(null);
    if (initialClient) window.history.replaceState(null, '', window.location.hash.split('?')[0]);
  }
  function changed() { closeLinkedAppointment(); closeBooking(); setDetail(null); setNotice('Appointment saved.'); setRefresh(old => old + 1); }
  const events = appointments.flatMap(appointment => appointment.items.filter(item => !provider || item.providerId === provider).map(item => ({ ...item, appointment })));
  function eventCard(item, compact = false) { return <button className={`calendar-event status-${item.appointment.status.toLowerCase()} ${compact ? 'compact-event' : ''}`} key={item.id} onClick={() => setDetail(item.appointment)}><span>{timeLabel(item.startsAtUtc, branch.timeZoneId)}{!compact && ` – ${timeLabel(item.endsAtUtc, branch.timeZoneId)}`}</span><strong>{item.appointment.clientName}</strong>{!compact && <small>{item.serviceName} · {item.providerName}</small>}<Badge value={item.appointment.status} /></button>; }
  return <section className="ops-panel booking-panel"><div className="ops-toolbar"><div className="calendar-nav"><button className="icon-button" aria-label="Previous period" onClick={() => move(-1)}><ChevronLeft size={18} /></button><button className="button secondary compact" onClick={() => setDate(branchToday(branch.timeZoneId))}>Today</button><button className="icon-button" aria-label="Next period" onClick={() => move(1)}><ChevronRight size={18} /></button></div>
    <label className="sr-only" htmlFor="calendar-date">Calendar date</label><input id="calendar-date" type="date" value={date} onChange={event => event.target.value && setDate(event.target.value)} />
    <select aria-label="Filter by provider" value={provider} onChange={event => setProvider(event.target.value)}><option value="">All providers</option>{providers.map(item => <option value={item.id} key={item.id}>{item.name}</option>)}</select>
    <select aria-label="Appointment status filter" value={status} onChange={event => setStatus(event.target.value)}><option value="">All statuses</option>{['Pending', 'CheckedIn', 'Completed', 'Cancelled'].map(x => <option key={x} value={x}>{x === 'CheckedIn' ? 'Checked in' : x}</option>)}</select>
    <button className="button primary compact" disabled={!lookup.data} onClick={() => setEditing({})}><Plus size={16} /> New appointment</button></div>
    <div className="calendar-subheader"><div><h2>{mode === 'month' ? dayLabel(date, { month: 'long', year: 'numeric', day: undefined }) : `${dayLabel(range.from)}${mode === 'day' ? '' : ` – ${dayLabel(dateShift(range.to, -1))}`}`}</h2><p>{branch.timeZoneId} · {appointments.length} appointments</p></div><div className="ops-tabs" role="group" aria-label="Calendar view">{['list', 'day', 'week', 'month'].map(value => <button key={value} aria-pressed={mode === value} className={mode === value ? 'selected' : ''} onClick={() => setMode(value)}>{value[0].toUpperCase() + value.slice(1)}</button>)}</div></div>
    <ErrorBox message={remote.error || lookup.error} />{notice && <p className="ops-notice" role="status">{notice}</p>}
    {remote.loading ? <Busy /> : mode === 'list' ? appointments.length === 0 ? <div className="ops-empty"><CalendarDays size={30} /><h2>A little room in the schedule</h2><p>No appointments in this range. Add one to get started.</p></div> : <div className="ops-table-wrap" role="region" aria-label="Records table" tabIndex={0}><table className="ops-table"><thead><tr><th>Client</th><th>When</th><th>Services / providers</th><th>Estimate</th><th>Status</th><th>Action</th></tr></thead><tbody>{appointments.map(appointment => <tr key={appointment.id}><td><strong>{appointment.clientName}</strong><small>{appointment.clientPhone}</small></td><td>{dayLabel(localInput(appointment.startsAtUtc, branch.timeZoneId).slice(0, 10))}<small>{timeLabel(appointment.startsAtUtc, branch.timeZoneId)} – {timeLabel(appointment.endsAtUtc, branch.timeZoneId)}</small></td><td>{appointment.items.map(item => <span className="service-summary" key={item.id}>{item.serviceName}<small>{item.providerName}</small></span>)}</td><td>{money(appointment.total, branch.currencyCode)}</td><td><Badge value={appointment.status} /></td><td><button className="text-button" onClick={() => setDetail(appointment)}>View appointment</button></td></tr>)}</tbody></table></div>
    : mode === 'day' ? <div className="calendar-day-grid">{providers.filter(item => !provider || item.id === provider).map(person => <section className="provider-column" key={person.id}><header><span className="provider-avatar">{person.name[0]}</span><strong>{person.name}</strong></header><div>{events.filter(item => item.providerId === person.id && localInput(item.startsAtUtc, branch.timeZoneId).slice(0, 10) === date).map(item => eventCard(item))}</div><span className="provider-free"><Clock size={13} /> Unlisted times remain subject to working hours</span></section>)}{providers.length === 0 && <p className="ops-hint">Add an active provider to start scheduling.</p>}</div>
    : <div className={`calendar-grid ${mode === 'month' ? 'month-grid' : 'week-grid'}`} role="region" aria-label="Calendar days" tabIndex={0}>{Array.from({ length: mode === 'month' ? 42 : 7 }, (_, index) => {
      const day = dateShift(range.from, index); const daily = events.filter(item => localInput(item.startsAtUtc, branch.timeZoneId).slice(0, 10) === day); const shown = mode === 'month' ? daily.slice(0, 3) : daily;
      return <section key={day} className={`calendar-cell ${day === branchToday(branch.timeZoneId) ? 'is-today' : ''} ${mode === 'month' && day.slice(0, 7) !== date.slice(0, 7) ? 'other-month' : ''}`}><button className="calendar-date-label" onClick={() => { setDate(day); setMode('day'); }}>{dayLabel(day, { weekday: 'short' })}</button>{shown.map(item => eventCard(item, mode === 'month'))}{daily.length > shown.length && <button className="calendar-more" onClick={() => { setDate(day); setMode('day'); }}>+{daily.length - shown.length} more</button>}</section>;
    })}</div>}
    {editing && lookup.data && <BookingForm key={editing.id || 'new'} record={editing.id ? editing : null} initialClient={initialClient} date={date} branch={branch} lookups={lookup.data} onClose={closeBooking} onSaved={changed} />}
    {linkedAppointment && <LinkedAppointment id={linkedAppointment} branch={branch} onClose={closeLinkedAppointment} onEdit={row=>{closeLinkedAppointment();setEditing(row);}} onChanged={changed}/>}
    {detail && <AppointmentDetail appointment={detail} branch={branch} onClose={() => setDetail(null)} onEdit={() => { setEditing(detail); setDetail(null); }} onChanged={changed} />}
  </section>;
}
