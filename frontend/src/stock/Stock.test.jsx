import { beforeEach, expect, it, vi } from 'vitest';
import { render, screen, within, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import Stock from './Stock.jsx';
import { resetCsrf } from '../api.js';
const session = { selectedBranch: { id: 'central', name: 'Central Studio', currencyCode: 'INR', timeZoneId: 'Asia/Kolkata' }, user: { roles: ['Owner'] } };
const product = { id: 'product', name: 'Synthetic shampoo', salePrice: 100.5, packSize: 120, unit: 'ML' };
const available = { ...product, productId: 'product', quantity: 3, totalSize: 360, unknownExpiry: true };
let requests, failure;
beforeEach(() => {
  requests = []; failure = ''; resetCsrf(); window.location.hash = '#/workspace/inventory';
  vi.stubGlobal('URL', URL); URL.createObjectURL = vi.fn(() => 'blob:stock'); URL.revokeObjectURL = vi.fn();
  vi.stubGlobal('fetch', vi.fn(async (path, options = {}) => {
    requests.push({ path, options }); const url = new URL(path, 'http://localhost'); const json = (data, status = 200) => Response.json(data, { status });
    if (path === '/api/auth/csrf') return json({ token: 'csrf' });
    if (url.pathname === '/api/stock/') return json({ items: failure ? [] : url.searchParams.get('tab') === 'expired' ? [{ ...available, id: 'lot', lotNumber: 'EXP-1', purchasePrice: 80, expiresOn: '2026-12-01', unknownExpiry: false }] : [available], total: failure ? 0 : 12 });
    if (url.pathname === '/api/stock/products') return json({ items: [product], total: 1 });
    if (url.pathname === '/api/stock/products/product') return json(product);
    if (url.pathname === '/api/stock/products/product/history') return json({ product, quantity: 3, total: 2, items: [{ id: 'usage', kind: 'Consumption', reference: 'USE-local', party: 'Synthetic provider', credit: 0, debit: .5, consumptionId: 'consumption', createdAtUtc: '2026-12-03T10:00:00Z' }, { id: 'opening', kind: 'Opening balance', reference: 'Import abc', party: 'legacy-stock', credit: 4, debit: 0, createdAtUtc: '2026-12-01T10:00:00Z' }, { id: 'sale', kind: 'Bill', reference: 'CEN-INV-000001', party: 'Synthetic client', credit: 0, debit: 1, invoiceId: 'invoice', createdAtUtc: '2026-12-02T10:00:00Z' }] });
    if (url.pathname.endsWith('/imports/preview')) return json({ previewId: 'preview', total: 2, warnings: ['Missing expiry remains unknown.'], rows: [{ row: 2, name: 'Synthetic shampoo', quantity: 3, packSize: 120, unit: 'ML', salePrice: 100.5, errors: [], status: 'Ready' }, { row: 3, name: 'Invalid stock', quantity: -1, errors: ['Quantity must be positive'], status: 'Invalid' }] });
    if (url.pathname.endsWith('/commit')) return failure ? json({ title: failure }, 409) : json({ imported: 1 });
    if (url.pathname === '/api/stock/export' || url.pathname === '/api/stock/import-template') return new Response('file', { headers: { 'Content-Type': 'application/octet-stream', 'Content-Disposition': 'attachment; filename="stock.xlsx"' } });
    throw Error('Unexpected request ' + path);
  }));
});
it('switches available and expired views with readable expiry and lot details', async () => {
  const actor = userEvent.setup(); render(<Stock session={session} />); expect(await screen.findByText('Synthetic shampoo')).toBeInTheDocument(); expect(screen.getByText('Expiry unknown')).toBeInTheDocument();
  await actor.click(screen.getByRole('button', { name: 'Expired stock', exact: true })); expect(await screen.findByText('EXP-1')).toBeInTheDocument(); expect(screen.getByText('2026-12-01')).toBeInTheDocument(); expect(screen.getByRole('columnheader', { name: 'Purchase price' })).toBeInTheDocument();
});
it('applies autocomplete filters, sort and pagination and clears them', async () => {
  const actor = userEvent.setup(); render(<Stock session={session} />); await screen.findByText('Synthetic shampoo'); await actor.click(screen.getByRole('combobox', { name: 'Product' })); await actor.click(await screen.findByRole('option', { name: 'Synthetic shampoo' })); await actor.click(screen.getByRole('button', { name: 'Filter', exact: true }));
  await waitFor(() => expect(requests.some(r => r.path.includes('productId=product'))).toBe(true)); await actor.click(screen.getByRole('button', { name: 'Sale price' })); await actor.click(screen.getByRole('button', { name: 'Next', exact: true }));
  await waitFor(() => expect(requests.some(r => r.path.includes('page=2') && r.path.includes('sort=salePrice'))).toBe(true)); await actor.click(screen.getByRole('button', { name: 'Clear', exact: true })); await waitFor(() => expect(requests.at(-1).path).not.toContain('productId='));
});
it('shows product movements and links to the exact billing entry', async () => {
  const actor = userEvent.setup(); render(<Stock session={session} />); await actor.click(await screen.findByRole('button', { name: 'View history for Synthetic shampoo' })); expect(await screen.findByText('Opening balance', { selector: 'td' })).toBeInTheDocument(); expect(screen.getByRole('link', { name: 'View invoice' })).toHaveAttribute('href', '#/workspace/billing?invoice=invoice'); expect(screen.getByRole('link', { name: 'View consumption' })).toHaveAttribute('href', '#/workspace/consumption?entry=consumption'); expect(screen.getByText('Dec 2, 2026')).toBeInTheDocument(); await actor.click(screen.getByRole('button', { name: 'Back to stocks' })); expect(await screen.findByRole('heading', { name: 'Available stock' })).toBeInTheDocument();
});
it('exports all filtered rows and offers a separate lot migration backup', async () => {
  const actor = userEvent.setup(); const click = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => {}); render(<Stock session={session} />); await screen.findByText('Synthetic shampoo'); await actor.selectOptions(screen.getByLabelText('Export scope'), 'migration'); await actor.selectOptions(screen.getByLabelText('Export format'), 'json'); await actor.click(screen.getByRole('button', { name: 'Export', exact: true })); await waitFor(() => expect(requests.some(r => r.path.startsWith('/api/stock/export?'))).toBe(true)); const path = requests.find(r => r.path.startsWith('/api/stock/export?')).path; expect(path).toContain('scope=migration'); expect(path).toContain('format=json'); expect(path).not.toContain('pageSize'); expect(click).toHaveBeenCalled(); click.mockRestore();
});
it('previews import rows, commits selected valid rows and preserves conflicts', async () => {
  const actor = userEvent.setup(); render(<Stock session={session} />); await actor.click(screen.getByRole('button', { name: 'Import stock', exact: true })); const file = new File(['zip'], 'stock.xlsx', { type: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet' }); Object.defineProperty(file, 'arrayBuffer', { value: async () => new Uint8Array([80,75,3,4]).buffer }); await actor.upload(screen.getByLabelText('Stock file *'), file); await actor.click(screen.getByRole('button', { name: 'Preview import' })); expect(await screen.findByRole('checkbox', { name: 'Import stock row 3' })).toBeDisabled(); failure = 'Stock source changed. Preview again.'; await actor.click(screen.getByRole('button', { name: 'Import 1 selected stock rows' })); expect(await screen.findByRole('alert')).toHaveTextContent(failure); expect(screen.getByRole('checkbox', { name: 'Import stock row 2' })).toBeChecked(); failure = ''; await actor.click(screen.getByRole('button', { name: 'Import 1 selected stock rows' })); expect(await screen.findByText('Imported 1 stock rows.')).toBeInTheDocument(); const body = JSON.parse(requests.find(r => r.path.endsWith('/commit')).options.body); expect(body.selectedRows).toEqual([2]);
});
it('keeps import/export controls restricted to owners', async () => {
  render(<Stock session={{ ...session, user: { roles: ['Receptionist'] } }} />); await screen.findByText('Synthetic shampoo'); expect(screen.queryByRole('button', { name: 'Import stock' })).not.toBeInTheDocument(); expect(screen.queryByRole('button', { name: 'Export' })).not.toBeInTheDocument(); expect(screen.getByRole('button', { name: 'View history for Synthetic shampoo' })).toBeEnabled();
});

it('opens the product stock-history deep link from a consumption entry', async () => { window.history.replaceState(null,'','#/workspace/inventory?history=product'); const actor=userEvent.setup(); render(<Stock session={session}/>); expect(await screen.findByRole('heading',{name:'Stock history'})).toBeInTheDocument(); expect(await screen.findByRole('link',{name:'View consumption'})).toHaveAttribute('href','#/workspace/consumption?entry=consumption'); await actor.click(screen.getByRole('button',{name:'Back to stocks'})); expect(await screen.findByRole('heading',{name:'Available stock'})).toBeInTheDocument(); expect(window.location.hash).toBe('#/workspace/inventory'); });
