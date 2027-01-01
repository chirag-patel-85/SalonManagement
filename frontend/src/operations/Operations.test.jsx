import { beforeEach, expect, it, vi } from 'vitest';
import { fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import Catalogue from './Catalogue.jsx';
import Bookings, { BookingForm } from './Bookings.jsx';
import { resetCsrf } from '../api.js';
import { localInput, zonedIso } from './shared.jsx';

const branch = { id: 'branch', name: 'Central Studio', timeZoneId: 'Asia/Kolkata', currencyCode: 'INR' };
const session = { selectedBranch: branch, user: { roles: ['Owner'] } };
const category = { id: 'category', name: 'Hair', isActive: true, version: 'v1' };
const service = { id: 'service', name: 'Haircut', code: 'CUT', categoryId: 'category', categoryName: 'Hair', durationMinutes: 45, price: 650, membershipPrice: 600, rewardPoints: 0, audience: 'Everyone', isActive: true, version: 'v1' };
const provider = { id: 'provider', name: 'Sam Rivera', code: 'SAM', kind: 'Provider', phone: '7000000011', startMinute: 540, endMinute: 1200, workingDays: '1,2,3,4,5,6,7', isActive: true };
const client = { id: 'client', name: 'Maya Shah', phone: '7000000001', email: '', source: 'Walk-in', isActive: true, version: 'v1' };
const lookups = { categories: [category], services: [service], employees: [provider] };
let rows, requests, saveError;
beforeEach(() => {
  resetCsrf(); window.location.hash = ''; saveError = ''; requests = [];
  rows = { categories: [category], services: [service], employees: [provider], clients: [client], enquiries: [] };
  vi.stubGlobal('fetch', vi.fn(async (path, options = {}) => {
    requests.push({ path, options });
    const json = (data, status = 200) => new Response(JSON.stringify(data), { status, headers: { 'Content-Type': 'application/json' } });
    if (path === '/api/auth/csrf') return json({ token: 'csrf' });
    if (path === '/api/operations/lookups') return json({ ...lookups, categories: rows.categories, services: rows.services, employees: rows.employees });
    const url = new URL(path, 'http://localhost');
    if (url.pathname.endsWith('/appointments/check')) return json({ available: true, message: 'These times are available now.' });
    if (url.pathname.endsWith('/convert')) { rows.enquiries[0] = { ...rows.enquiries[0], status: 'Converted', clientId: client.id }; return json({ enquiry: rows.enquiries[0], client }); }
    if (url.pathname === '/api/operations/appointments/linked-appointment') return json({ id: 'linked-appointment', clientId: client.id, clientName: client.name, clientPhone: client.phone, total:650, status:'Completed', source:'Phone', notes:'Linked appointment notes', items:[{id:'item',serviceName:service.name,providerName:provider.name,startsAtUtc:'2026-12-30T04:30:00Z',endsAtUtc:'2026-12-30T05:00:00Z',durationMinutes:30,price:650}] });
    if (url.pathname === '/api/operations/appointments' || url.pathname === '/api/operations/calendar') {
      if (options.method === 'POST') return saveError ? json({ title: saveError }, 409) : json({ id: 'appointment' }, 201);
      return json({ items: [], total: 0 });
    }
    const [, resource, id] = url.pathname.match(/operations\/([^/]+)(?:\/([^/]+))?/) || [];
    if (!resource || !rows[resource]) throw Error(`Unexpected request ${path}`);
    if (options.method && options.method !== 'GET') {
      if (saveError) return json({ title: saveError }, 409);
      const body = { ...JSON.parse(options.body), id: id || `new-${resource}`, version: 'v2' };
      rows[resource] = id ? rows[resource].map(x => x.id === id ? body : x) : [...rows[resource], body];
      return json(body, id ? 200 : 201);
    }
    if (id) return json(rows[resource].find(x => x.id === id));
    const q = (url.searchParams.get('q') || '').toLowerCase(); const items = rows[resource].filter(x => x.name.toLowerCase().includes(q));
    return json(resource === 'categories' ? items : { items, total: items.length, page: 1, pageSize: 25 });
  }));
});

it('clears a client shortcut when its booking dialog closes', async () => {
  window.history.replaceState(null, '', '#/workspace/appointments?client=client');
  const actor = userEvent.setup(); render(<Bookings session={session} />);
  expect(await screen.findByRole('dialog')).toBeInTheDocument();
  await actor.click(screen.getByRole('button', { name: 'Cancel', exact: true }));
  expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
  expect(window.location.hash).toBe('#/workspace/appointments');
});

it('creates and edits a client through the form and reloads the persisted list', async () => {
  const actor = userEvent.setup(); render(<Catalogue kind="clients" session={session} />);
  await actor.click(await screen.findByRole('button', { name: 'Add client' }));
  await actor.type(screen.getByLabelText('Client name', { exact: false }), 'Nora Lee');
  await actor.type(screen.getByLabelText('Phone', { exact: false }), '7000000022');
  await actor.click(screen.getByRole('button', { name: 'Save client' }));
  expect(await screen.findByText('Nora Lee')).toBeInTheDocument();
  await actor.click(screen.getByRole('button', { name: 'Edit Nora Lee' }));
  await actor.clear(screen.getByLabelText('Client name', { exact: false }));
  await actor.type(screen.getByLabelText('Client name', { exact: false }), 'Nora Patel');
  await actor.click(screen.getByRole('button', { name: 'Save client' }));
  expect(await screen.findByText('Nora Patel')).toBeInTheDocument();
  expect(requests.find(x => x.options.method === 'PUT').options.headers['X-CSRF-TOKEN']).toBe('csrf');
});

it('keeps stale-record errors visible without closing the edit form', async () => {
  const actor = userEvent.setup(); render(<Catalogue kind="clients" session={session} />);
  await actor.click(await screen.findByRole('button', { name: 'Edit Maya Shah' }));
  saveError = 'This record changed. Reload before saving again.';
  await actor.click(screen.getByRole('button', { name: 'Save client' }));
  expect(await screen.findByRole('alert')).toHaveTextContent('This record changed.');
  expect(screen.getByRole('dialog')).toBeInTheDocument();
});

it('creates a category and service with numeric prices and duration', async () => {
  const actor = userEvent.setup(); render(<Catalogue kind="services" session={session} />);
  await actor.click(screen.getByRole('button', { name: 'Categories', exact: true }));
  await actor.click(await screen.findByRole('button', { name: 'Add category' }));
  await actor.type(screen.getByLabelText('Category name', { exact: false }), 'Skin');
  await actor.click(screen.getByRole('button', { name: 'Save category' }));
  expect(await screen.findByText('Skin')).toBeInTheDocument();
  await actor.click(screen.getByRole('button', { name: 'Services', exact: true }));
  await actor.click(await screen.findByRole('button', { name: 'Add service' }));
  await actor.type(screen.getByLabelText('Service name', { exact: false }), 'Facial');
  await actor.type(screen.getByLabelText('Service code', { exact: false }), 'FACIAL');
  await actor.selectOptions(screen.getByLabelText('Category', { exact: false }), 'new-categories');
  await actor.click(screen.getByRole('button', { name: 'Save service' }));
  expect(await screen.findByText('Facial')).toBeInTheDocument();
  const body = JSON.parse(requests.find(x => x.path === '/api/operations/services' && x.options.method === 'POST').options.body);
  expect(body.durationMinutes).toBe(30); expect(body.price).toBe(0);
});

it('shows staff/provider working-day controls and persists a staff record', async () => {
  const actor = userEvent.setup(); render(<Catalogue kind="employees" session={session} />);
  await actor.click(await screen.findByRole('button', { name: 'Add team member' }));
  await actor.type(screen.getByLabelText('Full name', { exact: false }), 'Jordan');
  await actor.type(screen.getByLabelText('Employee code', { exact: false }), 'JD');
  await actor.type(screen.getByLabelText('Phone', { exact: false }), '7000000033');
  await actor.selectOptions(screen.getByLabelText('Team member type'), 'Staff');
  await actor.click(screen.getByRole('checkbox', { name: 'Sun' }));
  await actor.click(screen.getByRole('button', { name: 'Save team member' }));
  expect(await screen.findByText('Jordan')).toBeInTheDocument();
  const body = JSON.parse(requests.find(x => x.path === '/api/operations/employees' && x.options.method === 'POST').options.body);
  expect(body.kind).toBe('Staff'); expect(body.workingDays).toContain('7'); expect(body.startMinute).toBe(540);
});

it('converts an enquiry and offers the linked client booking journey', async () => {
  rows.enquiries = [{ id: 'enquiry', name: 'Maya Shah', phone: '7000000001', subject: 'Haircut', followUpOn: '2030-01-07', status: 'Pending', temperature: 'Hot', version: 'v1' }];
  const actor = userEvent.setup(); render(<Catalogue kind="enquiries" session={session} />);
  await actor.click(await screen.findByRole('button', { name: 'Convert to client' }));
  expect(await screen.findByRole('link', { name: 'Book appointment' })).toHaveAttribute('href', '#/workspace/appointments?client=client');
  expect(await screen.findByRole('cell', { name: 'Converted', exact: true })).toBeInTheDocument();
});

it('checks and books using branch-local time converted to UTC', async () => {
  const actor = userEvent.setup(); const saved = vi.fn();
  render(<BookingForm date="2030-01-07" branch={branch} lookups={lookups} onClose={vi.fn()} onSaved={saved} />);
  await waitFor(() => expect(screen.getByRole('option', { name: 'Maya Shah · 7000000001' })).toBeInTheDocument());
  await actor.selectOptions(screen.getByLabelText('Client *', { exact: true }), 'client');
  await actor.selectOptions(screen.getByLabelText('Service *', { exact: true }), 'service');
  await actor.selectOptions(screen.getByLabelText('Provider *', { exact: true }), 'provider');
  await actor.click(screen.getByRole('button', { name: 'Check availability' }));
  expect(await screen.findByText('These times are available now.')).toBeInTheDocument();
  await actor.click(screen.getByRole('button', { name: 'Book appointment' }));
  await waitFor(() => expect(saved).toHaveBeenCalled());
  const body = JSON.parse(requests.find(x => x.path === '/api/operations/appointments' && x.options.method === 'POST').options.body);
  expect(body.items[0].startsAt).toBe('2030-01-07T04:30:00.000Z');
});

it('switches day, week and month calendar queries and retains provider filters', async () => {
  const actor = userEvent.setup(); render(<Bookings session={session} calendar />);
  await waitFor(() => expect(screen.queryByText('Loading records…')).not.toBeInTheDocument());
  fireEvent.change(screen.getByLabelText('Calendar date'), { target: { value: '2030-01-07' } });
  await actor.click(screen.getByRole('button', { name: 'Day', exact: true }));
  await actor.selectOptions(screen.getByLabelText('Filter by provider'), 'provider');
  await waitFor(() => expect(requests.some(x => x.path.includes('from=2030-01-07&to=2030-01-08') && x.path.includes('providerId=provider'))).toBe(true));
  await actor.click(screen.getByRole('button', { name: 'Month', exact: true }));
  expect(await screen.findByRole('heading', { name: 'January 2030' })).toBeInTheDocument();
});

it('hides catalogue management actions from receptionists', async () => {
  render(<Catalogue kind="services" session={{ ...session, user: { roles: ['Receptionist'] } }} />);
  expect(await screen.findByText('Haircut')).toBeInTheDocument();
  expect(screen.queryByRole('button', { name: 'Add service' })).not.toBeInTheDocument();
  expect(screen.queryByRole('button', { name: 'Edit Haircut' })).not.toBeInTheDocument();
});

it('uses branch time zone rather than browser time zone for scheduling', () => {
  expect(zonedIso('2030-01-07T10:00', 'Asia/Kolkata')).toBe('2030-01-07T04:30:00.000Z');
  expect(localInput('2030-01-06T19:00:00Z', 'Asia/Kolkata')).toBe('2030-01-07T00:30');
  expect(() => zonedIso('2030-03-10T02:30', 'America/New_York')).toThrow('does not exist');
});

it('opens an exact enquiry read-only and links its saved client',async()=>{rows.enquiries=[{id:'enquiry',name:'Maya Shah',phone:'7000000001',subject:'Saved enquiry subject',status:'Converted',temperature:'Warm',followUpOn:'2026-12-20',source:'Phone',response:'Saved follow-up',clientId:'client'}];window.history.replaceState(null,'','#/workspace/enquiries?enquiry=enquiry');const a=userEvent.setup();render(<Catalogue kind="enquiries" session={session}/>);const dialog=await screen.findByRole('dialog',{name:'Enquiry details'});expect(await within(dialog).findByText('Saved enquiry subject')).toBeInTheDocument();expect(within(dialog).getByRole('link',{name:'View linked client'})).toHaveAttribute('href','#/workspace/clients?profile=client');expect(within(dialog).queryByRole('button',{name:'Save enquiry'})).not.toBeInTheDocument();await a.click(within(dialog).getByRole('button',{name:'Close dialog'}));expect(window.location.hash).toBe('#/workspace/enquiries');});

it('opens an exact history appointment link and clears it on close',async()=>{window.history.replaceState(null,'','#/workspace/appointments?appointment=linked-appointment');const a=userEvent.setup();render(<Bookings session={session}/>);const dialog=await screen.findByRole('dialog',{name:'Maya Shah'});expect(within(dialog).getByText('Linked appointment notes')).toBeInTheDocument();expect(within(dialog).getByRole('link',{name:'Create invoice'})).toHaveAttribute('href','#/workspace/billing?appointment=linked-appointment');await a.click(within(dialog).getByRole('button',{name:'Close dialog'}));expect(window.location.hash).toBe('#/workspace/appointments');});
