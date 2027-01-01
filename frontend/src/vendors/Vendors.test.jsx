import { beforeEach, expect, it, vi } from 'vitest';
import { render, screen, within, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import Vendors from './Vendors.jsx';
import { resetCsrf } from '../api.js';
const session = { selectedBranch: { id: 'branch', name: 'Central' }, user: { roles: ['Owner'] } };
const base = { id: 'vendor', version: 'v1', name: 'Synthetic vendor', phone: '9000000123', email: 'vendor@example.test', address: 'Local address', gstNumber: 'TEST-GST', companyDetails: 'Supplier company details', isActive: true };
let requests, rows, failure;
beforeEach(() => {
  requests = []; rows = [{ ...base }]; failure = ''; resetCsrf(); window.history.replaceState(null, '', '#/workspace/vendors'); URL.createObjectURL = vi.fn(() => 'blob:vendors'); URL.revokeObjectURL = vi.fn();
  vi.stubGlobal('fetch', vi.fn(async (path, options = {}) => {
    requests.push({ path, options }); const url = new URL(path, 'http://localhost'); const json = (data, status = 200) => Response.json(data, { status }); const body = options.body ? JSON.parse(options.body) : null;
    if (path === '/api/auth/csrf') return json({ token: 'csrf' });
    if (url.pathname === '/api/products/units') return json([]);
    if (url.pathname === '/api/vendors/export' || url.pathname === '/api/vendors/import-template') return new Response('file', { headers: { 'Content-Type': 'application/octet-stream', 'Content-Disposition': 'attachment; filename="vendors.xlsx"' } });
    if (url.pathname === '/api/vendors/imports/preview') return json({ previewId: 'preview', total: 3, warnings: ['Vendor profiles only; purchase history is retained.'], rows: [{ row: 2, name: 'Imported supplier', phone: '9000000555', errors: [], status: 'ReadyUpdate' }, { row: 3, name: 'Invalid', phone: '1', errors: ['Invalid contact'], status: 'Invalid' }, { row: 4, name: 'Possible duplicate', phone: '9000000666', errors: [], status: 'PossibleDuplicate' }] });
    if (url.pathname.endsWith('/commit')) return json({ saved: 2 });
    if (url.pathname === '/api/vendors/vendor/profile') return json({ vendor: rows[0], purchaseCount: 1, totalsByCurrency: [{ currencyCode: 'INR', purchaseCount: 1, purchased: 160, paid: 50, due: 110, credit: 0, netBalance: 110 }] });
    if (url.pathname === '/api/vendors/vendor/purchases') return json({ items: [{ id: 'purchase', purchasedOn: '2027-01-01', invoiceNumber: 'SYN-001', vendorName: 'Posted supplier name', total: 160, amountPaid: 50, due: 110, credit: 0, currencyCode: 'INR' }], total: 1 });
    if (options.method === 'POST' || options.method === 'PUT') {
      if (failure) return json({ title: failure }, 409);
      if (url.pathname.endsWith('/delete')) { rows[0].isActive = false; rows[0].version = 'v2'; return json(rows[0]); }
      if (url.pathname.endsWith('/restore')) { rows[0].isActive = true; rows[0].version = 'v3'; return json(rows[0]); }
      if (url.pathname === '/api/vendors/vendor') { rows[0] = { ...rows[0], ...body, version: 'v2' }; return json(rows[0]); }
      if (url.pathname === '/api/vendors/') { rows.push({ ...body, id: 'new', version: 'n1' }); return json(rows.at(-1)); }
    }
    if (url.pathname === '/api/vendors/vendor') return json(rows[0]);
    if (url.pathname === '/api/vendors/') return json({ items: rows.filter(v => !url.searchParams.has('active') || String(v.isActive) === url.searchParams.get('active')), total: 12 });
    throw Error('Unexpected request ' + path);
  }));
});
async function fill(actor) { await actor.type(screen.getByLabelText('Vendor name *'), 'New supplier'); await actor.type(screen.getByLabelText('Contact *'), '+91 90000 00333'); await actor.type(screen.getByLabelText('Email', { exact: true }), 'new@example.test'); await actor.type(screen.getByLabelText('Address', { exact: true }), 'New local address'); await actor.type(screen.getByLabelText('GST number', { exact: true }), 'SYN-GST'); await actor.type(screen.getByLabelText('Company details', { exact: true }), 'Company note'); }
it('adds all vendor fields without altering contact formatting', async () => {
  const actor = userEvent.setup(); render(<Vendors session={session} />); await fill(actor); await actor.click(screen.getByRole('button', { name: 'Add vendor', exact: true })); await screen.findByText('Vendor added. Ready for stock purchases.'); expect(JSON.parse(requests.find(r => r.path === '/api/vendors/' && r.options.method === 'POST').options.body)).toMatchObject({ name: 'New supplier', phone: '+91 90000 00333', email: 'new@example.test', address: 'New local address', gstNumber: 'SYN-GST', companyDetails: 'Company note' }); expect(screen.getByLabelText('Vendor name *')).toHaveValue('');
});
it('preserves fields and exposes server save conflicts', async () => {
  const actor = userEvent.setup(); render(<Vendors session={session} />); await fill(actor); failure = 'This contact already exists.'; await actor.click(screen.getByRole('button', { name: 'Add vendor', exact: true })); expect(await screen.findByRole('alert')).toHaveTextContent(failure); expect(screen.getByLabelText('Company details', { exact: true })).toHaveValue('Company note'); expect(screen.getByLabelText('Contact *')).toHaveValue('+91 90000 00333');
});
it('loads edit fields and submits the saved version', async () => {
  const actor = userEvent.setup(); render(<Vendors session={session} />); await actor.click(await screen.findByRole('button', { name: 'Edit Synthetic vendor' })); const dialog = screen.getByRole('dialog', { name: 'Edit vendor' }); const name = await within(dialog).findByLabelText('Vendor name *'); await actor.clear(name); await actor.type(name, 'Renamed supplier'); await actor.click(within(dialog).getByRole('button', { name: 'Save vendor' })); await screen.findByText('Vendor saved. Posted purchase details retained.'); expect(JSON.parse(requests.find(r => r.options.method === 'PUT').options.body)).toMatchObject({ version: 'v1', name: 'Renamed supplier', companyDetails: 'Supplier company details' });
});
it('archives and restores vendors through the archived filter', async () => {
  const actor = userEvent.setup(); render(<Vendors session={session} />); await actor.click(await screen.findByRole('button', { name: 'Delete Synthetic vendor' })); await actor.click(screen.getByRole('button', { name: 'Archive vendor' })); await screen.findByText('Vendor archived. Purchases and stock retained.'); await actor.selectOptions(screen.getByLabelText('Vendor status'), 'false'); await actor.click(await screen.findByRole('button', { name: 'Restore Synthetic vendor' })); await actor.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'Restore vendor', exact: true })); expect(await screen.findByText('Vendor restored.')).toBeInTheDocument();
});
it('searches, sorts, pages and exports all matching records', async () => {
  const actor = userEvent.setup(); const click = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => {}); render(<Vendors session={session} />); await screen.findByText('Synthetic vendor'); await actor.type(screen.getByLabelText('Search vendors'), 'supplier'); await waitFor(() => expect(requests.some(r => r.path.includes('q=supplier'))).toBe(true)); await actor.selectOptions(screen.getByLabelText('Vendor status'), ''); await actor.click(screen.getByRole('button', { name: 'Email', exact: true })); await actor.click(screen.getByRole('button', { name: 'Next', exact: true })); await waitFor(() => expect(requests.some(r => r.path.includes('page=2') && r.path.includes('sort=email'))).toBe(true)); await actor.click(screen.getByRole('button', { name: 'Export', exact: true })); await waitFor(() => expect(click).toHaveBeenCalled()); const exported = requests.find(r => r.path.startsWith('/api/vendors/export?')).path; expect(exported).not.toContain('pageSize'); expect(exported).not.toContain('active='); expect(exported).toContain('q=supplier'); click.mockRestore();
});
it('shows purchase profile totals and links receipts and preselected Add Stock', async () => {
  window.history.replaceState(null, '', '#/workspace/vendors?vendor=vendor'); const actor = userEvent.setup(); render(<Vendors session={session} />); const dialog = await screen.findByRole('dialog', { name: 'Vendor profile' }); await within(dialog).findByRole('heading', { name: 'Linked stock purchases (1)' }); expect(within(dialog).getByRole('link', { name: 'Add stock for this vendor' })).toHaveAttribute('href', '#/workspace/add-stock?vendor=vendor'); expect(await within(dialog).findByRole('link', { name: 'View purchase' })).toHaveAttribute('href', '#/workspace/add-stock?purchase=purchase'); expect(within(dialog).getByText('Posted supplier name')).toBeInTheDocument(); await actor.click(within(dialog).getByRole('button', { name: 'Edit vendor' })); expect(screen.getAllByRole('dialog')).toHaveLength(1); expect(screen.getByRole('dialog', { name: 'Edit vendor' })).toBeInTheDocument(); expect(window.location.hash).toBe('#/workspace/vendors');
});
it('reviews imports with explicit matched updates and manual possible-duplicate selection', async () => {
  const actor = userEvent.setup(); render(<Vendors session={session} />); await actor.click(screen.getByRole('button', { name: 'Import vendors' })); const dialog = screen.getByRole('dialog'); const file = new File(['zip'], 'vendors.xlsx', { type: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet' }); Object.defineProperty(file, 'arrayBuffer', { value: async () => new Uint8Array([80,75,3,4]).buffer }); await actor.upload(within(dialog).getByLabelText('Vendor file *'), file); await actor.click(within(dialog).getByRole('checkbox', { name: 'Allow updates to matched vendors after review' })); await actor.click(within(dialog).getByRole('button', { name: 'Preview import' })); expect(await within(dialog).findByRole('checkbox', { name: 'Import vendor row 2' })).toBeChecked(); expect(within(dialog).getByRole('checkbox', { name: 'Import vendor row 3' })).toBeDisabled(); const possible = within(dialog).getByRole('checkbox', { name: 'Import vendor row 4' }); expect(possible).not.toBeChecked(); await actor.click(possible); await actor.click(within(dialog).getByRole('button', { name: 'Import 2 selected vendors' })); expect(await screen.findByText('2 vendors imported or updated.')).toBeInTheDocument(); expect(JSON.parse(requests.find(r => r.path.endsWith('/preview')).options.body)).toMatchObject({ updateMatched: true, content: 'UEsDBA==' }); expect(JSON.parse(requests.find(r => r.path.endsWith('/commit')).options.body).selectedRows).toEqual([2,4]);
});
it('restricts vendor management to owners', async () => {
  render(<Vendors session={{ ...session, user: { roles: ['Receptionist'] } }} />); expect(screen.getByText('Only the branch owner can manage vendors and purchase profiles.')).toBeInTheDocument(); expect(screen.queryByRole('button', { name: 'Add vendor' })).not.toBeInTheDocument(); expect(requests.some(r => r.path.startsWith('/api/vendors'))).toBe(false);
});
