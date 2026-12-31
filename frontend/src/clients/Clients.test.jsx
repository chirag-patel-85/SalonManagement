import { beforeEach, expect, it, vi } from 'vitest';
import { render, screen, within, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import Clients from './Clients.jsx';
import { sourceKey } from './ClientForm.jsx';
import { resetCsrf } from '../api.js';

const session = { user: { roles: ['Owner'] }, selectedBranch: { id: 'central', name: 'Central Studio', currencyCode: 'INR', timeZoneId: 'Asia/Kolkata' } };
const person = { id: 'client', version: 'v1', isActive: true, name: 'Synthetic Client', phone: '9000000001', email: '', address: '', gender: 'Male', source: 'Walk-in', dateOfBirth: null, anniversary: null, notes: '', assignedEmployeeId: null, displayId: '100', clientCode: 'SRC-100', inviteCode: 'INV-100', firstVisit: '2026-12-01', lastVisit: '2026-12-29', lastServices: 'Haircut', lastProviders: 'Stylist', lastBillAmount: 200.5, points: 7011, segment: 'Active' };
const employee = { id: 'staff', name: 'Stylist', kind: 'Provider' }; const service = { id: 'service', name: 'Haircut' };
let requests, rows, failSave, previews;
beforeEach(() => {
  resetCsrf(); requests = []; rows = [person]; failSave = false; previews = [{ row: 2, name: 'Imported client', phone: '9000000002', gender: 'Female', sourceId: '200', inviteCode: 'INV-200', points: 0, firstVisit: null, lastVisit: null, lastBillAmount: null, status: 'Ready', errors: [], warnings: [] }, { row: 3, name: 'Invalid client', phone: '1', points: 0, status: 'Invalid', errors: ['Invalid contact'], warnings: [] }];
  URL.createObjectURL = vi.fn(() => 'blob:client-export'); URL.revokeObjectURL = vi.fn(); vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => {});
  vi.stubGlobal('fetch', vi.fn(async (path, options = {}) => {
    requests.push({ path, options }); const url = new URL(path, 'http://localhost'); const body = options.body ? JSON.parse(options.body) : null; const json = (data, status = 200) => Response.json(data, { status });
    if (path === '/api/auth/csrf') return json({ token: 'csrf' });
    if (url.pathname === '/api/operations/clients/segments') return json({ existing: rows.length, active: rows.length, churnPrediction: 0, defected: 0, neverVisited: 0, activeDays: 60, defectedAfterDays: 120 });
    if (url.pathname === '/api/operations/client-sources') return json({ items: ['Walk-in', 'Website', 'TV/Radio'].map(name => ({ id: sourceKey(name), name })), total: 3 });
    if (url.pathname.startsWith('/api/operations/client-sources/')) { const name = ['Walk-in', 'Website', 'TV/Radio'].find(x => sourceKey(x) === url.pathname.split('/').at(-1)); return json({ id: sourceKey(name), name }); }
    if (url.pathname === '/api/operations/employees') return json({ items: [employee], total: 1 }); if (url.pathname === '/api/operations/employees/staff') return json(employee);
    if (url.pathname === '/api/operations/services') return json({ items: [service], total: 1 }); if (url.pathname === '/api/operations/services/service') return json(service);
    if (url.pathname.endsWith('/import-template') || url.pathname.endsWith('/export')) return new Response('file', { headers: { 'Content-Disposition': 'attachment; filename="Clients.xlsx"' } });
    if (url.pathname.endsWith('/imports/preview')) return json({ previewId: 'preview', total: previews.length, warnings: ['This report may contain only one page.'], rows: previews });
    if (url.pathname.endsWith('/commit')) return json({ imported: body.selectedRows.length });
    if (url.pathname.endsWith('/profile')) return json(rows[0]); if (url.pathname.endsWith('/history')) return json({ appointments: [], enquiries: [] });
    if (url.pathname.endsWith('/delete')) { rows = rows.map(x => ({ ...x, isActive: false, version: 'v2' })); return json(rows[0]); }
    if (url.pathname.endsWith('/restore')) { rows = rows.map(x => ({ ...x, isActive: true, version: 'v3' })); return json(rows[0]); }
    if (['POST', 'PUT'].includes(options.method) && url.pathname.startsWith('/api/operations/clients')) { if (failSave) return json({ title: 'Client changed. Reload before saving.' }, 409); const saved = { ...person, ...body, id: options.method === 'POST' ? 'new' : 'client', version: 'v2' }; rows = [saved]; return json(saved); }
    if (url.pathname === '/api/operations/clients') { const active = url.searchParams.get('active'); const items = rows.filter(x => !active || x.isActive === (active === 'true')); return json({ items, total: items.length }); }
    throw Error(`Unexpected ${path}`);
  }));
});

