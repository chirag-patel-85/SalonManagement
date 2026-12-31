import { beforeEach, expect, it, vi } from 'vitest';
import { render, screen, within, waitFor, fireEvent } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import Management from './Management.jsx';
import ProviderTools from './ProviderTools.jsx';
import ProviderPortal from './ProviderPortal.jsx';
import { resetCsrf } from '../api.js';

const session = { user: { roles: ['Owner'], displayName: 'Alex' }, selectedBranch: { id: 'central', currencyCode: 'INR', timeZoneId: 'Asia/Kolkata', name: 'Central Studio' } };
const provider = { id: 'provider', version: 'p1', name: 'Stylist', code: 'STYLE', kind: 'Provider', isActive: true, phone: '9000000000', email: '', startMinute: 540, endMinute: 1080, workingDays: '1,2,3,4,5,6', joinedOn: '2020-01-01', hasAccount: false, profile: { serviceCommission: 10, productCommission: 5, monthlySalary: 20000, providerType: 'Stylist', emergencyPhone: '', emergencyPerson: '', address: '', gender: 'Unspecified', attendanceId: '101' } };
const service = { id: 'service', name: 'Haircut', categoryId: 'hair', categoryName: 'Hair' };
const branch = { id: 'central', version: 'b1', name: 'Central Studio', salonName: 'Local Salon', address: '', phone: '9000000000', email: '', website: '', gstNumber: '', startMinute: 480, endMinute: 1200, selected: true, isActive: true, hasLogo: false };
let requests, rows, settings, holidays, rejectSave;
beforeEach(() => {
  resetCsrf(); requests = []; rejectSave = false; holidays = [];
  rows = { coupons: [{ id: 'coupon', version: 'c1', isActive: true, code: 'SAVE', discount: 10, discountType: 'Percent', minimumBillAmount: 100, maximumDiscountAmount: 20, couponsPerUser: 2, validUntil: '2035-12-31', rewardPoints: 0 }], memberships: [], reminders: [{ id: 'reminder', version: 'r1', isActive: true, serviceId: 'service', serviceName: 'Haircut', intervalDays: 30, message: '{name}, visit {salon_name}.' }], salaries: [], providers: [provider] };
  settings = { version: 's1', remindersEnabled: false, birthday: false, anniversary: false, appointments: false, pendingPayments: false, packageExpiry: false, redeemPoints: 10, redeemPrice: 1, maximumRedeemPoints: 3000 };
  URL.createObjectURL = vi.fn(() => 'blob:local'); URL.revokeObjectURL = vi.fn(); vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => {});
  vi.stubGlobal('fetch', vi.fn(async (path, options = {}) => {
    requests.push({ path, options }); const url = new URL(path, 'http://localhost'); const body = options.body ? JSON.parse(options.body) : null; const json = (value, status = 200) => Response.json(value, { status });
    if (path === '/api/auth/csrf') return json({ token: 'csrf' });
    if (url.pathname === '/api/operations/my-schedule') return json({ items: [{ serviceName: 'Haircut', clientName: 'Test Client', startsAtUtc: '2035-01-08T04:30:00', endsAtUtc: '2035-01-08T05:00:00', status: 'Pending' }] });
    if (url.pathname === '/api/operations/services') return json({ items: [service], total: 1 });
    if (url.pathname === '/api/operations/services/service') return json(service);
    if (url.pathname === '/api/operations/employees' && options.method !== 'POST') return json({ items: [provider], total: 1 });
    if (url.pathname === '/api/operations/employees/provider' && options.method !== 'PUT') return json(provider);
    if (url.pathname.startsWith('/api/operations/employees') && ['POST', 'PUT'].includes(options.method)) { rows.providers = [{ ...provider, ...body, version: 'p2' }]; return json(rows.providers[0]); }
    const root = '/api/operations/manage/'; const part = url.pathname.slice(root.length); const [entity, id, tool] = part.split('/');
    if (part === 'branches') return json([branch]);
    if (part === 'branch' && options.method === 'PUT') return json({ ...body, version: 'b2' });
    if (part === 'settings') return json({ settings, holidays, deliveryConfigured: false });
    if (entity === 'settings' && options.method === 'PUT') { settings = { ...settings, ...body, version: settings.version === 's1' ? 's2' : 's3' }; if (id === 'holidays') holidays = body.holidays; return json({ settings, holidays, deliveryConfigured: false }); }
    if (part === 'reminders/due') return json({ items: [], message: 'Preview only. No SMS or email has been sent.' });
    if (entity === 'providers' && tool === 'documents') return options.method === 'POST' ? json({ version: 'p2', kind: 'Id', fileName: body.fileName }) : json([]);
    if (entity === 'providers' && tool === 'commissions') return options.method === 'PUT' ? json({ version: 'p2' }) : json({ version: 'p1', defaultPercent: 10, items: [] });
    if (entity === 'providers' && tool === 'account') return json({ version: 'p2', hasAccount: true });
    if (entity === 'providers' && id === 'provider') return json(rows.providers[0]);
    if (id === 'export') return new Response('file', { headers: { 'Content-Disposition': 'attachment; filename="Local.xlsx"' } });
    if (tool && ['delete', 'restore', 'inactive', 'activate'].includes(tool)) { rows[entity] = rows[entity].map(x => ({ ...x, isActive: ['restore', 'activate'].includes(tool), version: 'v2' })); return json(rows[entity][0]); }
    if (rows[entity] && ['POST', 'PUT'].includes(options.method)) { if (rejectSave) return json({ title: 'The record changed. Reload before saving.' }, 409); const row = { ...body, id: id || 'new', version: 'v2', isActive: true, serviceName: 'Haircut', employeeName: 'Stylist', employeeKind: 'Provider' }; rows[entity] = [row]; return json(row); }
    if (rows[entity]) { const active = url.searchParams.get('active'); const items = rows[entity].filter(x => active === null || x.isActive === (active === 'true')); return json({ items, total: items.length, ...(entity === 'salaries' ? { totalAmount: 0 } : {}) }); }
    throw Error(`Unexpected ${path}`);
  }));
});

