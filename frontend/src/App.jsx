import { lazy, Suspense, useEffect, useState } from 'react';
import { ArrowLeft, ArrowRight, Building2, CalendarDays, ChartNoAxesCombined, Check, ChevronDown, CircleHelp, ClipboardList, CreditCard, Eye, EyeOff, LayoutDashboard, LoaderCircle, LogOut, Menu, MessageSquare, Package, Plus as PlusIcon, Scissors, Settings2, ShieldCheck, Sparkles, Users, X } from 'lucide-react';
import { api, resetCsrf } from './api.js';
import OperationsContent from './operations/OperationsContent.jsx';
import Billing from './billing/Billing.jsx';
import Stock from './stock/Stock.jsx';
import Products from './products/Products.jsx';
import AddStock from './purchasing/AddStock.jsx';
const Vendors = lazy(() => import('./vendors/Vendors.jsx'));
const Consumption = lazy(() => import('./consumption/Consumption.jsx'));
const DailyReport = lazy(() => import('./reports/DailyReport.jsx'));
const DaySummary = lazy(() => import('./reports/DaySummary.jsx'));
const BillingReport = lazy(() => import('./reports/BillingReport.jsx'));
const HistoryReport = lazy(() => import('./reports/HistoryReport.jsx'));
const ReceivedPendingReport = lazy(() => import('./reports/ReceivedPendingReport.jsx'));
const ServiceProviderReport = lazy(() => import('./reports/ServiceProviderReport.jsx'));
import Expenses from './expenses/Expenses.jsx';
import Packages from './packages/Packages.jsx';
import Management from './management/Management.jsx';
import ProviderPortal from './management/ProviderPortal.jsx';

