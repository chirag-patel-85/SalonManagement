import { useEffect, useRef, useState } from 'react';
import { api } from '../api.js';
import { useDebounced } from '../operations/shared.jsx';
import './autocomplete.css';

const nameText = item => item.name;

// Keeps the selected record ID separate from free text. Searches run on the server so
// records outside the first page remain reachable without loading a whole catalogue.
export default function Autocomplete({ id, label, value, onChange, searchPath, itemPath, getText = nameText, secondary, placeholder = 'Type to search…', required = false, disabled = false }) {
  const input = useRef(); const selected = useRef(); const [text, setText] = useState(''); const [query, setQuery] = useState('');
  const debounced = useDebounced(query); const [open, setOpen] = useState(false); const [active, setActive] = useState(-1);
  const [result, setResult] = useState({ items: [], total: 0, query: null, loading: false, error: '' });
  const [selectionError, setSelectionError] = useState('');
  useEffect(() => {
    input.current?.setCustomValidity(required && !value ? 'Choose a result from the suggestions.' : '');
  }, [required, value, text]);
  useEffect(() => {
    setSelectionError('');
    if (!value) { if (selected.current) { selected.current = null; setText(''); } return; }
    if (selected.current?.id === value) { setText(getText(selected.current)); return; }
    const controller = new AbortController();
    setText('');
    api(`${itemPath}/${value}`, { signal: controller.signal }).then(item => {
      if (!controller.signal.aborted) { selected.current = item; setText(getText(item)); }
    }).catch(error => { if (!controller.signal.aborted) setSelectionError(error.message); });
    return () => controller.abort();
  }, [value, itemPath, getText]);
  useEffect(() => {
    if (!open || disabled) return;
    const controller = new AbortController();
    setResult(previous => ({ ...previous, loading: true, error: '' }));
    api(`${searchPath}&q=${encodeURIComponent(debounced.trim())}`, { signal: controller.signal }).then(data => {
      if (!controller.signal.aborted) { setResult({ ...data, query: debounced, loading: false, error: '' }); setActive(-1); }
    }).catch(error => {
      if (!controller.signal.aborted) setResult({ items: [], total: 0, query: debounced, loading: false, error: error.message });
    });
    return () => controller.abort();
  }, [searchPath, debounced, open, disabled]);
  const pending = result.loading || result.query !== query;
  const items = pending ? [] : result.items;
  const expanded = open && !disabled;
  function choose(item) {
    selected.current = item;
    setText(getText(item)); setQuery(''); setOpen(false); setActive(-1); onChange(item.id, item);
  }
  function keys(event) {
    if (event.key === 'Escape' && expanded) { event.preventDefault(); event.stopPropagation(); setOpen(false); return; }
    if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
      event.preventDefault(); setOpen(true);
      if (items.length) setActive(old => event.key === 'ArrowDown' ? Math.min(old + 1, items.length - 1) : old <= 0 ? items.length - 1 : old - 1);
    }
    if (event.key === 'Enter' && expanded) { event.preventDefault(); if (active >= 0 && items[active]) choose(items[active]); }
  }
  useEffect(() => {
    if (expanded && active >= 0) document.getElementById(`${id}-option-${active}`)?.scrollIntoView?.({ block: 'nearest' });
  }, [active, expanded, id]);
  return <div className="ops-field autocomplete-field"><label htmlFor={id}>{label}</label>
    <input ref={input} id={id} role="combobox" aria-autocomplete="list" aria-expanded={expanded} aria-controls={`${id}-results`}
      aria-activedescendant={expanded && active >= 0 && items[active] ? `${id}-option-${active}` : undefined}
      aria-describedby={`${id}-hint${selectionError ? ` ${id}-error` : ''}`} autoComplete="off" required={required} disabled={disabled}
      value={text} placeholder={placeholder} onFocus={() => { setOpen(true); setQuery(value ? '' : text); }} onBlur={() => setOpen(false)} onKeyDown={keys}
      onChange={event => { selected.current = null; setText(event.target.value); setQuery(event.target.value); setOpen(true); setActive(-1); setSelectionError(''); onChange('', null); }} />
    <span className="autocomplete-hint" id={`${id}-hint`}>{disabled ? 'Selection is fixed for this document.' : 'Type to search. Use ↑ ↓ and Enter to select a result.'}</span>
    {selectionError && <span className="ops-field-error" id={`${id}-error`} role="alert">{selectionError}</span>}
    {expanded && <div className="autocomplete-popup">
      <ul id={`${id}-results`} role="listbox" aria-label={`${label} suggestions`} aria-busy={pending}>
        {items.map((item, index) => <li key={item.id} id={`${id}-option-${index}`} role="option" aria-selected={value === item.id} className={index === active ? 'is-highlighted' : ''}
          onMouseDown={event => event.preventDefault()} onClick={() => choose(item)}><strong>{getText(item)}</strong>{secondary && <span>{secondary(item)}</span>}</li>)}
      </ul>
      <p className="autocomplete-status" role="status">{pending ? 'Searching…' : result.error || (items.length ? `${result.total} matches${result.total > items.length ? ' · Type more to narrow the results' : ''}` : 'No matches. Try a different name or code.')}</p>
    </div>}
  </div>;
}
