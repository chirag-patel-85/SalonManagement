import { beforeEach, expect, it, vi } from 'vitest';
import { render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import Billing from './Billing.jsx';
import { resetCsrf } from '../api.js';

const session = { selectedBranch: { id: 'branch', name: 'Central Studio', currencyCode: 'INR', timeZoneId: 'Asia/Kolkata' }, user: { roles: ['Owner'] } };
const client = { id: 'client', name: 'Maya Shah', phone: '7000000001', isActive: true };
const service = { id: 'service', name: 'Haircut', price: 650, isActive: true, categoryId: 'category' };
const baseInvoice = { id: 'invoice', version: 'invoice-v1', requestId: 'original-request', clientId: 'client', clientName: 'Maya Shah', clientPhone: '7000000001', branchName: 'Central Studio', branchAddress: 'Local address', currencyCode: 'INR', timeZoneId: 'Asia/Kolkata', number: 'CEN-INV-000001', status: 'Issued', paymentStatus: 'Unpaid', subtotal: 650, discount: 0, tax: 0, total: 650, paid: 0, due: 650, discountKind: 'None', discountValue: 0, taxPercent: 0, createdAtUtc: '2026-12-30T10:00:00Z', issuedAtUtc: '2026-12-30T10:00:00Z', allocations: [], lines: [{ id: 'line', serviceId: 'service', description: 'Haircut', quantity: 1, unitPrice: 650, total: 650 }] };
let requests, invoices, payments, saveError;
beforeEach(() => {
  resetCsrf(); window.history.replaceState(null, '', '#/workspace/billing'); requests = []; invoices = [{ ...baseInvoice }]; payments = []; saveError = '';
  vi.stubGlobal('print', vi.fn());
  vi.stubGlobal('fetch', vi.fn(async (path, options = {}) => {
    requests.push({ path, options }); const json = (body, status = 200) => new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } });
    if (path === '/api/auth/csrf') return json({ token: 'csrf' });
    const url = new URL(path, 'http://localhost');
    if (url.pathname === '/api/operations/clients/client') return json(client);
    if (url.pathname === '/api/operations/clients') return json({ items: [client], total: 1 });
    if (url.pathname === '/api/stock/products') return json({ items: [{ id: 'product', name: 'Synthetic shampoo', salePrice: 100.5 }], total: 1 });
    if (url.pathname === '/api/stock/products/product') return json({ id: 'product', name: 'Synthetic shampoo', salePrice: 100.5 });
    if (url.pathname === '/api/operations/services') return json({ items: [service], total: 1 });
    if (url.pathname === '/api/operations/services/service') return json(service);
    if (url.pathname === '/api/operations/lookups') return json({ services: [service], categories: [{ id: 'category', isActive: true }] });
    if (url.pathname === '/api/billing/summary') return json({ invoiced: 650, collected: payments.reduce((s, x) => s + x.amount, 0), outstanding: invoices[0]?.due || 0, advanceCredit: payments.reduce((s, x) => s + x.available, 0), overdue: 0 });
    const body = options.body ? JSON.parse(options.body) : null;
    if (options.method && options.method !== 'GET') {
      if (saveError) return json({ title: saveError }, 409);
      if (url.pathname === '/api/billing/invoices') { invoices.unshift({ ...baseInvoice, ...body, number: '', status: 'Draft', paymentStatus: 'Draft', version: 'draft-v1', due: 0, lines: baseInvoice.lines }); return json(invoices[0], 201); }
      if (url.pathname.endsWith('/issue')) { invoices[0] = { ...invoices[0], status: 'Issued', number: 'CEN-INV-000002', paymentStatus: 'Unpaid', due: 650, version: 'issued-v2' }; return json(invoices[0]); }
      if (url.pathname === '/api/billing/payments') {
        const receipt = { version: 'receipt-v1', number: 'CEN-RCT-000001', status: 'Received', ...client, ...body, id: 'receipt', clientName: client.name, clientPhone: client.phone, branchName: 'Central Studio', currencyCode: 'INR', timeZoneId: 'Asia/Kolkata', createdAtUtc: '2026-12-30T10:00:00Z', allocations: [], available: body.invoiceId ? 0 : body.amount };
        payments.push(receipt); return json(receipt, 201);
      }
      if (url.pathname.endsWith('/allocate')) { payments[0] = { ...payments[0], available: payments[0].available - body.amount, version: 'receipt-v2' }; return json(payments[0]); }
      if (url.pathname.endsWith('/reverse')) { payments[0] = { ...payments[0], available: 0, reversedAtUtc: '2026-12-30T11:00:00Z', reversalReason: body.reason, status: 'Reversed' }; return json(payments[0]); }
      throw Error(`Unexpected mutation ${path}`);
    }
    if (url.pathname === '/api/billing/invoices/invoice') return json(invoices[0]);
    if (url.pathname === '/api/billing/payments/receipt') return json(payments[0]);
    if (url.pathname === '/api/billing/invoices' || url.pathname === '/api/billing/dues') return json({ items: invoices, total: invoices.length });
    if (url.pathname === '/api/billing/payments') return json({ items: payments, total: payments.length });
    throw Error(`Unexpected request ${path}`);
  }));
});