const modules = [
  { id: 'coupons', name: 'Coupon', icon: CreditCard, group: 'manage', management: true },
  { id: 'memberships', name: 'Membership', icon: ShieldCheck, group: 'manage', management: true },
  { id: 'reminders', name: 'Service Reminder', icon: CalendarDays, group: 'manage', management: true },
  { id: 'salaries', name: 'Employee Salary', icon: CreditCard, group: 'manage', management: true },
  { id: 'providers', name: 'Service Provider', icon: Users, group: 'manage', management: true },
  { id: 'branches-management', name: 'Branches', icon: Building2, group: 'manage', management: true },
  { id: 'software-settings', name: 'Software settings', icon: Settings2, group: 'manage', management: true },
  { id: 'dashboard', name: 'Overview', icon: LayoutDashboard },
  { id: 'enquiries', name: 'Enquiries', icon: ClipboardList, phase: 2 },
  { id: 'appointments', name: 'Appointments', icon: CalendarDays, phase: 2 },
  { id: 'calendar', name: 'Calendar', icon: CalendarDays, phase: 2 },
  { id: 'services', name: 'Services', icon: Scissors, phase: 2, group: 'manage' },
  { id: 'employees', name: 'Staff & providers', icon: Users, phase: 2 },
  { id: 'billing', name: 'Billing', icon: CreditCard, phase: 3 },
  { id: 'clients', name: 'Clients', icon: Users, phase: 2 },
  { id: 'feedback', name: 'Feedback', icon: MessageSquare, phase: 7 },
  { id: 'consumption', name: 'Product consumption', icon: Package, group: 'products' },
  { id: 'vendors', name: 'Vendors', icon: Users, group: 'products' },
  { id: 'add-stock', name: 'Add stock', icon: Package, group: 'products' },
  { id: 'products', name: 'Product list', icon: Package, group: 'products' },
  { id: 'inventory', name: 'Products & stock', icon: Package, phase: 4 },
  { id: 'history-report', name: 'History', icon: ChartNoAxesCombined, group: 'reports' },
  { id: 'received-pending-report', name: 'Received pending payments', icon: ChartNoAxesCombined, group: 'reports' },
  { id: 'service-provider-report', name: 'Service provider report', icon: ChartNoAxesCombined, group: 'reports' },
  { id: 'billing-report', name: 'Billing report', icon: ChartNoAxesCombined, group: 'reports' },
  { id: 'day-summary', name: 'Day summary', icon: ChartNoAxesCombined, group: 'reports' },
  { id: 'reports', name: 'Reports', icon: ChartNoAxesCombined },
  { id: 'expenses', name: 'Expenses', icon: CreditCard, group: 'manage' },
  { id: 'packages', name: 'Packages', icon: Package, group: 'manage' },
];
const summaries = {
  coupons: 'Manage coupon discounts, limits, and validity.',
  memberships: 'Set membership prices, discounts, eligibility, and rewards.',
  reminders: 'Create service reminders and preview the next visits due.',
  salaries: 'Record employee salary history and review filtered totals.',
  providers: 'Manage your service providers, details, and working hours.',
  'branches-management': 'Review your assigned branches and salon details.',
  'software-settings': 'Manage reminders, reward conversion, and holidays.',

  packages: 'Build service packages, set their validity, and review their value.',
  expenses: 'Record salon expenses, review spending, and migrate your existing reports.',
  enquiries: 'Keep every conversation moving, from first enquiry to the next appointment.',
  appointments: 'Bring your team, services, and daily schedule into one place.',
  billing: 'Create bills and keep payments, advances, and balances in order.',
  clients: 'Make every visit personal with client profiles and visit history.',
  feedback: 'Listen to your clients and make every experience a little better.',
  consumption: 'Track salon product use, service providers and stock deductions.',
  vendors: 'Manage suppliers and review their linked stock purchases.',
  'add-stock': 'Receive vendor purchases and keep stock, costs and dues together.',
  products: 'Maintain your product catalogue, prices, volumes and barcodes.',
  inventory: 'Manage your products, purchases, and daily salon consumption.',
  'history-report': 'Review appointment, billing and client advance history.',
  'received-pending-report': 'Review later collections against earlier invoices and their correction history.',
  'service-provider-report': 'Review completed provider services and related clients and enquiries.',
  'billing-report': 'Review saved invoices, service/provider filters and current payments.',
  'day-summary': 'Review sales, collections, completed visits and expenses together.',
  reports: 'Understand your salon through sales, collection, and team reports.',
  calendar: 'A clear view of every provider and every appointment.',
  services: 'Your services, prices, categories, and durations.',
  employees: 'Bring your people and their working hours together.',
};