it('shows agreed segment definitions and filters from the cards', async () => {
  const actor = userEvent.setup(); render(<Clients session={session} />); await screen.findByRole('button', { name: 'View profile for Synthetic Client' }); expect(screen.getByText('Last visit within 60 days.')).toBeInTheDocument(); expect(screen.getByText('Last visit 61–120 days ago.')).toBeInTheDocument();
  await actor.click(screen.getByRole('button', { name: /Churn prediction/ })); await waitFor(() => expect(requests.some(x => x.path.includes('segment=Churn'))).toBe(true));
});
it('adds a client in a modal with source and employee autocomplete', async () => {
  const actor = userEvent.setup(); render(<Clients session={session} />); await actor.click(screen.getByRole('button', { name: 'Add new client', exact: true })); const dialog = screen.getByRole('dialog', { name: 'Add new client' });
  await actor.type(within(dialog).getByLabelText('Client name *'), 'New person'); await actor.type(within(dialog).getByLabelText('Contact *'), '9000000099'); await actor.click(within(dialog).getByRole('combobox', { name: 'Source of client', exact: true })); await actor.click(await within(dialog).findByRole('option', { name: 'TV/Radio', exact: true })); await actor.click(within(dialog).getByRole('combobox', { name: 'Assigned to', exact: true })); await actor.click(await within(dialog).findByRole('option', { name: /Stylist/ }));
  await actor.click(within(dialog).getByRole('button', { name: 'Add new client', exact: true })); await screen.findByText('Client saved.'); const sent = requests.find(x => x.path === '/api/operations/clients' && x.options.method === 'POST'); expect(JSON.parse(sent.options.body)).toMatchObject({ name: 'New person', phone: '9000000099', source: 'TV/Radio', assignedEmployeeId: 'staff', dateOfBirth: null, anniversary: null }); expect(sent.options.headers['X-CSRF-TOKEN']).toBe('csrf');
});
it('applies detailed filters explicitly and clears them', async () => {
  const actor = userEvent.setup(); render(<Clients session={session} />); await actor.type(screen.getByLabelText('Client ID', { exact: true }), '100'); await actor.type(screen.getByLabelText('Client name', { exact: true }), 'Synthetic'); await actor.selectOptions(screen.getByLabelText('Gender', { exact: true }), 'Male'); await actor.click(screen.getByRole('combobox', { name: 'Service', exact: true })); await actor.click(await screen.findByRole('option', { name: 'Haircut', exact: true })); await actor.click(screen.getByRole('button', { name: 'Filter', exact: true }));
  await waitFor(() => expect(requests.some(x => x.path.includes('clientId=100') && x.path.includes('serviceId=service') && x.path.includes('gender=Male'))).toBe(true)); await actor.click(screen.getByRole('button', { name: 'Clear', exact: true })); expect(screen.getByLabelText('Client ID', { exact: true })).toHaveValue('');
});
it('opens profile and preserves edits after a stale save error', async () => {
  const actor = userEvent.setup(); render(<Clients session={session} />); await actor.click(await screen.findByRole('button', { name: 'View profile for Synthetic Client' })); let dialog = screen.getByRole('dialog', { name: 'Synthetic Client · profile' }); expect(await within(dialog).findByText('Source points snapshot')).toBeInTheDocument(); expect(within(dialog).getByRole('link', { name: 'Invoices, payments & balances' })).toHaveAttribute('href', '#/workspace/billing?client=client'); await actor.click(within(dialog).getByRole('button', { name: 'Edit profile' })); dialog = screen.getByRole('dialog', { name: 'Edit client' });
  await actor.clear(within(dialog).getByLabelText('Client name *')); await actor.type(within(dialog).getByLabelText('Client name *'), 'Keep input'); failSave = true; await actor.click(within(dialog).getByRole('button', { name: 'Save client' })); expect(await within(dialog).findByRole('alert')).toHaveTextContent('Client changed'); expect(within(dialog).getByLabelText('Client name *')).toHaveValue('Keep input'); expect(JSON.parse(requests.find(x => x.options.method === 'PUT').options.body).version).toBe('v1');
});
it('exports selected clients independently of pagination and reveals invite codes on demand', async () => {
  const actor = userEvent.setup(); render(<Clients session={session} />); await actor.click(await screen.findByRole('checkbox', { name: 'Select clients on this page' })); await actor.selectOptions(screen.getByRole('combobox', { name: 'Client export scope' }), 'selected'); await actor.selectOptions(screen.getByRole('combobox', { name: 'Client export format' }), 'json'); await actor.click(screen.getByRole('button', { name: 'Export', exact: true })); await waitFor(() => expect(requests.some(x => x.path.includes('/clients/export?format=json&selectedIds=client') && !x.path.includes('pageSize'))).toBe(true)); await actor.click(screen.getByRole('button', { name: 'Show invite code for Synthetic Client' })); expect(screen.getByText('INV-100')).toBeInTheDocument();
});
it('previews native uploads and commits only selected valid rows', async () => {
  const actor = userEvent.setup(); render(<Clients session={session} />); await actor.click(screen.getByRole('button', { name: 'Upload', exact: true })); const dialog = screen.getByRole('dialog', { name: 'Upload clients' }); const file = new File(['zip'], 'clients.xlsx', { type: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet' }); Object.defineProperty(file, 'arrayBuffer', { value: async () => new Uint8Array([80, 75, 3, 4]).buffer }); await actor.upload(within(dialog).getByLabelText('Client file *'), file); await actor.click(within(dialog).getByRole('button', { name: 'Preview import' })); expect(await within(dialog).findByRole('heading', { name: 'Review 2 client rows' })).toBeInTheDocument(); expect(within(dialog).getByRole('checkbox', { name: 'Import client row 2' })).toBeChecked(); expect(within(dialog).getByRole('checkbox', { name: 'Import client row 3' })).toBeDisabled(); await actor.click(within(dialog).getByRole('button', { name: 'Import 1 selected clients' })); await screen.findByText('1 clients imported.'); expect(JSON.parse(requests.find(x => x.path.endsWith('/commit')).options.body).selectedRows).toEqual([2]); expect(JSON.parse(requests.find(x => x.path.endsWith('/preview')).options.body)).toMatchObject({ content: 'UEsDBA==', phoneRule: 'TenDigits' });
});
it('archives with confirmation and restores from archived records', async () => {
  const actor = userEvent.setup(); render(<Clients session={session} />); await actor.click(await screen.findByRole('button', { name: 'Delete Synthetic Client' })); const dialog = screen.getByRole('dialog', { name: 'Archive client' }); expect(dialog).toHaveTextContent('Existing history is retained'); await actor.click(within(dialog).getByRole('button', { name: 'Archive client', exact: true })); await screen.findByText(/Client archived/); await actor.selectOptions(screen.getByRole('combobox', { name: 'Client record status' }), 'false'); await actor.click(await screen.findByRole('button', { name: 'Restore', exact: true })); await screen.findByText('Client restored.');
});
it('prepares a WhatsApp draft only after an international number is supplied', async () => {
  const actor = userEvent.setup(); render(<Clients session={session} />); await actor.click(await screen.findByRole('button', { name: 'WhatsApp draft for Synthetic Client' })); const dialog = screen.getByRole('dialog', { name: 'WhatsApp draft' }); expect(within(dialog).queryByRole('link', { name: 'Open WhatsApp draft' })).not.toBeInTheDocument(); await actor.type(within(dialog).getByLabelText('International phone number *'), '919000000001'); await actor.type(within(dialog).getByLabelText('Draft message'), 'Hello'); expect(within(dialog).getByRole('link', { name: 'Open WhatsApp draft' })).toHaveAttribute('href', 'https://wa.me/919000000001?text=Hello'); expect(requests.some(x => x.path.includes('wa.me'))).toBe(false);
});
it('keeps operational client editing while hiding owner migration/archive controls', async () => {
  render(<Clients session={{ ...session, user: { roles: ['Receptionist'] } }} />); await screen.findByRole('button', { name: 'View profile for Synthetic Client' }); expect(screen.getByRole('button', { name: 'Add new client' })).toBeInTheDocument(); expect(screen.queryByRole('button', { name: 'Upload' })).not.toBeInTheDocument(); expect(screen.queryByRole('button', { name: 'Export' })).not.toBeInTheDocument(); expect(screen.queryByRole('button', { name: 'Delete Synthetic Client' })).not.toBeInTheDocument();
});