async function choose(actor, label, name) {
  await actor.click(screen.getByRole('combobox', { name: label, exact: true }));
  await actor.click(await screen.findByRole('option', { name }));
}

it('saves a draft, reviews it, issues and records a partial payment', async () => {
  invoices = [];
  const actor = userEvent.setup(); render(<Billing session={session} />);
  await actor.click(await screen.findByRole('button', { name: 'Create invoice' }));
  await choose(actor, 'Client *', /Maya Shah/);
  await choose(actor, 'Service 1 *', /Haircut/);
  expect(screen.getByLabelText('Tax (%) — added after discount')).toHaveValue(0);
  await actor.click(screen.getByRole('button', { name: 'Save draft' }));
  await actor.click(await screen.findByRole('button', { name: 'Issue invoice' }));
  await actor.click(await screen.findByRole('button', { name: 'Receive payment' }));
  await actor.clear(screen.getByLabelText('Amount received *')); await actor.type(screen.getByLabelText('Amount received *'), '200');
  await actor.click(screen.getByRole('button', { name: 'Save receipt' }));
  expect(await screen.findByRole('heading', { name: 'CEN-RCT-000001', level: 2 })).toBeInTheDocument();
  const sent = requests.find(x => x.path === '/api/billing/payments' && x.options.method === 'POST');
  expect(JSON.parse(sent.options.body)).toMatchObject({ invoiceId: 'invoice', invoiceVersion: 'issued-v2', amount: 200, method: 'Cash' });
  expect(sent.options.headers['X-CSRF-TOKEN']).toBe('csrf');
});

it('records an advance and applies available credit to an outstanding invoice', async () => {
  const actor = userEvent.setup(); render(<Billing session={session} />);
  await actor.click(await screen.findByRole('button', { name: 'Receive advance' }));
  await choose(actor, 'Client *', /Maya Shah/); await actor.type(screen.getByLabelText('Amount received *'), '1000');
  await actor.selectOptions(screen.getByLabelText('Payment method'), 'UPI'); await actor.type(screen.getByLabelText('Transaction reference *'), 'local-test-42');
  await actor.click(screen.getByRole('button', { name: 'Save receipt' }));
  await actor.click(await screen.findByRole('button', { name: 'Apply credit' }));
  await choose(actor, 'Outstanding invoice *', /CEN-INV-000001/);
  expect(screen.getByLabelText('Credit to apply *')).toHaveValue(650);
  await actor.click(screen.getByRole('button', { name: 'Apply credit' }));
  const detail = await screen.findByRole('dialog'); expect(await within(detail).findByText('₹350.00')).toBeInTheDocument();
  expect(JSON.parse(requests.find(x => x.path.endsWith('/allocate') && x.options.method === 'POST').options.body)).toMatchObject({ amount: 650, invoiceId: 'invoice', paymentVersion: 'receipt-v1' });
});

it('preserves form input and exposes server conflicts', async () => {
  const actor = userEvent.setup(); render(<Billing session={session} />);
  await actor.click(await screen.findByRole('button', { name: 'Receive advance' }));
  await choose(actor, 'Client *', /Maya Shah/); await actor.type(screen.getByLabelText('Amount received *'), '123.45');
  saveError = 'This record changed. Reload before saving again.';
  await actor.click(screen.getByRole('button', { name: 'Save receipt' }));
  expect(await screen.findByRole('alert')).toHaveTextContent('This record changed.'); expect(screen.getByLabelText('Amount received *')).toHaveValue(123.45);
  expect(screen.getByRole('dialog')).toBeInTheDocument();
});

