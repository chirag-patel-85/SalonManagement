import { ArrowRight, CalendarDays, ClipboardList, Plus, Users } from 'lucide-react';
import Catalogue from './Catalogue.jsx';
import Services from '../services/Services.jsx';
import Clients from '../clients/Clients.jsx';
import Bookings from './Bookings.jsx';
import { Badge, Busy, ErrorBox, money, timeLabel, useRemote } from './shared.jsx';
import './operations.css';

function Dashboard({ session }) {
  const { data, loading, error } = useRemote('/operations/summary');
  if (loading) return <Busy />;
  return <><ErrorBox message={error} />{data && <>
    <div className="ops-stats"><article><CalendarDays size={23} /><span>Appointments today</span><strong>{data.appointmentsToday}</strong><a href="#/workspace/calendar">Open calendar <ArrowRight size={14} /></a></article><article><Users size={23} /><span>Active clients</span><strong>{data.activeClients}</strong><a href="#/workspace/clients">Client directory <ArrowRight size={14} /></a></article><article><ClipboardList size={23} /><span>Enquiries due</span><strong>{data.enquiriesDue}</strong><a href="#/workspace/enquiries">Follow up <ArrowRight size={14} /></a></article></div>
    <section className="ops-panel"><div className="section-heading ops-section-heading"><div><span className="section-kicker">{session.selectedBranch.name}</span><h2>On the schedule today</h2></div><a className="button primary compact" href="#/workspace/appointments"><Plus size={15} /> Appointments</a></div>
      {data.appointments.length === 0 ? <div className="ops-empty"><CalendarDays size={30} /><h2>Your day is ready to take shape.</h2><p>No appointments today. Choose a client and book their next visit.</p></div> : <div className="ops-table-wrap" role="region" aria-label="Records table" tabIndex={0}><table className="ops-table"><thead><tr><th>Client</th><th>Time</th><th>Services</th><th>Estimate</th><th>Status</th></tr></thead><tbody>{data.appointments.map(item => <tr key={item.id}><td><strong>{item.clientName}</strong></td><td>{timeLabel(item.startsAtUtc, session.selectedBranch.timeZoneId)}</td><td>{item.items.map(x => x.serviceName).join(', ')}</td><td>{money(item.total, session.selectedBranch.currencyCode)}</td><td><Badge value={item.status} /></td></tr>)}</tbody></table></div>}
    </section><div className="ops-quick-links"><a href="#/workspace/services">Service catalogue <ArrowRight size={15} /></a><a href="#/workspace/employees">Staff & providers <ArrowRight size={15} /></a><a href="#/workspace/calendar">Branch calendar <ArrowRight size={15} /></a></div>
  </>}</>;
}

export default function OperationsContent({ moduleId, session }) {
  if (moduleId === 'services') return <Services key={session.selectedBranch.id} session={session} />;
  if (moduleId === 'clients') return <Clients key={session.selectedBranch.id} session={session} />;
  if (moduleId === 'dashboard') return <Dashboard session={session} />;
  if (moduleId === 'calendar' || moduleId === 'appointments') return <Bookings key={`${moduleId}-${session.selectedBranch.id}`} session={session} calendar={moduleId === 'calendar'} />;
  return <Catalogue key={`${moduleId}-${session.selectedBranch.id}`} session={session} kind={moduleId} />;
}
