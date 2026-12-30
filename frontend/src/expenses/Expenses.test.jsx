import { beforeEach, expect, it, vi } from 'vitest';
import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import Expenses from './Expenses.jsx';
import { resetCsrf } from '../api.js';

const session = { user: { displayName: 'Alex Morgan', roles: ['Owner'] }, selectedBranch: { id: 'branch', name: 'Central Studio', currencyCode: 'INR', timeZoneId: 'Asia/Kolkata' } };
const expense = { id: 'expense', version: 'v1', requestId: 'original', spentOn: '2026-12-30', type: 'AC Repairing', amount: 1250.25, paymentMode: 'Cash', recipient: 'Repair team', paidBy: 'Alex Morgan', description: 'Routine maintenance', currencyCode: 'INR' };
let requests, rows, previewRows, fail;
beforeEach(() => {
  resetCsrf(); requests = []; rows = []; fail = ''; previewRows = [
    { row: 2, spentOn: '2026-12-30', type: 'Rent', amount: 1000, paymentMode: 'Cash', recipient: 'Owner', paidBy: 'Legacy Admin', description: '', errors: [], warnings: ['Description was not supplied in the source.'], status: 'Ready' },
    { row: 3, spentOn: '2026-12-30', type: 'Tea', amount: 100, paymentMode: 'Cash', recipient: 'Shop', paidBy: 'Legacy Admin', description: '', errors: [], warnings: [], status: 'PossibleDuplicate' },
    { row: 4, spentOn: '2026-12-30', type: 'Power', amount: 0, paymentMode: 'Cash', recipient: 'Utility', paidBy: 'Admin', description: '', errors: ['Amount is invalid.'], warnings: [], status: 'Invalid' },
  ];
  vi.stubGlobal('fetch', vi.fn(async (path, options = {}) => {
    requests.push({ path, options }); const json = (body, status = 200) => Response.json(body, { status }); const url = new URL(path, 'http://localhost');
    if (path === '/api/auth/csrf') return json({ token: 'csrf' });
    if (url.pathname === '/api/expenses/types') return json(['Rent', 'AC Repairing']);
    if (url.pathname === '/api/expenses/export') return new Response('Date,Type,Amount\n', { headers: { 'Content-Type': 'text/csv', 'Content-Disposition': 'attachment; filename="expenses.csv"' } });
    if (url.pathname === '/api/expenses/imports/preview') return json({ previewId: 'preview', fileName: 'legacy.xls', total: previewRows.length, rows: previewRows, warnings: previewRows.length ? ['This report has no Description column.'] : ['This file has headers but no expense records to import.'] });
    if (url.pathname === '/api/expenses/imports/preview/commit') {
      if (fail) return json({ title: fail }, 409); const body = JSON.parse(options.body);
      rows = previewRows.filter(row => body.selectedRows.includes(row.row)).map(row => ({ ...expense, ...row })); return json({ imported: rows.length, skipped: 0 });
    }
    if (options.method && options.method !== 'GET') {
      if (fail) return json({ title: fail }, 409); const body = JSON.parse(options.body); rows = [{ ...expense, ...body }]; return json(rows[0], options.method === 'POST' ? 201 : 200);
    }
    if (url.pathname === '/api/expenses') return json({ items: rows, total: rows.length, totalAmount: rows.reduce((sum, row) => sum + row.amount, 0) });
    throw Error(`Unexpected ${path}`);
  }));
  URL.createObjectURL = vi.fn(() => 'blob:local-export'); URL.revokeObjectURL = vi.fn(); vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => {});
});

it('adds an expense with the required report fields and reloads the register', async () => {
  const actor = userEvent.setup(); render(<Expenses session={session} />);
  await actor.type(screen.getByLabelText('Type of expense *'), 'AC Repairing'); await actor.type(screen.getByLabelText('Amount paid *'), '1250.25');
  await actor.type(screen.getByLabelText('Recipient name *'), 'Repair team'); await actor.type(screen.getByLabelText('Description *'), 'Routine maintenance');
  await actor.click(screen.getByRole('button', { name: 'Add expense' }));
  expect(await screen.findByRole('button', { name: 'Edit expense' })).toBeInTheDocument();
  const sent = requests.find(x => x.path === '/api/expenses' && x.options.method === 'POST');
  expect(JSON.parse(sent.options.body)).toMatchObject({ type: 'AC Repairing', amount: 1250.25, recipient: 'Repair team', paymentMode: 'Cash', description: 'Routine maintenance' });
  expect(sent.options.headers['X-CSRF-TOKEN']).toBe('csrf');
});

