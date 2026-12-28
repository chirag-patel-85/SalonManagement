import { useEffect, useRef, useState } from 'react';
import { LoaderCircle, X } from 'lucide-react';
import { api } from '../api.js';

export function useRemote(path, refresh = 0) {
  const [state, setState] = useState({ data: null, loading: true, error: '' });
  useEffect(() => {
    const controller = new AbortController();
    setState(previous => ({ ...previous, loading: true, error: '' }));
    api(path, { signal: controller.signal }).then(data => {
      if (!controller.signal.aborted) setState({ data, loading: false, error: '' });
    }).catch(error => {
      if (!controller.signal.aborted) setState({ data: null, loading: false, error: error.message });
    });
    return () => controller.abort();
  }, [path, refresh]);
  return state;
}
export function useDebounced(value) {
  const [result, setResult] = useState(value);
  useEffect(() => { const timer = setTimeout(() => setResult(value), 200); return () => clearTimeout(timer); }, [value]);
  return result;
}
export function ErrorBox({ message, errors = {}, fieldPrefix = '' }) {
  const ref = useRef();
  useEffect(() => { if (message) ref.current?.focus(); }, [message]);
  const fields = Object.entries(errors);
  return message ? <div className={`alert ${fields.length ? 'form-error-summary' : ''}`} role="alert" tabIndex={-1} ref={ref}>
    {fields.length ? <><h3>{message}</h3><ul>{fields.map(([field, messages]) => <li key={field}><a href={`#${fieldPrefix}${field}`} onClick={event => { event.preventDefault(); document.getElementById(fieldPrefix + field)?.focus(); }}>{messages[0]}</a></li>)}</ul></> : message}
  </div> : null;
}
export function Busy() { return <p className="ops-loading" role="status"><LoaderCircle className="spin" size={17} /> Loading records…</p>; }
export function Badge({ value }) { return <span className={`ops-badge badge-${String(value).toLowerCase()}`}>{value === 'CheckedIn' ? 'Checked in' : value}</span>; }
export function money(value, currency = 'INR') { return new Intl.NumberFormat('en-IN', { style: 'currency', currency }).format(value || 0); }
export function dateParts(value, timeZone) {
  const parts = new Intl.DateTimeFormat('en-CA', { timeZone, year: 'numeric', month: '2-digit', day: '2-digit', hour: '2-digit', minute: '2-digit', hourCycle: 'h23' }).formatToParts(new Date(value));
  return Object.fromEntries(parts.map(part => [part.type, part.value]));
}
export function localInput(value, zone) {
  const p = dateParts(value, zone);
  return `${p.year}-${p.month}-${p.day}T${p.hour}:${p.minute}`;
}
export function branchToday(zone) { return localInput(new Date(), zone).slice(0, 10); }
export function dateShift(day, count) {
  const date = new Date(`${day}T12:00:00Z`); date.setUTCDate(date.getUTCDate() + count); return date.toISOString().slice(0, 10);
}
export function zonedIso(value, zone) {
  const target = Date.parse(`${value}:00Z`);
  if (!Number.isFinite(target)) throw Error('Choose a valid appointment date and time.');
  const offset = timestamp => {
    const p = dateParts(timestamp, zone);
    return Date.parse(`${p.year}-${p.month}-${p.day}T${p.hour}:${p.minute}:00Z`) - timestamp;
  };
  let instant = target - offset(target);
  instant = target - offset(instant);
  if (localInput(instant, zone) !== value) throw Error('That local time does not exist in the branch time zone. Choose another time.');
  return new Date(instant).toISOString();
}
export function timeLabel(value, zone) { return new Intl.DateTimeFormat('en', { timeZone: zone, hour: 'numeric', minute: '2-digit' }).format(new Date(value)); }
export function dayLabel(day, options = {}) { return new Intl.DateTimeFormat('en', { timeZone: 'UTC', month: 'short', day: 'numeric', ...options }).format(new Date(`${day}T12:00:00Z`)); }
export function Dialog({ title, children, onClose, wide = false }) {
  const panel = useRef();
  useEffect(() => {
    const before = document.activeElement;
    panel.current?.querySelector('input,select,button')?.focus();
    return () => { if (before?.isConnected) before.focus(); };
  }, []);
  function keyDown(event) {
    if (event.key === 'Escape') { event.stopPropagation(); onClose(); }
    if (event.key !== 'Tab') return;
    const fields = [...panel.current.querySelectorAll('button,input,select,textarea,a[href]')].filter(x => !x.disabled && x.type !== 'hidden');
    const first = fields[0], last = fields[fields.length - 1];
    if (event.shiftKey && document.activeElement === first) { last?.focus(); event.preventDefault(); }
    if (!event.shiftKey && document.activeElement === last) { first?.focus(); event.preventDefault(); }
  }
  return <div className="ops-modal-backdrop"><section className={`ops-dialog ${wide ? 'wide' : ''}`} role="dialog" aria-modal="true" aria-labelledby="dialog-title" ref={panel} onKeyDown={keyDown}>
    <header><div><span className="section-kicker">YOUR BRANCH WORKSPACE</span><h2 id="dialog-title">{title}</h2></div><button type="button" className="icon-button" aria-label="Close dialog" onClick={onClose}><X size={20} /></button></header>{children}</section></div>;
}
