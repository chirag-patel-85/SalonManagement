import { beforeEach, expect, it, vi } from 'vitest';
import { render, screen, within, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import Packages from './Packages.jsx';
import { resetCsrf } from '../api.js';

const session = { user: { roles: ['Owner'] }, selectedBranch: { id: 'central', currencyCode: 'INR' } };
const service = { id: 'haircut', name: 'Haircut', categoryId: 'hair', categoryName: 'Hair', code: 'CUT', price: 100 };
const category = { id: 'hair', name: 'Hair' };
const fixture = { id: 'package', version: 'v1', name: 'Three visits', durationDays: 60, validUntil: '2035-12-31', price: 200, worth: 300, savings: 100, savingsPercent: 33.33, isActive: true, isExpired: false, items: [{ serviceId: 'haircut', serviceName: 'Haircut', categoryId: 'hair', categoryName: 'Hair', quantity: 3, unitPrice: 100, lineTotal: 300 }] };
let requests, rows, failSave;
beforeEach(() => {
  resetCsrf(); requests = []; rows = [fixture]; failSave = false;
  vi.stubGlobal('fetch', vi.fn(async (path, options = {}) => {
    requests.push({ path, options }); const url = new URL(path, 'http://localhost'); const body = options.body ? JSON.parse(options.body) : null; const json = (value, status = 200) => Response.json(value, { status });
    if (path === '/api/auth/csrf') return json({ token: 'csrf' });
    if (url.pathname === '/api/operations/categories/search') return json({ items: [category], total: 1 });
    if (url.pathname === '/api/operations/categories/hair') return json(category);
    if (url.pathname === '/api/operations/services') return json({ items: [service], total: 1 });
    if (url.pathname === '/api/operations/services/haircut') return json(service);
    if (url.pathname.endsWith('/delete')) { rows = rows.map(x => ({ ...x, isActive: false, version: 'v2' })); return json(rows[0]); }
    if (url.pathname.endsWith('/restore')) { rows = rows.map(x => ({ ...x, isActive: true, version: 'v3' })); return json(rows[0]); }
    if (options.method === 'POST' || options.method === 'PUT') {
      if (failSave) return json({ title: 'This package changed. Reload before saving again.' }, 409);
      const worth = body.items.reduce((sum, x) => sum + x.quantity * x.unitPrice, 0); const item = { ...fixture, ...body, id: options.method === 'POST' ? 'new-package' : 'package', worth, items: body.items.map(x => ({ ...x, serviceName: 'Haircut', categoryName: 'Hair', lineTotal: x.quantity * x.unitPrice })) };
      rows = [item]; return json(item, options.method === 'POST' ? 201 : 200);
    }
    if (url.pathname === '/api/operations/packages') { const active = url.searchParams.get('active'); const items = rows.filter(x => active === null || x.isActive === (active === 'true')); return json({ items, total: items.length }); }
    throw Error(`Unexpected ${path}`);
  }));
});

it('creates a package with searchable selections and calculated worth and savings', async () => {
  const actor = userEvent.setup(); render(<Packages session={session} />);
  await actor.type(screen.getByLabelText('Name of package *'), 'Hair offer'); await actor.type(screen.getByLabelText('Package valid until *'), '2035-12-31');
  await actor.click(screen.getByRole('combobox', { name: 'Service 1 *', exact: true })); await actor.click(await screen.findByRole('option', { name: /Haircut/ }));
  await actor.clear(screen.getByLabelText('Quantity 1 *')); await actor.type(screen.getByLabelText('Quantity 1 *'), '3');
  await actor.clear(screen.getByLabelText('Package price *')); await actor.type(screen.getByLabelText('Package price *'), '200');
  expect(screen.getByText('33.33%')).toBeInTheDocument(); expect(screen.getByLabelText('Unit price 1 *')).toHaveValue(100);
  await actor.click(screen.getByRole('button', { name: 'Create package' })); expect(await screen.findByText('Package saved.')).toBeInTheDocument();
  const sent = requests.find(x => x.path === '/api/operations/packages' && x.options.method === 'POST'); expect(JSON.parse(sent.options.body)).toMatchObject({ name: 'Hair offer', durationDays: 60, validUntil: '2035-12-31', price: 200, items: [{ serviceId: 'haircut', quantity: 3, unitPrice: 100 }] });
  expect(sent.options.headers['X-CSRF-TOKEN']).toBe('csrf'); expect(await screen.findByRole('button', { name: 'View Hair offer' })).toBeInTheDocument();
});

it('adds and removes rows while keeping at least one required service', async () => {
  const actor = userEvent.setup(); render(<Packages session={session} />); expect(screen.getByRole('button', { name: 'Remove service 1' })).toBeDisabled();
  await actor.click(screen.getByRole('button', { name: 'Add more service' })); expect(screen.getByRole('combobox', { name: 'Service 2 *', exact: true })).toBeInTheDocument();
  await actor.click(screen.getByRole('button', { name: 'Remove service 2' })); expect(screen.queryByRole('combobox', { name: 'Service 2 *', exact: true })).not.toBeInTheDocument();
});

it('preserves edited values on server conflicts and sends the record version', async () => {
  const actor = userEvent.setup(); render(<Packages session={session} />); await actor.click(await screen.findByRole('button', { name: 'Edit Three visits' }));
  const dialog = screen.getByRole('dialog', { name: 'Edit package' }); await within(dialog).findByDisplayValue('Haircut');
  await actor.clear(within(dialog).getByLabelText('Name of package *')); await actor.type(within(dialog).getByLabelText('Name of package *'), 'Changed name'); failSave = true;
  await actor.click(within(dialog).getByRole('button', { name: 'Save package' })); expect(await within(dialog).findByRole('alert')).toHaveTextContent('This package changed'); expect(within(dialog).getByLabelText('Name of package *')).toHaveValue('Changed name');
  expect(JSON.parse(requests.find(x => x.options.method === 'PUT').options.body).version).toBe('v1');
});

it('confirms deletion and restores from the deleted list', async () => {
  const actor = userEvent.setup(); render(<Packages session={session} />); await actor.click(await screen.findByRole('button', { name: 'Delete Three visits' }));
  const dialog = screen.getByRole('dialog', { name: 'Delete package' }); expect(within(dialog).getByText(/Its service definition is retained/)).toBeInTheDocument(); await actor.click(within(dialog).getByRole('button', { name: 'Delete package', exact: true }));
  await screen.findByText(/Package deleted/); await actor.selectOptions(screen.getByLabelText('Package status'), 'false'); await actor.click(await screen.findByRole('button', { name: 'Restore Three visits' }));
  expect(await screen.findByText('Package restored.')).toBeInTheDocument(); expect(requests.some(x => x.path.endsWith('/restore'))).toBe(true);
});

it('supports server filters and numeric sort, and lets reception view details only', async () => {
  const actor = userEvent.setup(); render(<Packages session={{ ...session, user: { roles: ['Receptionist'] } }} />); expect(screen.queryByRole('button', { name: 'Create package' })).not.toBeInTheDocument();
  await actor.click(await screen.findByRole('button', { name: 'View Three visits' })); expect(screen.getByRole('dialog', { name: 'Three visits' })).toHaveTextContent('Haircut'); await actor.click(screen.getByRole('button', { name: 'Close dialog' }));
  expect(screen.queryByRole('button', { name: 'Edit Three visits' })).not.toBeInTheDocument(); await actor.selectOptions(screen.getByLabelText('Validity'), 'expired'); await actor.click(await screen.findByRole('button', { name: /^Price/ }));
  await waitFor(() => expect(requests.some(x => x.path.includes('validity=expired&sort=price'))).toBe(true));
});
