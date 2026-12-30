import { beforeEach, expect, it, vi } from 'vitest';
import { render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import Services from './Services.jsx';
import { resetCsrf } from '../api.js';

const session = { user: { roles: ['Owner'] }, selectedBranch: { id: 'branch', name: 'Central Studio', currencyCode: 'INR' } };
const category = { id: 'hair', name: 'Hair', version: 'c1', isActive: true, serviceCount: 1 };
const service = { id: 'service', name: 'Haircut', code: 'CUT', version: 'v1', categoryId: 'hair', categoryName: 'Hair', durationMinutes: 30, price: 650, membershipPrice: 600, rewardPoints: 5, audience: 'Everyone', hideOnWebsite: false, isActive: true };
let requests, rows, categories, previewRows;
beforeEach(() => {
  resetCsrf(); requests = []; rows = [service]; categories = [category]; previewRows = [
    { row: 2, categoryOnly: false, name: 'Imported service', category: 'Skin', durationMinutes: 1, price: 100, membershipPrice: 90, rewardPoints: 1, audience: 'Everyone', code: 'IMPORT', status: 'Ready', errors: [], warnings: [] },
    { row: 3, categoryOnly: false, name: 'Invalid service', category: 'Skin', durationMinutes: -1, price: 100, membershipPrice: 90, rewardPoints: 1, audience: 'Everyone', code: 'INVALID', status: 'Invalid', errors: ['Duration is invalid.'], warnings: [] },
  ];
  URL.createObjectURL = vi.fn(() => 'blob:services'); URL.revokeObjectURL = vi.fn(); vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => {});
  vi.stubGlobal('fetch', vi.fn(async (path, options = {}) => {
    requests.push({ path, options }); const json = (value, status = 200) => Response.json(value, { status }); const url = new URL(path, 'http://localhost'); const body = options.body ? JSON.parse(options.body) : null;
    if (path === '/api/auth/csrf') return json({ token: 'csrf' });
    if (url.pathname === '/api/operations/services/export') return new Response('export', { headers: { 'Content-Disposition': 'attachment; filename="Services.xlsx"' } });
    if (url.pathname === '/api/operations/services/imports/preview') return json({ previewId: 'preview', total: previewRows.length, services: previewRows.length, newCategories: ['Skin'], warnings: ['No stable service IDs were supplied.'], rows: previewRows });
    if (url.pathname.endsWith('/commit')) return json({ imported: body.selectedRows.length, categoriesCreated: 1 });
    if (url.pathname === '/api/operations/categories/hair') return json(categories[0]);
    if (url.pathname === '/api/operations/categories/search') {
      const q = (url.searchParams.get('q') || '').toLowerCase(); const items = categories.filter(x => x.name.toLowerCase().includes(q)); return json({ items, total: items.length });
    }
    if (url.pathname === '/api/operations/categories' && options.method === 'POST') { categories.push({ ...body, id: 'new-category', version: 'new', serviceCount: 0 }); return json(categories.at(-1), 201); }
    if (url.pathname.includes('/categories/') && url.pathname.endsWith('/delete')) { categories = categories.filter(x => x.id !== 'new-category'); return json({}); }
    if (url.pathname === '/api/operations/services' && options.method === 'POST') { rows.push({ ...body, id: 'new-service', version: 'new', categoryName: 'Hair' }); return json(rows.at(-1), 201); }
    if (url.pathname.endsWith('/delete')) { rows = rows.map(x => ({ ...x, isActive: false, version: 'v2' })); return json(rows[0]); }
    if (url.pathname.endsWith('/restore')) { rows = rows.map(x => ({ ...x, isActive: true, version: 'v3' })); return json(rows[0]); }
    if (url.pathname === '/api/operations/services') {
      const active = url.searchParams.get('active'); const items = rows.filter(x => active === null || x.isActive === (active === 'true')); return json({ items, total: items.length });
    }
    throw Error(`Unexpected request ${path}`);
  }));
});

it('adds all service fields using autocomplete category selection', async () => {
  const actor = userEvent.setup(); render(<Services session={session} />);
  await actor.type(screen.getByLabelText('Service name *'), 'Short treatment'); await actor.click(screen.getByRole('combobox', { name: 'Category *', exact: true }));
  await actor.click(await screen.findByRole('option', { name: 'Hair', exact: true }));
  await actor.clear(screen.getByLabelText('Duration (minutes) *')); await actor.type(screen.getByLabelText('Duration (minutes) *'), '1');
  await actor.click(screen.getByLabelText('Hide on website')); await actor.selectOptions(screen.getByLabelText('Service for'), 'Women');
  await actor.click(screen.getByRole('button', { name: 'Add new service' }));
  expect(await screen.findByText('Short treatment')).toBeInTheDocument(); const request = requests.find(x => x.path === '/api/operations/services' && x.options.method === 'POST');
  expect(JSON.parse(request.options.body)).toMatchObject({ name: 'Short treatment', categoryId: 'hair', durationMinutes: 1, audience: 'Women', hideOnWebsite: true, price: 0, membershipPrice: 0 });
  expect(request.options.headers['X-CSRF-TOKEN']).toBe('csrf');
});