it('filters dates and exports all matching rows or all branch data explicitly', async () => {
  const actor = userEvent.setup(); render(<Expenses session={session} />);
  await actor.clear(screen.getByLabelText('From date')); await actor.type(screen.getByLabelText('From date'), '2026-01-01');
  await actor.click(screen.getByRole('button', { name: 'Filter', exact: true }));
  await actor.selectOptions(screen.getByLabelText('Export format'), 'csv'); await actor.click(screen.getByRole('button', { name: 'Export', exact: true }));
  await screen.findByText(/Export downloaded/); const filtered = requests.find(x => x.path.startsWith('/api/expenses/export?'));
  expect(filtered.path).not.toContain('pageSize'); expect(filtered.path).toContain('format=csv');
  await actor.selectOptions(screen.getByLabelText('Export scope'), 'all'); await actor.click(screen.getByRole('button', { name: 'Export', exact: true }));
  expect(requests.filter(x => x.path.startsWith('/api/expenses/export?')).at(-1).path).toBe('/api/expenses/export?format=csv');
  expect(URL.createObjectURL).toHaveBeenCalled();
});

async function upload(actor) {
  await actor.click(screen.getByRole('button', { name: 'Import', exact: true }));
  const file = new File(['<table>legacy report</table>'], 'legacy.xls', { type: 'application/vnd.ms-excel' });
  Object.defineProperty(file, 'text', { value: async () => '<table>legacy report</table>' });
  await actor.upload(screen.getByLabelText('Report file *'), file);
  expect(screen.getByLabelText('Report file *').files).toHaveLength(1);
  expect(screen.getByLabelText('Source system *')).toBeValid();
  expect(screen.getByLabelText('Report file *')).toBeValid();
  await actor.click(screen.getByRole('button', { name: 'Preview import' }));
  expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  await waitFor(() => expect(requests.some(x => x.path === '/api/expenses/imports/preview')).toBe(true));
}

it('previews import errors and defaults to ready rows while duplicates require selection', async () => {
  const actor = userEvent.setup(); render(<Expenses session={session} />); await upload(actor);
  expect(await screen.findByLabelText('Import row 2')).toBeChecked(); expect(screen.getByLabelText('Import row 3')).not.toBeChecked(); expect(screen.getByLabelText('Import row 4')).toBeDisabled();
  expect(screen.getByText('Amount is invalid.')).toBeInTheDocument(); expect(screen.getByText('This report has no Description column.')).toBeInTheDocument();
  await actor.click(screen.getByLabelText('Import row 3')); await actor.click(screen.getByRole('button', { name: 'Import 2 selected rows' }));
  expect(await screen.findByText(/Import complete: 2 expenses imported/)).toBeInTheDocument();
  const commit = requests.find(x => x.path.endsWith('/commit')); expect(JSON.parse(commit.options.body).selectedRows).toEqual([2, 3]);
  expect(screen.getByLabelText('From date')).toHaveValue('');
});

it('recognizes an empty source report without enabling import', async () => {
  previewRows = []; const actor = userEvent.setup(); render(<Expenses session={session} />); await upload(actor);
  expect(await screen.findByText('This file has headers but no expense records to import.')).toBeInTheDocument();
  expect(screen.getByRole('button', { name: 'Import 0 selected rows' })).toBeDisabled();
});

it('keeps an edit form and input visible after a stale version conflict', async () => {
  rows = [expense]; const actor = userEvent.setup(); render(<Expenses session={session} />);
  await actor.click(await screen.findByRole('button', { name: 'Edit expense' }));
  const dialog = screen.getByRole('dialog'); await actor.clear(within(dialog).getByLabelText('Description *')); await actor.type(within(dialog).getByLabelText('Description *'), 'Updated description');
  fail = 'This record changed. Reload before saving again.'; await actor.click(within(dialog).getByRole('button', { name: 'Save expense' }));
  expect(await within(dialog).findByRole('alert')).toHaveTextContent('This record changed.'); expect(within(dialog).getByLabelText('Description *')).toHaveValue('Updated description');
});

it('does not fetch expense records for receptionists', () => {
  render(<Expenses session={{ ...session, user: { ...session.user, roles: ['Receptionist'] } }} />);
  expect(screen.getByRole('alert')).toHaveTextContent('branch owners only'); expect(requests).toHaveLength(0);
});