it('supports dues and invoice filters and prints the persisted document', async () => {
  const actor = userEvent.setup(); render(<Billing session={session} />);
  await actor.selectOptions(await screen.findByLabelText('Invoice status filter'), 'Due');
  await actor.click(await screen.findByRole('button', { name: 'View invoice' }));
  await actor.click(await screen.findByRole('button', { name: 'Print / save PDF' })); expect(window.print).toHaveBeenCalledOnce();
  await actor.click(screen.getByRole('button', { name: 'Close dialog' }));
  await actor.click(screen.getByRole('button', { name: 'Outstanding dues', exact: true }));
  expect(requests.some(x => x.path.startsWith('/api/billing/dues?'))).toBe(true);
  expect(requests.some(x => x.path.includes('status=Due'))).toBe(true);
});

it('hides financial corrections from receptionists', async () => {
  const actor = userEvent.setup(); render(<Billing session={{ ...session, user: { roles: ['Receptionist'] } }} />);
  await actor.click(await screen.findByRole('button', { name: 'View invoice' }));
  expect(await screen.findByRole('button', { name: 'Receive payment' })).toBeInTheDocument();
  expect(screen.queryByRole('button', { name: 'Void invoice' })).not.toBeInTheDocument();
});

it('requires a correction reason and records an owner receipt reversal', async () => {
  payments = [{ id: 'receipt', version: 'receipt-v1', number: 'CEN-RCT-000001', clientId: 'client', clientName: 'Maya Shah', clientPhone: '7000000001', branchName: 'Central Studio', currencyCode: 'INR', timeZoneId: 'Asia/Kolkata', createdAtUtc: '2026-12-30T10:00:00Z', amount: 100, available: 100, method: 'Cash', status: 'Received', allocations: [] }];
  const actor = userEvent.setup(); render(<Billing session={session} />);
  await actor.click(await screen.findByRole('button', { name: 'Payments', exact: true }));
  await actor.click(await screen.findByRole('button', { name: 'View receipt' }));
  await actor.click(await screen.findByRole('button', { name: 'Reverse receipt' }));
  expect(screen.getByText(/does not send a refund/)).toBeInTheDocument();
  await actor.type(screen.getByLabelText('Correction reason *'), 'Recorded twice by mistake');
  await actor.click(screen.getByRole('button', { name: 'Reverse receipt' }));
  expect(await screen.findByText('Recorded twice by mistake')).toBeInTheDocument();
  expect(requests.some(x => x.path.endsWith('/reverse') && x.options.method === 'POST')).toBe(true);
});

it('selects product autocomplete alongside services in an invoice', async () => {
  const actor = userEvent.setup(); render(<Billing session={session} />);
  await actor.click(await screen.findByRole('button', { name: 'Create invoice' }));
  await choose(actor, 'Client *', /Maya Shah/); await choose(actor, 'Service 1 *', /Haircut/);
  await actor.click(screen.getByRole('button', { name: 'Add product' }));
  await choose(actor, 'Product 2 *', /Synthetic shampoo/);
  await actor.click(screen.getByRole('button', { name: 'Save draft' }));
  await screen.findByRole('button', { name: 'Issue invoice' });
  const payload = JSON.parse(requests.find(x => x.path === '/api/billing/invoices' && x.options.method === 'POST').options.body);
  expect(payload.lines).toEqual([{ serviceId: 'service', quantity: 1 }, { productId: 'product', serviceId: null, quantity: 1 }]);
});
it('opens an exact invoice deep link from stock history', async () => {
  window.history.replaceState(null, '', '#/workspace/billing?invoice=invoice');
  const actor = userEvent.setup(); render(<Billing session={session} />);
  expect(await screen.findByRole('dialog', { name: 'CEN-INV-000001' })).toBeInTheDocument();
  await actor.click(screen.getByRole('button', { name: 'Close dialog' }));
  expect(window.location.hash).toBe('#/workspace/billing');
});

it('opens a report receipt deep link on Payments and clears it when closed', async () => { const actor=userEvent.setup(); window.history.replaceState(null,'','#/workspace/billing?payment=receipt'); payments=[{id:'receipt',version:'r1',number:'CEN-RCT-000001',clientId:'client',clientName:'Maya Shah',clientPhone:'7000000001',branchName:'Central Studio',currencyCode:'INR',timeZoneId:'Asia/Kolkata',amount:200,available:200,method:'Cash',status:'Received',createdAtUtc:'2026-12-30T10:00:00Z',allocations:[]}]; render(<Billing session={session}/>); const dialog=await screen.findByRole('dialog',{name:'CEN-RCT-000001'}); expect(within(dialog).getByText('PAYMENT RECEIPT')).toBeInTheDocument(); expect(screen.getByRole('button',{name:'Payments',exact:true})).toHaveAttribute('aria-pressed','true'); await actor.click(within(dialog).getByRole('button',{name:'Close dialog'})); expect(window.location.hash).toBe('#/workspace/billing'); });