it('opens category modal, searches, adds and confirms a category deletion', async () => {
  const actor = userEvent.setup(); render(<Services session={session} />); await actor.click(screen.getByRole('button', { name: 'View category' }));
  const dialog = screen.getByRole('dialog'); await actor.type(within(dialog).getByLabelText('New category'), 'Skin'); await actor.click(within(dialog).getByRole('button', { name: 'Add category' }));
  await actor.click(await within(dialog).findByRole('button', { name: 'Delete Skin' })); expect(within(dialog).getByText(/category remains recoverable/)).toBeInTheDocument();
  await actor.click(within(dialog).getByRole('button', { name: 'Confirm category deletion' }));
  expect(requests.some(x => x.path.endsWith('/categories/new-category/delete'))).toBe(true);
  await actor.type(within(dialog).getByLabelText('Search categories'), 'Hair');
  expect(await within(dialog).findByRole('button', { name: 'Delete Hair' })).toBeInTheDocument();
});

it('deletes with confirmation and restores a service from deleted records', async () => {
  const actor = userEvent.setup(); render(<Services session={session} />); await actor.click(await screen.findByRole('button', { name: 'Delete Haircut' }));
  await actor.click(screen.getByRole('button', { name: 'Confirm service deletion' }));
  await actor.selectOptions(screen.getByLabelText('Service status'), 'false'); await actor.click(await screen.findByRole('button', { name: 'Restore Haircut' }));
  expect(requests.some(x => x.path.endsWith('/services/service/delete') && x.options.method === 'POST')).toBe(true);
  expect(requests.some(x => x.path.endsWith('/services/service/restore') && x.options.method === 'POST')).toBe(true);
});

it('sorts columns and exports every service independently of table pagination', async () => {
  const actor = userEvent.setup(); render(<Services session={session} />); await actor.click(await screen.findByRole('button', { name: 'Price', exact: true }));
  expect(requests.some(x => x.path.includes('sort=price'))).toBe(true);
  await actor.selectOptions(screen.getByLabelText('Export scope'), 'all'); await actor.click(screen.getByRole('button', { name: 'Export', exact: true }));
  expect(await screen.findByText(/Service export downloaded/)).toBeInTheDocument();
  expect(requests.find(x => x.path.includes('/services/export?')).path).toBe('/api/operations/services/export?format=xlsx');
});

it('uploads native XLSX as base64, previews validation and commits only selected ready rows', async () => {
  const actor = userEvent.setup(); render(<Services session={session} />); await actor.click(screen.getByRole('button', { name: 'Import', exact: true }));
  const file = new File(['PK'], 'catalogue.xlsx', { type: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet' });
  Object.defineProperty(file, 'arrayBuffer', { value: async () => new Uint8Array([80, 75]).buffer });
  await actor.upload(screen.getByLabelText('Service file *'), file); await actor.click(screen.getByRole('button', { name: 'Preview service import' }));
  expect(await screen.findByLabelText('Import service row 2')).toBeChecked(); expect(screen.getByLabelText('Import service row 3')).toBeDisabled();
  expect(screen.getByText('Duration is invalid.')).toBeInTheDocument(); await actor.click(screen.getByRole('button', { name: 'Import 1 selected records' }));
  expect(await screen.findByText(/Import complete: 1 services imported/)).toBeInTheDocument();
  expect(JSON.parse(requests.find(x => x.path.endsWith('/preview') && x.options.method === 'POST').options.body)).toMatchObject({ fileName: 'catalogue.xlsx', content: 'UEs=' });
  expect(JSON.parse(requests.find(x => x.path.endsWith('/commit')).options.body).selectedRows).toEqual([2]);
});

it('keeps catalogue browsing available to receptionists without owner actions', async () => {
  render(<Services session={{ ...session, user: { roles: ['Receptionist'] } }} />);
  expect(await screen.findByText('Haircut')).toBeInTheDocument(); expect(screen.queryByRole('button', { name: 'Add new service' })).not.toBeInTheDocument();
  expect(screen.queryByRole('button', { name: 'Import', exact: true })).not.toBeInTheDocument(); expect(screen.queryByRole('button', { name: 'Delete Haircut' })).not.toBeInTheDocument();
});