function Brand({ light = false }) {
  return <div className={`brand ${light ? 'brand-light' : ''}`}><span className="brand-mark"><Scissors size={23} strokeWidth={1.6} /></span><span>salon<span className="brand-sub">WORKSPACE</span></span></div>;
}
function Busy({ children = 'Opening your workspace…' }) {
  return <div className="loading-screen" role="status"><Brand /><LoaderCircle className="spin" size={26} /><p>{children}</p></div>;
}
function Alert({ message }) { return message ? <div className="alert" role="alert">{message}</div> : null; }
function SkipLink() {
  return <a className="skip-link" href="#main-content" onClick={event => {
    event.preventDefault();
    document.getElementById('main-content')?.focus();
  }}>Skip to content</a>;
}
function Login({ onLogin }) {
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [visible, setVisible] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  async function submit(event) {
    event.preventDefault(); setBusy(true); setError('');
    try { await api('/auth/login', { method: 'POST', body: { email, password } }); resetCsrf(); await onLogin(); }
    catch (error) { setError(error.message); }
    finally { setBusy(false); }
  }
  return <main className="login-page">
    <section className="login-story" aria-label="Welcome to Salon Workspace">
      <Brand light />
      <div className="story-content"><span className="eyebrow"><span className="tiny-line" /> A LITTLE MORE TIME FOR WHAT MATTERS</span><h1>Your salon.<br />Beautifully<br /><em>in order.</em></h1><p>A calm space for your team, your branches,<br className="desktop-break" /> and every client who walks through your door.</p></div>
      <div className="story-art" aria-hidden="true"><div className="arch arch-back" /><div className="arch arch-front"><span className="art-sun" /><span className="art-stem stem-one" /><span className="art-stem stem-two" /><span className="art-leaf leaf-one" /><span className="art-leaf leaf-two" /><span className="art-leaf leaf-three" /></div><div className="art-orbit" /><Sparkles className="art-sparkle" size={35} strokeWidth={1} /></div>
      <div className="story-footer"><span>Thoughtfully made for your everyday.</span><span>01 / WORKSPACE</span></div>
    </section>
    <section className="login-form-side"><div className="login-topnote"><ShieldCheck size={16} /> Your secure salon workspace</div><div className="login-form-wrap">
      <span className="section-kicker">WELCOME BACK</span><h2>A fresh start,<br />every day.</h2><p className="muted form-intro">Sign in to bring your day together.</p>
      <form onSubmit={submit} aria-label="Sign in">
        <Alert message={error} />
        <label htmlFor="email">Email or username</label><input id="email" type="text" autoComplete="username" placeholder="Email or username" value={email} onChange={e => setEmail(e.target.value)} required maxLength={256} disabled={busy} />
        <div className="password-label"><label htmlFor="password">Password</label><span>Case sensitive</span></div>
        <div className="password-input"><input id="password" type={visible ? 'text' : 'password'} autoComplete="current-password" placeholder="Enter your password" value={password} onChange={e => setPassword(e.target.value)} required maxLength={128} disabled={busy} /><button type="button" className="icon-button" aria-label={visible ? 'Hide password' : 'Show password'} onClick={() => setVisible(!visible)}>{visible ? <EyeOff size={18} /> : <Eye size={18} />}</button></div>
        <button className="button primary login-submit" disabled={busy}>{busy ? <><LoaderCircle className="spin" size={18} /> Signing in…</> : <>Sign in <ArrowRight size={18} /></>}</button>
      </form>
      <div className="signin-help"><CircleHelp size={17} /><p>Need access or help signing in?<br /><strong>Contact your salon administrator.</strong></p></div>
    </div><div className="login-bottom"><span>Salon Workspace</span><span>A better rhythm for your business.</span></div></section>
  </main>;
}

function BranchSelection({ session, branches, onSelect, onLogout, onBack }) {
  const [selected, setSelected] = useState(session.selectedBranch?.id || '');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  async function submit(event) {
    event.preventDefault(); if (!selected) return;
    setBusy(true); setError('');
    try { await onSelect(selected); } catch (e) { setError(e.message); } finally { setBusy(false); }
  }
  return <div className="branch-page"><header className="simple-header"><Brand /><button className="text-button" onClick={onLogout}><LogOut size={16} /> Sign out</button></header>
    <main className="branch-main" id="main-content" tabIndex={-1}>{onBack && <button className="text-button back-button" onClick={onBack}><ArrowLeft size={16} /> Back to workspace</button>}
      <span className="section-kicker">YOUR WORKSPACE</span><h1>Where are we<br /><em>working today?</em></h1><p className="muted">Welcome, {session.user.displayName.split(' ')[0]}. Choose a branch to get started.</p>
      <form onSubmit={submit}><Alert message={error} /><fieldset disabled={busy}><legend className="sr-only">Choose your branch</legend><div className="branch-grid">
        {branches.map(branch => <label key={branch.id} className={`branch-card ${selected === branch.id ? 'selected' : ''}`}><input type="radio" name="branch" value={branch.id} checked={selected === branch.id} onChange={() => setSelected(branch.id)} /><span className="branch-icon"><Building2 size={24} strokeWidth={1.5} /></span><span className="branch-radio">{selected === branch.id && <Check size={13} />}</span><strong>{branch.name}</strong><span>{branch.address}</span><span className="branch-code">{branch.code} <span>Active branch</span></span></label>)}
      </div></fieldset>
      {branches.length === 0 && <div className="empty-state"><Building2 size={30} /><h2>No branches assigned yet</h2><p>Ask your salon administrator to assign an active branch to your account.</p></div>}
      <div className="branch-action"><p><ShieldCheck size={16} /> Only branches assigned to you appear here.</p><button className="button primary" disabled={!selected || busy}>{busy ? <LoaderCircle className="spin" size={18} /> : <>Open workspace <ArrowRight size={17} /></>}</button></div>
      </form></main><footer className="simple-footer">One team. Every branch. A little more connected.</footer></div>;
}

