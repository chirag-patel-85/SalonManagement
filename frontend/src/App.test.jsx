import { beforeEach, expect, it, vi } from 'vitest';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import App from './App.jsx';
import { resetCsrf } from './api.js';

const branches = [
  { id: 'central', code: 'CENTRAL', name: 'Central Studio', address: '12 Studio Avenue', timeZoneId: 'Asia/Kolkata', currencyCode: 'INR' },
  { id: 'riverside', code: 'RIVERSIDE', name: 'Riverside Studio', address: '48 River Road', timeZoneId: 'Asia/Kolkata', currencyCode: 'INR' },
];
const user = { id: 'user', displayName: 'Alex Morgan', email: 'owner@salon.local', roles: ['Owner'] };
let signedIn, selected, rejectLogin, requests;
beforeEach(() => {
  signedIn = false; selected = null; rejectLogin = false; requests = [];
  resetCsrf(); window.location.hash = '';
  vi.stubGlobal('fetch', vi.fn(async (path, options = {}) => {
    requests.push({ path, options });
    const json = (body, status = 200) => new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } });
    if (path === '/api/auth/csrf') return json({ token: 'test-token' });
    if (path === '/api/auth/login') { if (rejectLogin) return json({ title: 'Email or password is incorrect.' }, 401); signedIn = true; return json({ message: 'Signed in.' }); }
    if (!signedIn) return json({}, 401);
    if (path === '/api/auth/me') return json({ user, selectedBranch: selected, expiresAtUtc: '2030-01-01T00:00:00Z' });
    if (path === '/api/branches') return json(branches);
    if (path === '/api/session/branch') { selected = branches.find(x => x.id === JSON.parse(options.body).branchId); return json(selected); }
    if (path === '/api/workspace') return json({ branch: selected, status: 'foundation' });
    if (path === '/api/operations/summary') return json({ appointmentsToday: 0, activeClients: 1, enquiriesDue: 0, appointments: [] });
    if (path.startsWith('/api/stock/')) return json({ items: [], total: 0 });
    if (path.startsWith('/api/expenses/types')) return json([]);
    if (path.startsWith('/api/expenses?')) return json({ items: [], total: 0, totalAmount: 0 });
    if (path.startsWith('/api/operations/packages?')) return json({ items: [], total: 0 });
    if (path === '/api/auth/logout') { signedIn = false; return new Response(null, { status: 204 }); }
    throw Error(`Unexpected request ${path}`);
  }));
});

async function signIn() {
  const actor = userEvent.setup();
  render(<App />);
  await actor.type(await screen.findByLabelText('Email or username'), 'owner@salon.local');
  await actor.type(screen.getByLabelText('Password', { exact: true }), 'LocalDemo!2026');
  await actor.click(screen.getByRole('button', { name: 'Sign in', exact: true }));
  return actor;
}

it('shows a useful error for invalid credentials and keeps the form available', async () => {
  rejectLogin = true;
  await signIn();
  expect(await screen.findByRole('alert')).toHaveTextContent('Email or password is incorrect.');
  expect(screen.getByRole('button', { name: 'Sign in', exact: true })).toBeEnabled();
});

it('signs in, requires a branch, switches branches, and signs out', async () => {
  const actor = await signIn();
  const open = await screen.findByRole('button', { name: 'Open workspace' });
  expect(open).toBeDisabled();
  await actor.click(screen.getByRole('radio', { name: /Central Studio/ }));
  await actor.click(open);
  expect(await screen.findByRole('heading', { name: 'Hello, Alex.' })).toBeInTheDocument();
  expect(screen.getByRole('button', { name: 'Change branch' })).toHaveTextContent('Central Studio');
  await actor.click(screen.getByRole('button', { name: 'Change branch' }));
  await actor.click(await screen.findByRole('radio', { name: /Riverside Studio/ }));
  await actor.click(screen.getByRole('button', { name: 'Open workspace' }));
  await waitFor(() => expect(screen.getByRole('button', { name: 'Change branch' })).toHaveTextContent('Riverside Studio'));
  await actor.click(screen.getByRole('button', { name: 'Sign out' }));
  expect(await screen.findByLabelText('Email or username')).toBeInTheDocument();
  expect(requests.filter(x => x.options.method === 'POST').every(x => x.options.headers['X-CSRF-TOKEN'] === 'test-token')).toBe(true);
});

it('restores the selected branch after a page reload', async () => {
  signedIn = true; selected = branches[1];
  render(<App />);
  expect(await screen.findByRole('heading', { name: 'Hello, Alex.' })).toBeInTheDocument();
  expect(screen.getByRole('button', { name: 'Change branch' })).toHaveTextContent('Riverside Studio');
});

it('recovers when the session expires', async () => {
  signedIn = true; selected = branches[0];
  render(<App />);
  await screen.findByRole('heading', { name: 'Hello, Alex.' });
  signedIn = false;
  await userEvent.click(screen.getByRole('button', { name: 'Change branch' }));
  expect(await screen.findByLabelText('Email or username')).toBeInTheDocument();
});

it('opens the working stock workspace', async () => {
  signedIn = true; selected = branches[0];
  render(<App />);
  await screen.findByRole('heading', { name: 'Hello, Alex.' });
  await userEvent.click(screen.getByRole('link', { name: 'Products & stock', exact: true }));
  expect(await screen.findByRole('heading', { name: 'Available stock' })).toBeInTheDocument();
  expect(screen.getByRole('button', { name: 'Import stock' })).toBeInTheDocument();
});

it('opens Expenses as the first Add & Manage item', async () => {
  signedIn = true; selected = branches[0]; render(<App />);
  await screen.findByRole('heading', { name: 'Hello, Alex.' });
  const actor = userEvent.setup(); await actor.click(screen.getByRole('button', { name: 'Add & Manage', exact: true }));
  await actor.click(screen.getByRole('link', { name: 'Expenses', exact: true }));
  expect(await screen.findByRole('heading', { name: 'Expenses', level: 1 })).toBeInTheDocument();
  expect(screen.getByRole('button', { name: 'Add expense' })).toBeInTheDocument();
  await actor.click(screen.getByRole('link', { name: 'Packages', exact: true }));
  expect(await screen.findByRole('heading', { name: 'Packages', level: 1 })).toBeInTheDocument();
  expect(screen.getByRole('button', { name: 'Create package', exact: true })).toBeInTheDocument();
  expect(screen.getByRole('link', { name: 'Packages', exact: true })).toHaveAttribute('aria-current', 'page');
  expect(screen.getByRole('link', { name: 'Expenses', exact: true })).not.toHaveAttribute('aria-current');
});

it('accepts the admin username without email-format validation',async()=>{const actor=userEvent.setup();render(<App/>);await actor.type(await screen.findByLabelText('Email or username'),'admin');await actor.type(screen.getByLabelText('Password',{exact:true}),'Admin@123');await actor.click(screen.getByRole('button',{name:'Sign in',exact:true}));await screen.findByRole('button',{name:'Open workspace'});const request=requests.find(r=>r.path==='/api/auth/login');expect(JSON.parse(request.options.body)).toEqual({email:'admin',password:'Admin@123'});});
