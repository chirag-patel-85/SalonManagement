import { useState } from 'react';
import { beforeEach, expect, it, vi } from 'vitest';
import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import Autocomplete from './Autocomplete.jsx';

const maya = { id: 'maya', name: 'Maya Shah' };
let searches, fail, deferred;
beforeEach(() => {
  searches = []; fail = false; deferred = null;
  vi.stubGlobal('fetch', vi.fn(async path => {
    const url = new URL(path, 'http://localhost');
    if (url.pathname === '/api/clients/maya') return Response.json(maya);
    const q = url.searchParams.get('q'); searches.push(q);
    if (q === 'old') return await new Promise(resolve => { deferred = () => resolve(Response.json({ items: [{ id: 'old', name: 'Old result' }], total: 1 })); });
    if (fail) throw Error('Search unavailable. Try again.');
    const items = q === 'missing' ? [] : q === 'Zara' ? [{ id: 'zara', name: 'Zara Lee' }] : [maya];
    return Response.json({ items, total: items.length });
  }));
});
function Harness({ initial = '', disabled = false }) {
  const [value, setValue] = useState(initial);
  return <form aria-label="Example form"><Autocomplete id="client" label="Client" value={value} onChange={setValue} searchPath="/clients?pageSize=20" itemPath="/clients" required disabled={disabled} /><output aria-label="Selected ID">{value}</output></form>;
}

it('searches the server and selects a result using the keyboard', async () => {
  const actor = userEvent.setup(); render(<Harness />); const input = screen.getByRole('combobox', { name: 'Client' });
  await actor.type(input, 'Zara'); await screen.findByRole('option', { name: 'Zara Lee' });
  expect(searches).toContain('Zara'); await actor.keyboard('{ArrowDown}{Enter}');
  expect(input).toHaveValue('Zara Lee'); expect(screen.getByLabelText('Selected ID')).toHaveTextContent('zara');
  expect(input).toHaveAttribute('aria-expanded', 'false'); expect(screen.getByRole('form')).toBeValid();
});

it('clears the record ID when selected text is edited and rejects unmatched text', async () => {
  const actor = userEvent.setup(); render(<Harness initial="maya" />); const input = screen.getByRole('combobox');
  await waitFor(() => expect(input).toHaveValue('Maya Shah'));
  await actor.clear(input); await actor.type(input, 'missing');
  expect(await screen.findByText('No matches. Try a different name or code.')).toBeInTheDocument();
  expect(screen.getByLabelText('Selected ID')).toBeEmptyDOMElement(); expect(screen.getByRole('form')).toBeInvalid();
});

it('restores a locked selection and never opens search for it', async () => {
  render(<Harness initial="maya" disabled />); const input = screen.getByRole('combobox');
  await waitFor(() => expect(input).toHaveValue('Maya Shah'));
  expect(input).toBeDisabled(); expect(screen.queryByRole('listbox')).not.toBeInTheDocument(); expect(searches).toEqual([]);
});

it('ignores a late search response after the query changes', async () => {
  const actor = userEvent.setup(); render(<Harness />); const input = screen.getByRole('combobox');
  await actor.type(input, 'old'); await waitFor(() => expect(deferred).not.toBeNull());
  await actor.clear(input); await actor.type(input, 'Zara'); await screen.findByRole('option', { name: 'Zara Lee' });
  deferred(); await waitFor(() => expect(screen.queryByRole('option', { name: 'Old result' })).not.toBeInTheDocument());
  expect(screen.getByRole('option', { name: 'Zara Lee' })).toBeInTheDocument();
});

it('shows search failures, preserves text and closes suggestions with Escape', async () => {
  fail = true; const actor = userEvent.setup(); render(<Harness />); const input = screen.getByRole('combobox');
  await actor.type(input, 'Maya'); expect(await screen.findByText(/We could not connect to the server/)).toBeInTheDocument();
  expect(input).toHaveValue('Maya'); fireEvent.keyDown(input, { key: 'Escape' });
  expect(input).toHaveAttribute('aria-expanded', 'false'); expect(screen.queryByRole('listbox')).not.toBeInTheDocument();
});