it('creates coupon terms and edits with stale-error input preservation', async () => {
  const actor = userEvent.setup(); render(<Management moduleId="coupons" session={session} />);
  await actor.type(screen.getByLabelText('Coupon code *'), 'NEW'); await actor.type(screen.getByLabelText('Valid until *'), '2035-12-31'); await actor.selectOptions(screen.getByLabelText('Discount type'), 'Fixed');
  await actor.click(screen.getByRole('button', { name: 'Add coupon' })); expect(await screen.findByText('Changes saved.')).toBeInTheDocument();
  const sent = requests.find(x => x.options.method === 'POST' && x.path.endsWith('/coupons')); expect(JSON.parse(sent.options.body)).toMatchObject({ code: 'NEW', discountType: 'Fixed', couponsPerUser: 1 });
  await actor.click(await screen.findByRole('button', { name: 'Edit NEW' })); const dialog = screen.getByRole('dialog', { name: 'Edit coupon' }); await actor.clear(within(dialog).getByLabelText('Coupon code *')); await actor.type(within(dialog).getByLabelText('Coupon code *'), 'KEEP'); rejectSave = true;
  await actor.click(within(dialog).getByRole('button', { name: 'Save coupon' })); expect(await within(dialog).findByRole('alert')).toHaveTextContent('record changed'); expect(within(dialog).getByLabelText('Coupon code *')).toHaveValue('KEEP');
});
it('stores membership discount kinds, thresholds and condition', async () => {
  const actor = userEvent.setup(); render(<Management moduleId="memberships" session={session} />); await actor.type(screen.getByLabelText('Membership type name *'), 'Silver'); await actor.selectOptions(screen.getByLabelText('Condition'), 'OR'); await actor.selectOptions(screen.getByLabelText('Package discount type'), 'Fixed');
  await actor.click(screen.getByRole('button', { name: 'Add membership' })); await screen.findByText('Changes saved.'); const body = JSON.parse(requests.find(x => x.options.method === 'POST' && x.path.endsWith('/memberships')).options.body); expect(body).toMatchObject({ name: 'Silver', condition: 'OR', packageDiscountType: 'Fixed', durationDays: 365, rewardPointsBoost: 1 });
});
it('uses service autocomplete and moves reminders between active and inactive lists', async () => {
  const actor = userEvent.setup(); render(<Management moduleId="reminders" session={session} />); await actor.click(screen.getByRole('combobox', { name: 'Service *', exact: true })); await actor.click(await screen.findByRole('option', { name: 'Haircut', exact: true })); await actor.click(screen.getByRole('button', { name: 'Add reminder', exact: true })); await screen.findByText('Changes saved.');
  expect(JSON.parse(requests.find(x => x.options.method === 'POST' && x.path.endsWith('/reminders')).options.body).serviceId).toBe('service');
  await actor.click(await screen.findByRole('button', { name: 'Inactive', exact: true })); await actor.click(within(screen.getByRole('dialog', { name: 'Inactivate record' })).getByRole('button', { name: 'Confirm' })); expect(await screen.findByRole('button', { name: 'Activate', exact: true })).toBeInTheDocument();
  await actor.click(screen.getByRole('button', { name: 'Preview due service reminders' })); expect(await screen.findByText('Preview only. No SMS or email has been sent.')).toBeInTheDocument();
});
it('records salary with employee autocomplete and explicit numeric payload', async () => {
  const actor = userEvent.setup(); render(<Management moduleId="salaries" session={session} />); await actor.click(screen.getByRole('combobox', { name: 'Employee name *', exact: true })); await actor.click(await screen.findByRole('option', { name: 'Stylist', exact: true })); await actor.type(screen.getByLabelText('Amount *'), '20000.50'); await actor.selectOptions(screen.getByLabelText('Salary type'), 'Advance');
  await actor.click(screen.getByRole('button', { name: 'Add salary record' })); await screen.findByText('Changes saved.'); const body = JSON.parse(requests.find(x => x.options.method === 'POST' && x.path.endsWith('/salaries')).options.body); expect(body).toMatchObject({ employeeId: 'provider', salaryType: 'Advance', amount: 20000.5 }); expect(body.requestId).toBeTruthy(); expect(screen.queryByRole('button', { name: 'Edit Stylist' })).not.toBeInTheDocument();
  await actor.selectOptions(screen.getByRole('combobox', { name: /export scope/ }), 'all'); await actor.click(screen.getByRole('button', { name: 'Export', exact: true })); await waitFor(() => expect(requests.some(x => x.path.includes('/salaries/export?format=xlsx'))).toBe(true));
});
it('edits private provider details through the existing employee API', async () => {
  const actor = userEvent.setup(); render(<Management moduleId="providers" session={session} />); await actor.click(await screen.findByRole('button', { name: 'Edit Stylist' })); const dialog = screen.getByRole('dialog', { name: 'Edit service provider' }); await actor.clear(within(dialog).getByLabelText('Monthly salary *')); await actor.type(within(dialog).getByLabelText('Monthly salary *'), '25000'); await actor.click(within(dialog).getByRole('button', { name: 'Save service provider' })); await screen.findByText('Changes saved.');
  expect(JSON.parse(requests.find(x => x.path === '/api/operations/employees/provider' && x.options.method === 'PUT').options.body)).toMatchObject({ kind: 'Provider', profile: { monthlySalary: 25000, serviceCommission: 10 }, version: 'p1' });
});
it('saves commission overrides and creates schedule-only account payloads', async () => {
  const actor = userEvent.setup(); const first = render(<ProviderTools row={provider} kind="commission" onBusy={() => {}} onChange={() => {}} />); await actor.click(screen.getByRole('combobox', { name: 'Service *', exact: true })); await actor.click(await screen.findByRole('option', { name: 'Haircut', exact: true })); await actor.click(screen.getByRole('button', { name: 'Save commission rule' })); await screen.findByText('Saved.'); expect(requests.some(x => x.options.method === 'PUT' && x.path.endsWith('/commissions'))).toBe(true); first.unmount();
  render(<ProviderTools row={provider} kind="account" onBusy={() => {}} onChange={() => {}} />); expect(screen.getByText(/cannot access billing/)).toBeInTheDocument(); await actor.type(screen.getByLabelText('Sign-in email *'), 'provider@example.test'); await actor.type(screen.getByLabelText('Username *'), 'provider'); await actor.type(screen.getByLabelText('Password *', { exact: true }), 'LocalDemo!2026'); await actor.type(screen.getByLabelText('Confirm password *', { exact: true }), 'LocalDemo!2026'); await actor.click(screen.getByRole('button', { name: 'Create provider account' })); expect(await screen.findByText('Provider account created.')).toBeInTheDocument();
});
it('uploads local ID data through the protected provider API', async () => {
  const actor = userEvent.setup(); render(<ProviderTools row={provider} kind="documents" onBusy={() => {}} onChange={() => {}} />); const file = new File(['%PDF-1.4 local'], 'id.pdf', { type: 'application/pdf' }); Object.defineProperty(file, 'arrayBuffer', { value: async () => new TextEncoder().encode('%PDF-1.4 local').buffer }); await actor.upload(screen.getByLabelText('Upload ID proof'), file); expect(screen.getByLabelText('Upload ID proof').files).toHaveLength(1); fireEvent.submit(screen.getByLabelText('Upload ID proof').closest('form')); await screen.findByText('Saved.'); const body = JSON.parse(requests.find(x => x.path.endsWith('/documents/Id') && x.options.method === 'POST').options.body); expect(body).toMatchObject({ fileName: 'id.pdf', contentType: 'application/pdf', version: 'p1' }); expect(atob(body.content)).toBe('%PDF-1.4 local');
});
it('saves reminder and reward settings independently and persists holiday rows', async () => {
  const actor = userEvent.setup(); render(<Management moduleId="software-settings" session={session} />); await actor.click(await screen.findByLabelText('Birthday')); await actor.click(screen.getByRole('button', { name: 'Save reminder settings' })); await screen.findByText('Reminder settings saved.'); await actor.click(screen.getByRole('button', { name: 'Save reward settings' })); await screen.findByText('Reward settings saved.'); const request = requests.find(x => x.path.endsWith('/settings/rewards') && x.options.method === 'PUT'); expect(JSON.parse(request.options.body)).toMatchObject({ version: 's2', redeemPoints: 10, redeemPrice: 1 }); expect(JSON.parse(request.options.body).birthday).toBeUndefined();
  await actor.click(screen.getByRole('button', { name: 'Add holiday' })); await actor.type(screen.getByLabelText('Holiday date 1 *'), '2035-01-01'); await actor.type(screen.getByLabelText('Holiday description 1 *'), 'Closed'); await actor.click(screen.getByRole('button', { name: 'Save holidays' })); await screen.findByText('Holidays saved.'); expect(holidays).toEqual([{ date: '2035-01-01', description: 'Closed' }]);
});
it('shows assigned branches and edits only the selected branch profile', async () => {
  const actor = userEvent.setup(); render(<Management moduleId="branches-management" session={session} />); await actor.click(await screen.findByRole('button', { name: 'Edit selected branch' })); const dialog = screen.getByRole('dialog', { name: 'Edit selected branch' }); await actor.clear(within(dialog).getByLabelText('Salon name *')); await actor.type(within(dialog).getByLabelText('Salon name *'), 'Updated Salon'); await actor.click(within(dialog).getByRole('button', { name: 'Save branch details' })); expect(await within(dialog).findByText('Branch details saved.')).toBeInTheDocument(); expect(JSON.parse(requests.find(x => x.path.endsWith('/manage/branch') && x.options.method === 'PUT').options.body).version).toBe('b1');
});
it('hides administration from non-owners and renders the provider schedule portal', async () => {
  const first = render(<Management moduleId="salaries" session={{ ...session, user: { roles: ['Receptionist'] } }} />); expect(screen.getByText('Only an Owner can manage these records.')).toBeInTheDocument(); expect(requests).toHaveLength(0); first.unmount();
  render(<ProviderPortal session={session} onLogout={() => {}} onChangeBranch={() => {}} />); expect(await screen.findByText('Test Client')).toBeInTheDocument(); expect(screen.queryByRole('button', { name: /salary/i })).not.toBeInTheDocument();
});
