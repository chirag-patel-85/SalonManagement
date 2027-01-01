import { beforeEach, expect, it, vi } from 'vitest';
import { render, screen, within, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import AddStock from './AddStock.jsx';
import { resetCsrf } from '../api.js';
const session = { selectedBranch: { id: 'branch', name: 'Central', currencyCode: 'INR', timeZoneId: 'Asia/Kolkata' }, user: { roles: ['Owner'] } };
const product = { id: 'product', version: 'pv1', name: 'Synthetic product', volume: 100, unit: 'ML', mrp: 150, salePrice: 100, isActive: true };
const vendor = { id: 'vendor', version: 'vv1', name: 'Synthetic vendor', phone: '9000000123', gstNumber: 'TEST-GST' };
const doc = { id: 'purchase', vendorId: 'vendor', invoiceNumber: 'SYN-001', vendorName: 'Synthetic vendor', vendorPhone: '9000000123', vendorGstNumber: 'TEST-GST', purchasedOn: '2026-12-31', currencyCode: 'INR', subtotal: 160, discountKind: 'Percent', discountValue: 10, discount: 16, taxPercent: 18, tax: 25.92, shipping: 20, total: 189.92, amountPaid: 50, due: 139.92, credit: 0, paymentMethod: 'Cash', notes: 'Keep this purchase note', lines: [{ id: 'line', productId: 'product', productName: 'Synthetic product', volume: 100, unit: 'ML', mrp: 150, unitPrice: 80, salePrice: 100, quantity: 2, total: 160 }] };
let requests, quoteError, postError, records;
beforeEach(() => {
  requests = []; quoteError = ''; postError = ''; records = []; resetCsrf(); window.history.replaceState(null, '', '#/workspace/add-stock');
  vi.stubGlobal('print', vi.fn()); vi.stubGlobal('fetch', vi.fn(async (path, options = {}) => {
    requests.push({ path, options }); const json = (data, status = 200) => Response.json(data, { status }); const url = new URL(path, 'http://localhost');
    if (path === '/api/auth/csrf') return json({ token: 'csrf' });
    if (url.pathname === '/api/products/') return json({ items: [product], total: 1 });
    if (url.pathname === '/api/products/product') return json(product);
    if (url.pathname === '/api/products/units') return json(['ML']);
    if (url.pathname === '/api/purchases/vendors') return json({ items: [vendor], total: 1 });
    if (url.pathname === '/api/purchases/vendors/vendor') return json(vendor);
    if (url.pathname === '/api/purchases/quote') return quoteError ? json({ title: quoteError }, 409) : json(doc);
    if (url.pathname === '/api/purchases/' && options.method === 'POST') { if (postError) return json({ title: postError }, 409); records = [doc]; return json(doc, 201); }
    if (url.pathname === '/api/purchases/') return json({ items: records, total: records.length });
    if (url.pathname === '/api/purchases/purchase') return json(doc);
    throw Error('Unexpected request ' + path);
  }));
});
async function selectProduct(actor, index = 1) { await actor.click(screen.getByRole('combobox', { name: `Product ${index} *`, exact: true })); await actor.click(await screen.findByRole('option', { name: /Synthetic product/ })); await waitFor(() => expect(screen.getByLabelText(`Sale price ${index} *`)).toHaveValue(100)); }
async function enterNew(actor) {
  await actor.click(screen.getByRole('checkbox', { name: 'Add a new vendor with this purchase' })); await actor.type(screen.getByLabelText('Product vendor name *'), 'Synthetic vendor'); await actor.type(screen.getByLabelText('Contact number *'), '9000000123'); await actor.type(screen.getByLabelText('Vendor invoice number *'), 'SYN-001'); await selectProduct(actor);
  await actor.clear(screen.getByLabelText('Purchase price 1 *')); await actor.type(screen.getByLabelText('Purchase price 1 *'), '80'); await actor.clear(screen.getByLabelText('Quantity 1 *')); await actor.type(screen.getByLabelText('Quantity 1 *'), '2');
}
it('reviews server totals then posts vendor purchase and opens its saved receipt', async () => {
  const actor = userEvent.setup(); render(<AddStock session={session} />); await enterNew(actor); await actor.clear(screen.getByLabelText('Discount', { exact: true })); await actor.type(screen.getByLabelText('Discount', { exact: true }), '10'); await actor.clear(screen.getByLabelText('Tax (%)')); await actor.type(screen.getByLabelText('Tax (%)'), '18'); await actor.clear(screen.getByLabelText('Shipping charges')); await actor.type(screen.getByLabelText('Shipping charges'), '20'); await actor.clear(screen.getByLabelText('Amount paid')); await actor.type(screen.getByLabelText('Amount paid'), '50'); await actor.click(screen.getByRole('button', { name: 'Review purchase' }));
  const review = await screen.findByRole('dialog', { name: 'Review stock purchase' }); expect(within(review).getByText('₹189.92')).toBeInTheDocument(); expect(requests.some(r => r.path === '/api/purchases/' && r.options.method === 'POST')).toBe(false);
  await actor.click(within(review).getByRole('button', { name: 'Confirm & add stock' })); expect(await screen.findByRole('dialog', { name: 'Purchase receipt' })).toBeInTheDocument(); const sent = JSON.parse(requests.find(r => r.path === '/api/purchases/' && r.options.method === 'POST').options.body); expect(sent).toMatchObject({ vendorName: 'Synthetic vendor', vendorId: null, invoiceNumber: 'SYN-001', discountValue: 10, taxPercent: 18, shipping: 20, amountPaid: 50, updateProductPrices: false }); expect(sent.lines[0]).toMatchObject({ productId: 'product', productVersion: 'pv1', quantity: 2, unitPrice: 80, salePrice: 100 });
});
it('uses existing vendor autocomplete with saved contact and GST snapshots', async () => {
  const actor = userEvent.setup(); render(<AddStock session={session} />); await actor.click(screen.getByRole('combobox', { name: 'Product vendor *', exact: true })); await actor.click(await screen.findByRole('option', { name: /Synthetic vendor/ })); await waitFor(() => expect(screen.getByLabelText('Contact number *')).toHaveValue('9000000123')); expect(screen.getByLabelText('GST number')).toHaveValue('TEST-GST'); expect(screen.getByLabelText('Contact number *')).toHaveAttribute('readonly'); await actor.type(screen.getByLabelText('Vendor invoice number *'), 'SYN-001'); await selectProduct(actor); await actor.click(screen.getByRole('button', { name: 'Review purchase' })); await screen.findByRole('dialog'); expect(JSON.parse(requests.find(r => r.path === '/api/purchases/quote').options.body)).toMatchObject({ vendorId: 'vendor', vendorVersion: 'vv1' });
});
it('preserves entered fields when quote validation fails', async () => {
  const actor = userEvent.setup(); render(<AddStock session={session} />); await enterNew(actor); await actor.type(screen.getByLabelText('Purchase notes'), 'Keep this purchase note'); quoteError = 'Product changed. Select it again.'; await actor.click(screen.getByRole('button', { name: 'Review purchase' })); expect(await screen.findByRole('alert')).toHaveTextContent(quoteError); expect(screen.getByLabelText('Vendor invoice number *')).toHaveValue('SYN-001'); expect(screen.getByLabelText('Purchase notes')).toHaveValue('Keep this purchase note'); expect(screen.getByLabelText('Quantity 1 *')).toHaveValue(2);
});
it('keeps a failed post review open and reuses the same request on retry', async () => {
  const actor = userEvent.setup(); render(<AddStock session={session} />); await enterNew(actor); await actor.click(screen.getByRole('button', { name: 'Review purchase' })); const dialog = await screen.findByRole('dialog'); postError = 'A branch update is in progress.'; await actor.click(within(dialog).getByRole('button', { name: 'Confirm & add stock' })); expect(await within(dialog).findByRole('alert')).toHaveTextContent(postError); const original = JSON.parse(requests.find(r => r.path === '/api/purchases/' && r.options.method === 'POST').options.body).requestId; postError = ''; await actor.click(within(dialog).getByRole('button', { name: 'Confirm & add stock' })); await screen.findByRole('dialog', { name: 'Purchase receipt' }); const posts = requests.filter(r => r.path === '/api/purchases/' && r.options.method === 'POST'); expect(JSON.parse(posts.at(-1).options.body).requestId).toBe(original);
});
it('adds and removes product rows and requires explicit catalogue price updates', async () => {
  const actor = userEvent.setup(); render(<AddStock session={session} />); await enterNew(actor); await actor.click(screen.getByRole('button', { name: 'Add product row' })); await selectProduct(actor, 2); await actor.click(screen.getByRole('button', { name: 'Remove product 1' })); expect(screen.getAllByRole('combobox', { name: /Product \d/ })).toHaveLength(1); await actor.click(screen.getByRole('checkbox', { name: 'Update catalogue MRP and future billing sale prices from this purchase' })); await actor.click(screen.getByRole('button', { name: 'Review purchase' })); await screen.findByRole('dialog'); expect(JSON.parse(requests.find(r => r.path === '/api/purchases/quote').options.body).updateProductPrices).toBe(true);
});
it('opens purchase history deep links and prints persisted receipts', async () => {
  window.history.replaceState(null, '', '#/workspace/add-stock?purchase=purchase'); const actor = userEvent.setup(); render(<AddStock session={session} />); const receipt = await screen.findByRole('dialog', { name: 'Purchase receipt' }); expect(await within(receipt).findByText('SYN-001')).toBeInTheDocument(); expect(within(receipt).getByRole('link', { name: 'View vendor profile' })).toHaveAttribute('href', '#/workspace/vendors?vendor=vendor'); await actor.click(within(receipt).getByRole('button', { name: 'Print / save PDF' })); expect(window.print).toHaveBeenCalled(); await actor.click(within(receipt).getByRole('button', { name: 'Close receipt' })); expect(window.location.hash).toBe('#/workspace/add-stock');
});
it('restricts stock purchase entry to the owner', async () => {
  render(<AddStock session={{ ...session, user: { roles: ['Receptionist'] } }} />); expect(screen.getByText('Only the branch owner can record vendor purchases.')).toBeInTheDocument(); expect(screen.queryByRole('button', { name: 'Review purchase' })).not.toBeInTheDocument(); expect(requests.some(r => r.path.startsWith('/api/purchases'))).toBe(false);
});

it('prefills a vendor selected from its profile', async () => {
  window.history.replaceState(null, '', '#/workspace/add-stock?vendor=vendor'); render(<AddStock session={session} />);
  await waitFor(() => expect(screen.getByLabelText('Contact number *')).toHaveValue('9000000123'));
  expect(screen.getByRole('combobox', { name: 'Product vendor *', exact: true })).toHaveValue('Synthetic vendor · 9000000123');
  expect(screen.getByLabelText('GST number')).toHaveValue('TEST-GST');
});
