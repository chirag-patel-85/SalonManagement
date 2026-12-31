import { beforeEach, expect, it, vi } from 'vitest';
import { render, screen, within, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import Products from './Products.jsx';
import { resetCsrf } from '../api.js';
const session = { selectedBranch: { id: 'central', name: 'Central Studio', currencyCode: 'INR' }, user: { roles: ['Owner'] } };
const base = { id: 'product', version: 'v1', name: 'Synthetic product', mrp: 150, volume: 120, unit: 'ML', barcode: '000123', rewardPoints: 10, salePrice: 100, isActive: true, packLocked: true };
let requests, records, failure;
beforeEach(() => {
  requests = []; records = [{ ...base }]; failure = ''; resetCsrf(); URL.createObjectURL = vi.fn(() => 'blob:products'); URL.revokeObjectURL = vi.fn();
  vi.stubGlobal('fetch', vi.fn(async (path, options = {}) => {
    requests.push({ path, options }); const url = new URL(path, 'http://localhost'); const json = (data, status = 200) => Response.json(data, { status }); const body = options.body ? JSON.parse(options.body) : null;
    if (path === '/api/auth/csrf') return json({ token: 'csrf' });
    if (url.pathname === '/api/products/export' || url.pathname === '/api/products/import-template') return new Response('file', { headers: { 'Content-Type': 'application/octet-stream', 'Content-Disposition': 'attachment; filename="products.xlsx"' } });
    if (url.pathname.endsWith('/imports/preview')) return json({ previewId: 'preview', total: 2, warnings: ['Catalogue only; no stock quantities added.'], rows: [{ row: 2, name: 'Imported product', mrp: 100, volume: 50, unit: 'ML', barcode: '0005', rewardPoints: 0, salePrice: 100, errors: [], status: body.updateMatched ? 'ReadyUpdate' : 'Ready' }, { row: 3, name: 'Invalid product', errors: ['Invalid volume'], status: 'Invalid' }] });
    if (url.pathname.endsWith('/commit')) return json({ saved: 1 });
    if (options.method === 'POST' || options.method === 'PUT') {
      if (failure) return json({ title: failure }, 409);
      if (url.pathname.endsWith('/delete')) { records[0].isActive = false; records[0].version = 'v2'; return json(records[0]); }
      if (url.pathname.endsWith('/restore')) { records[0].isActive = true; records[0].version = 'v3'; return json(records[0]); }
      if (url.pathname === '/api/products/product') { records[0] = { ...records[0], ...body, version: 'v2' }; return json(records[0]); }
      if (url.pathname === '/api/products/') { records.push({ ...base, ...body, id: 'new-product' }); return json(records.at(-1)); }
    }
    if (url.pathname === '/api/products/product') return json(records[0]);
    if (url.pathname === '/api/products/') return json({ items: records.filter(r => !url.searchParams.has('active') || String(r.isActive) === url.searchParams.get('active')), total: 12 });
    throw Error('Unexpected request ' + path);
  }));
});
async function fillNew(actor) { await actor.type(screen.getByLabelText('Product name *'), 'New product'); await actor.type(screen.getByLabelText('MRP *'), '250'); await actor.type(screen.getByLabelText('Volume *'), '50'); await actor.type(screen.getByLabelText('Barcode', { exact: true }), '00199'); }
it('adds screenshot fields with barcode zeros and lets sale price default independently', async () => {
  const actor = userEvent.setup(); render(<Products session={session} />); await fillNew(actor); await actor.click(screen.getByRole('button', { name: 'Add product', exact: true })); await screen.findByText('Product added. Import stock separately when ready.'); expect(JSON.parse(requests.find(r => r.path === '/api/products/' && r.options.method === 'POST').options.body)).toMatchObject({ name: 'New product', mrp: 250, volume: 50, unit: 'ML', barcode: '00199', salePrice: null }); expect(screen.getByLabelText('Product name *')).toHaveValue(''); expect(screen.getByRole('link', { name: 'Current stocks' })).toHaveAttribute('href', '#/workspace/inventory');
});
it('preserves new product fields after a server conflict', async () => {
  const actor = userEvent.setup(); render(<Products session={session} />); await fillNew(actor); failure = 'Barcode already exists.'; await actor.click(screen.getByRole('button', { name: 'Add product', exact: true })); expect(await screen.findByRole('alert')).toHaveTextContent(failure); expect(screen.getByLabelText('Barcode', { exact: true })).toHaveValue('00199'); expect(screen.getByLabelText('Product name *')).toHaveValue('New product');
});
it('loads edit details, locks volume and unit and preserves the existing billing sale price', async () => {
  const actor = userEvent.setup(); render(<Products session={session} />); await actor.click(await screen.findByRole('button', { name: 'Edit Synthetic product' })); const dialog = screen.getByRole('dialog', { name: 'Edit product' }); expect(await within(dialog).findByLabelText('Volume *')).toBeDisabled(); expect(within(dialog).getByLabelText('Unit *')).toBeDisabled(); await actor.clear(within(dialog).getByLabelText('MRP *')); await actor.type(within(dialog).getByLabelText('MRP *'), '200'); await actor.click(within(dialog).getByRole('button', { name: 'Save product' })); await screen.findByText('Product saved. Existing invoice snapshots retained.'); expect(JSON.parse(requests.find(r => r.options.method === 'PUT').options.body)).toMatchObject({ version: 'v1', mrp: 200, salePrice: 100, volume: 120 });
});
it('archives with recovery and restores from the archived filter', async () => {
  const actor = userEvent.setup(); render(<Products session={session} />); await actor.click(await screen.findByRole('button', { name: 'Delete Synthetic product' })); await actor.click(screen.getByRole('button', { name: 'Archive product', exact: true })); await screen.findByText('Product archived. Stock and invoice history retained.'); await actor.selectOptions(screen.getByLabelText('Product status'), 'false'); await actor.click(await screen.findByRole('button', { name: 'Restore Synthetic product' })); await actor.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'Restore product', exact: true })); expect(await screen.findByText('Product restored.')).toBeInTheDocument();
});
it('filters, sorts and pages products and exports the full matching set', async () => {
  const actor = userEvent.setup(); const click = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => {}); render(<Products session={session} />); await screen.findByText('Synthetic product'); await actor.selectOptions(screen.getByLabelText('Unit filter'), 'ML'); await actor.selectOptions(screen.getByLabelText('Product status'), ''); await actor.click(screen.getByRole('button', { name: 'MRP', exact: true })); await actor.click(screen.getByRole('button', { name: 'Next', exact: true })); await waitFor(() => expect(requests.some(r => r.path.includes('page=2') && r.path.includes('unit=ML') && r.path.includes('sort=mrp'))).toBe(true)); await actor.click(screen.getByRole('button', { name: 'Export', exact: true })); await waitFor(() => expect(click).toHaveBeenCalled()); const exported = requests.find(r => r.path.startsWith('/api/products/export?')).path; expect(exported).not.toContain('pageSize'); expect(exported).not.toContain('active='); expect(exported).toContain('unit=ML'); click.mockRestore();
});
it('previews native imports with explicit matched updates and selects only valid rows', async () => {
  const actor = userEvent.setup(); render(<Products session={session} />); await actor.click(screen.getByRole('button', { name: 'Import products', exact: true })); const dialog = screen.getByRole('dialog'); const file = new File(['zip'], 'products.xlsx', { type: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet' }); Object.defineProperty(file, 'arrayBuffer', { value: async () => new Uint8Array([80,75,3,4]).buffer }); await actor.upload(within(dialog).getByLabelText('Product file *'), file); await actor.click(within(dialog).getByRole('checkbox', { name: 'Allow updates to matched products after review' })); await actor.click(within(dialog).getByRole('button', { name: 'Preview import' })); expect(await within(dialog).findByRole('checkbox', { name: 'Import product row 2' })).toBeChecked(); expect(within(dialog).getByRole('checkbox', { name: 'Import product row 3' })).toBeDisabled(); await actor.click(within(dialog).getByRole('button', { name: 'Import 1 selected products' })); expect(await screen.findByText('1 products imported or updated.')).toBeInTheDocument(); expect(JSON.parse(requests.find(r => r.path.endsWith('/preview')).options.body)).toMatchObject({ updateMatched: true, content: 'UEsDBA==' }); expect(JSON.parse(requests.find(r => r.path.endsWith('/commit')).options.body).selectedRows).toEqual([2]);
});
it('provides read-only catalogue access for operational staff', async () => {
  render(<Products session={{ ...session, user: { roles: ['Receptionist'] } }} />); await screen.findByText('Synthetic product'); expect(screen.queryByRole('button', { name: 'Add product' })).not.toBeInTheDocument(); expect(screen.queryByRole('button', { name: 'Export' })).not.toBeInTheDocument(); expect(screen.queryByRole('button', { name: 'Edit Synthetic product' })).not.toBeInTheDocument(); expect(screen.getByText('Read only')).toBeInTheDocument();
});