function Workspace({ session, onChangeBranch, onLogout }) {
  const [route, setRoute] = useState(window.location.hash.replace('#/workspace/', '').split('?')[0] || 'dashboard');
  const [menuOpen, setMenuOpen] = useState(false);
  const [manageOpen, setManageOpen] = useState(['expenses', 'services', 'packages', 'coupons', 'memberships', 'reminders', 'salaries', 'providers', 'branches-management', 'software-settings'].includes(route));
  useEffect(() => { if (['expenses', 'services', 'packages', 'coupons', 'memberships', 'reminders', 'salaries', 'providers', 'branches-management', 'software-settings'].includes(route)) setManageOpen(true); }, [route]);
  const module = modules.find(x => x.id === route) || modules.find(item => item.id === 'dashboard');
  useEffect(() => { const update = () => { setRoute(window.location.hash.replace('#/workspace/', '').split('?')[0] || 'dashboard'); setMenuOpen(false); }; window.addEventListener('hashchange', update); return () => window.removeEventListener('hashchange', update); }, []);
  const branch = session.selectedBranch;
  const today = new Intl.DateTimeFormat('en', { weekday: 'long', day: 'numeric', month: 'long', timeZone: branch.timeZoneId }).format(new Date());
  if (session.user.roles.includes('ServiceProvider')) return <ProviderPortal session={session} onLogout={onLogout} onChangeBranch={onChangeBranch} />;
  return <div className="workspace"><aside id="workspace-navigation" className={`sidebar ${menuOpen ? 'open' : ''}`} onKeyDown={event => { if (event.key === 'Escape') setMenuOpen(false); }}><div className="sidebar-brand"><Brand light /><button className="icon-button mobile-close" aria-label="Close navigation" onClick={() => setMenuOpen(false)}><X size={20} /></button></div><span className="nav-caption">YOUR SALON</span><nav aria-label="Main navigation">{modules.filter(item => !item.group).map(item => <a key={item.id} href={`#/workspace/${item.id}`} className={`nav-item ${module.id === item.id || item.id === 'reports' && module.group === 'reports' ? 'active' : ''}`} aria-current={module.id === item.id || item.id === 'reports' && module.group === 'reports' ? 'page' : undefined}><item.icon size={19} strokeWidth={1.6} /><span>{item.name}</span>{item.id !== 'dashboard' && <span className="nav-dot" />}</a>)}{<><button className={`nav-item nav-manage-toggle ${module.group === 'manage' ? 'active' : ''}`} aria-expanded={manageOpen} aria-controls="manage-navigation" onClick={() => setManageOpen(value => !value)}><PlusIcon /><span>Add &amp; Manage</span><ChevronDown size={16} /></button><div id="manage-navigation" hidden={!manageOpen}>{session.user.roles.includes('Owner') && <a className={`nav-item nav-manage-item ${module.id === 'expenses' ? 'active' : ''}`} href="#/workspace/expenses" aria-current={module.id === 'expenses' ? 'page' : undefined}><CreditCard size={18} /><span>Expenses</span></a>}<a className={`nav-item nav-manage-item ${module.id === 'services' ? 'active' : ''}`} href="#/workspace/services" aria-current={module.id === 'services' ? 'page' : undefined}><Scissors size={18} /><span>Services</span></a><a className={`nav-item nav-manage-item ${module.id === 'packages' ? 'active' : ''}`} href="#/workspace/packages" aria-current={module.id === 'packages' ? 'page' : undefined}><Package size={18} /><span>Packages</span></a>{session.user.roles.includes('Owner') && modules.filter(item => item.management).map(item => <a key={item.id} className={`nav-item nav-manage-item ${module.id === item.id ? 'active' : ''}`} href={`#/workspace/${item.id}`} aria-current={module.id === item.id ? 'page' : undefined}><item.icon size={18} /><span>{item.name}</span></a>)}</div></>}</nav><div className="sidebar-note"><span className="note-icon"><Sparkles size={18} /></span><strong>Good things take shape.</strong><p>Your workspace is growing.<br />More tools are on their way.</p><span className="phase-pill">PHASE 03</span></div><div className="sidebar-profile"><span className="avatar">{session.user.displayName.split(' ').map(x => x[0]).slice(0, 2).join('')}</span><span><strong>{session.user.displayName}</strong><small>{session.user.roles.join(', ')}</small></span><button className="icon-button" aria-label="Sign out" onClick={onLogout}><LogOut size={18} /></button></div></aside>
    {menuOpen && <button className="mobile-scrim" aria-label="Close navigation" onClick={() => setMenuOpen(false)} />}
    <div className="workspace-body"><header className="workspace-header"><div className="breadcrumb"><button className="icon-button mobile-toggle" aria-label="Open navigation" aria-expanded={menuOpen} aria-controls="workspace-navigation" onClick={() => setMenuOpen(true)}><Menu size={21} /></button><span>Workspace</span><span>/</span><strong>{module.name}</strong></div><button className="branch-switch" onClick={onChangeBranch} aria-label="Change branch"><Building2 size={16} /><span>{branch.name}</span><ChevronDown size={15} /></button></header>
      <main className="dashboard-content" id="main-content" tabIndex={-1}><div className="page-heading"><div><span className="section-kicker">{module.id === 'dashboard' ? 'A NEW DAY, A LITTLE MORE POSSIBILITY' : 'YOUR SALON, CONNECTED'}</span><h1>{module.id === 'dashboard' ? `Hello, ${session.user.displayName.split(' ')[0]}.` : module.name}</h1><p className="muted">{module.id === 'dashboard' ? 'Your space to make every day run a little smoother.' : summaries[module.id]}</p></div><span className="today-label"><CalendarDays size={16} />{today}</span></div>
      {module.management ? <Management key={`${module.id}-${session.selectedBranch.id}`} moduleId={module.id} session={session} /> : module.id === 'packages' ? <Packages key={session.selectedBranch.id} session={session} /> : module.id === 'expenses' ? <Expenses key={session.selectedBranch.id} session={session} /> : module.id === 'history-report' ? <Suspense fallback={<p role="status">Loading history…</p>}><HistoryReport key={session.selectedBranch.id} session={session} /></Suspense> : module.id === 'received-pending-report' ? <Suspense fallback={<p role="status">Loading received payments…</p>}><ReceivedPendingReport key={session.selectedBranch.id} session={session} /></Suspense> : module.id === 'service-provider-report' ? <Suspense fallback={<p role="status">Loading service provider report…</p>}><ServiceProviderReport key={session.selectedBranch.id} session={session} /></Suspense> : module.id === 'billing-report' ? <Suspense fallback={<p role="status">Loading billing report…</p>}><BillingReport key={session.selectedBranch.id} session={session} /></Suspense> : module.id === 'day-summary' ? <Suspense fallback={<p role="status">Loading day summary…</p>}><DaySummary key={session.selectedBranch.id} session={session} /></Suspense> : module.id === 'reports' ? <Suspense fallback={<p role="status">Loading daily report…</p>}><DailyReport key={session.selectedBranch.id} session={session} /></Suspense> : module.id === 'consumption' ? <Suspense fallback={<p role="status">Loading product consumption…</p>}><Consumption key={session.selectedBranch.id} session={session} /></Suspense> : module.id === 'vendors' ? <Suspense fallback={<p role="status">Loading vendors…</p>}><Vendors key={session.selectedBranch.id} session={session} /></Suspense> : module.id === 'add-stock' ? <AddStock key={session.selectedBranch.id} session={session} /> : module.id === 'products' ? <Products key={session.selectedBranch.id} session={session} /> : module.id === 'inventory' ? <Stock key={session.selectedBranch.id} session={session} /> : module.id === 'billing' ? <Billing key={session.selectedBranch.id} session={session} /> : ['dashboard', 'services', 'employees', 'clients', 'enquiries', 'appointments', 'calendar'].includes(module.id) ? <OperationsContent moduleId={module.id} session={session} /> : <section className="module-placeholder"><span className="placeholder-icon"><module.icon size={35} strokeWidth={1.25} /></span><span className="subtle-tag">PLANNED FOR PHASE {module.phase}</span><h2>A little more is on its way.</h2><p>This module is part of the delivery plan.<br />It isn’t available in the current foundation release.</p><a className="button primary" href="#/workspace/dashboard">Back to overview <ArrowRight size={17} /></a></section>}
      <footer className="workspace-footer"><span>Salon Workspace</span><span>Built around your everyday.</span></footer></main></div></div>;
}
function StatusCard({ icon: Icon, title, text, detail }) { return <article className="status-card"><div className="status-card-top"><span className="status-icon"><Icon size={20} strokeWidth={1.5} /></span><Check size={15} className="success-check" /></div><h3>{title}</h3><strong>{detail}</strong><p>{text}</p></article>; }

export default function App() {
  const [session, setSession] = useState(null);
  const [branches, setBranches] = useState([]);
  const [screen, setScreen] = useState('loading');
  const [error, setError] = useState('');
  const [loggingOut, setLoggingOut] = useState(false);
  async function loadSession() {
    const me = await api('/auth/me');
    const assigned = await api('/branches');
    if (me.selectedBranch) await api('/workspace');
    setSession(me); setBranches(assigned); setError('');
    setScreen(me.selectedBranch ? 'workspace' : 'branches');
    if (!me.selectedBranch) window.location.hash = '#/branches';
  }
  async function boot() {
    setScreen('loading'); setError('');
    try { await loadSession(); }
    catch (e) { if (e.status === 401) setScreen('login'); else { setError(e.message); setScreen('failed'); } }
  }
  useEffect(() => { boot(); const expired = () => { setSession(null); setBranches([]); resetCsrf(); setScreen('login'); }; window.addEventListener('salon:session-expired', expired); return () => window.removeEventListener('salon:session-expired', expired); }, []);
  async function logout() {
    setLoggingOut(true); setError('');
    try { await api('/auth/logout', { method: 'POST' }); resetCsrf(); setSession(null); setBranches([]); setScreen('login'); window.location.hash = '#/login'; }
    catch (e) { setError(e.message); } finally { setLoggingOut(false); }
  }
  async function changeBranch() {
    setError('');
    try { setBranches(await api('/branches')); setScreen('branches'); window.location.hash = '#/branches'; }
    catch (e) { setError(e.message); }
  }
  async function selectBranch(branchId) {
    await api('/session/branch', { method: 'POST', body: { branchId } });
    window.location.hash = '#/workspace/dashboard';
    await loadSession();
  }
  if (screen === 'loading') return <Busy />;
  if (screen === 'failed') return <div className="loading-screen"><Brand /><Alert message={error} /><button className="button primary" onClick={boot}>Try again</button></div>;
  if (screen === 'login') return <Login onLogin={loadSession} />;
  return <><SkipLink />{error && <div className="global-alert"><Alert message={error} /><button className="icon-button" aria-label="Dismiss error" onClick={() => setError('')}><X size={18} /></button></div>}{loggingOut && <div className="operation-overlay" role="status"><LoaderCircle className="spin" /> Signing out…</div>}{screen === 'branches' ? <BranchSelection key={session.selectedBranch?.id || 'initial'} session={session} branches={branches} onSelect={selectBranch} onLogout={logout} onBack={session.selectedBranch ? () => { setScreen('workspace'); window.location.hash = '#/workspace/dashboard'; } : null} /> : <Workspace session={session} onChangeBranch={changeBranch} onLogout={logout} />}</>;
}
