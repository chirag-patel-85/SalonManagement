import { useState } from 'react';
import { Banknote, Coins, FileText, Plus, Printer, Receipt, Trash2 } from 'lucide-react';
import { api } from '../api.js';
import { Badge, Busy, Dialog, ErrorBox, dayLabel, localInput, money, useDebounced, useRemote } from '../operations/shared.jsx';
import Autocomplete from '../components/Autocomplete.jsx';
import './billing.css';

const root = '/billing';
const dateText = (value, zone) => value ? dayLabel(localInput(value, zone).slice(0, 10), { year: 'numeric' }) : '—';

function Field({ label, name, children, errors = {} }) {
  return <div className="ops-field"><label htmlFor={`billing-${name}`}>{label}</label>{children}{errors[name] && <span className="ops-field-error" id={`billing-${name}-error`}>{errors[name][0]}</span>}</div>;
}

const clientText = item => `${item.name} · ${item.phone}`;
const invoiceText = item => item.number;

function ClientPicker({ value, onChange, disabled }) {
  return <Autocomplete id="billing-clientId" label="Client *" required value={value} onChange={onChange} disabled={disabled}
    searchPath="/operations/clients?active=true&pageSize=20" itemPath="/operations/clients" getText={clientText} placeholder="Search client name or phone" />;
}

function InvoiceEditor({ record, appointmentId, clientId: initialClient, currency, onClose, onSaved }) {
  const [requestId] = useState(record?.requestId || crypto.randomUUID());
  const [clientId, setClient] = useState(record?.clientId || initialClient || '');
  const linked = record?.appointmentId || appointmentId;
  const appointment = useRemote(linked ? `/operations/appointments/${linked}` : '/operations/clients?active=true&pageSize=1');
  const [lines, setLines] = useState(record?.lines.map(x => (x.productId ? { productId: x.productId, quantity: x.quantity } : { serviceId: x.serviceId, quantity: x.quantity })) || [{ serviceId: '', quantity: 1 }]);
  const [kind, setKind] = useState(record?.discountKind || 'None'); const [discount, setDiscount] = useState(record?.discountValue || 0);
  const [tax, setTax] = useState(record?.taxPercent || 0); const [dueOn, setDue] = useState(record?.dueOn || ''); const [notes, setNotes] = useState(record?.notes || '');
  const [busy, setBusy] = useState(false); const [error, setError] = useState(''); const [errors, setErrors] = useState({});
  const selectedClient = linked ? appointment.data?.clientId || clientId : clientId;
  async function save(event) {
    event.preventDefault(); setBusy(true); setError(''); setErrors({});
    try {
      const result = await api(`${root}/invoices${record ? `/${record.id}` : ''}`, { method: record ? 'PUT' : 'POST', body: {
        requestId, clientId: selectedClient, appointmentId: linked || null, lines: linked ? [] : lines.map(x => ({ ...x, ...(x.productId !== undefined ? { serviceId: null } : {}), quantity: Number(x.quantity) })),
        discountKind: kind, discountValue: Number(discount), taxPercent: Number(tax), dueOn: dueOn || null, notes, version: record?.version || null,
      } }); onSaved(result);
    } catch (e) { setError(e.message); setErrors(e.fieldErrors || {}); } finally { setBusy(false); }
  }
  const attributes = name => ({ id: `billing-${name}`, 'aria-invalid': errors[name] ? true : undefined, 'aria-describedby': errors[name] ? `billing-${name}-error` : undefined });
  return <Dialog title={record ? 'Edit draft invoice' : 'Create invoice'} wide onClose={() => !busy && onClose()}><form onSubmit={save} className="ops-form">
    <ErrorBox message={error || appointment.error} errors={errors} fieldPrefix="billing-" />
    <p className="ops-hint">Save a draft to review the server-calculated totals before issuing. Issued invoices keep their service prices and client details.</p>
    <fieldset disabled={busy}><div className="ops-form-grid"><ClientPicker value={selectedClient} onChange={setClient} disabled={Boolean(linked)} /></div>
    {linked ? <section className="billing-source"><strong>From completed appointment</strong><p>{appointment.loading ? 'Loading services…' : appointment.data?.items?.map(x => x.serviceName).join(', ')}</p><span>Uses saved appointment prices and providers.</span></section> : <div className="billing-lines">{lines.map((line, index) => <div className="billing-line" key={index}>
      <Autocomplete id={`billing-service-${index}`} label={`${line.productId !== undefined ? 'Product' : 'Service'} ${index + 1} *`} required value={line.productId !== undefined ? line.productId : line.serviceId}
        onChange={id => setLines(old => old.map((x, i) => i === index ? line.productId !== undefined ? { ...x, productId: id } : { ...x, serviceId: id } : x))}
        searchPath={line.productId !== undefined ? "/stock/products?availableOnly=true&pageSize=20" : "/operations/services?active=true&pageSize=20"} itemPath={line.productId !== undefined ? "/stock/products" : "/operations/services"}
        secondary={item => `${item.code || ''} · ${money(item.salePrice ?? item.price, currency)}`} placeholder={line.productId !== undefined ? "Search product name" : "Search service name or code"} />
      <Field label="Quantity *" name={`quantity-${index}`}><input id={`billing-quantity-${index}`} type="number" min="1" max="1000" required value={line.quantity} onChange={e => setLines(old => old.map((x, i) => i === index ? { ...x, quantity: e.target.value } : x))} /></Field>
      <button type="button" className="icon-button" aria-label={`Remove ${line.productId !== undefined ? 'product' : 'service'} ${index + 1}`}  disabled={lines.length === 1} onClick={() => setLines(old => old.filter((_, i) => i !== index))}><Trash2 size={17} /></button>
    </div>)}<button type="button" className="text-button" disabled={lines.length >= 100} onClick={() => setLines(old => [...old, { serviceId: '', quantity: 1 }])}><Plus size={16} /> Add service</button><button type="button" className="text-button" disabled={lines.length >= 100} onClick={() => setLines(old => [...old, { productId: '', quantity: 1 }])}><Plus size={16} /> Add product</button><p className="ops-hint">Products use whole pack quantities. Issuing deducts stock in earliest-expiry order; undated lots are used last. Voiding restores the same lots.</p></div>}
    <div className="ops-form-grid"><Field label="Discount type" name="discountKind"><select id="billing-discountKind" value={kind} onChange={e => { setKind(e.target.value); setDiscount(0); }}><option>None</option><option>Fixed</option><option>Percent</option></select></Field>
      <Field label={kind === 'Percent' ? 'Discount (%)' : 'Discount amount'} name="discountValue" errors={errors}><input {...attributes('discountValue')} type="number" min="0" max={kind === 'Percent' ? 100 : 1000000000} step="0.01" required disabled={kind === 'None'} value={discount} onChange={e => setDiscount(e.target.value)} /></Field>
      <Field label="Tax (%) — added after discount" name="taxPercent" errors={errors}><input {...attributes('taxPercent')} type="number" min="0" max="100" step="0.01" required value={tax} onChange={e => setTax(e.target.value)} /></Field>
      <Field label="Payment due date" name="dueOn"><input id="billing-dueOn" type="date" value={dueOn} onChange={e => setDue(e.target.value)} /></Field>
      <div className="ops-field full-width"><label htmlFor="billing-notes">Invoice notes</label><textarea {...attributes('notes')} rows={3} maxLength={2000} value={notes} onChange={e => setNotes(e.target.value)} /></div></div>
    <p className="ops-hint">Tax defaults to 0%. Enter the applicable rate explicitly. Amounts use two decimal places; tax is exclusive of service prices.</p></fieldset>
    <footer className="ops-form-footer"><button type="button" className="button secondary" onClick={onClose} disabled={busy}>Cancel</button><button className="button primary" disabled={busy || (linked && appointment.loading)}>{busy ? 'Saving…' : 'Save draft'}</button></footer>
  </form></Dialog>;
}

function PaymentForm({ invoice, initialClient, onClose, onSaved }) {
  const [clientId, setClient] = useState(invoice?.clientId || initialClient || ''); const [requestId] = useState(crypto.randomUUID());
  const [amount, setAmount] = useState(invoice?.due || ''); const [method, setMethod] = useState('Cash'); const [reference, setReference] = useState(''); const [notes, setNotes] = useState('');
  const [busy, setBusy] = useState(false); const [error, setError] = useState(''); const [errors, setErrors] = useState({});
  async function save(e) {
    e.preventDefault(); setBusy(true); setError(''); setErrors({});
    try { onSaved(await api(`${root}/payments`, { method: 'POST', body: { requestId, clientId, amount: Number(amount), method, reference, notes, invoiceId: invoice?.id || null, invoiceVersion: invoice?.version || null } })); }
    catch (e) { setError(e.message); setErrors(e.fieldErrors || {}); } finally { setBusy(false); }
  }
  return <Dialog title={invoice ? 'Receive invoice payment' : 'Receive client advance'} onClose={() => !busy && onClose()}><form className="ops-form" onSubmit={save}>
    <ErrorBox message={error} errors={errors} fieldPrefix="billing-" /><p className="ops-hint">{invoice ? `${invoice.number} · Outstanding ${money(invoice.due, invoice.currencyCode)}. Record each payment method separately for split payments.` : 'This receipt remains unused client credit until you apply it to an issued invoice.'} Recording a receipt does not charge a card or initiate a bank transfer.</p>
    <fieldset disabled={busy}><div className="ops-form-grid"><ClientPicker value={clientId} onChange={setClient} disabled={Boolean(invoice)} />
      <Field label="Amount received *" name="amount" errors={errors}><input id="billing-amount" aria-invalid={errors.amount ? true : undefined} aria-describedby={errors.amount ? 'billing-amount-error' : undefined} type="number" required min="0.01" max={invoice?.due || 1000000000} step="0.01" value={amount} onChange={e => setAmount(e.target.value)} /></Field>
      <Field label="Payment method" name="method"><select id="billing-method" value={method} onChange={e => setMethod(e.target.value)}>{['Cash', 'Card', 'UPI', 'BankTransfer', 'Other'].map(x => <option key={x}>{x}</option>)}</select></Field>
      <Field label={`Transaction reference${method !== 'Cash' ? ' *' : ''}`} name="reference"><input id="billing-reference" maxLength={120} required={method !== 'Cash'} value={reference} onChange={e => setReference(e.target.value)} /></Field>
      <Field label="Receipt notes" name="notes"><textarea id="billing-notes" maxLength={1000} value={notes} onChange={e => setNotes(e.target.value)} /></Field>
    </div></fieldset><footer className="ops-form-footer"><button type="button" className="button secondary" disabled={busy} onClick={onClose}>Cancel</button><button className="button primary" disabled={busy}>{busy ? 'Saving…' : 'Save receipt'}</button></footer>
  </form></Dialog>;
}

function ApplyCredit({ payment, onClose, onSaved }) {
  const [invoice, setInvoice] = useState(null); const [amount, setAmount] = useState(''); const [requestId] = useState(crypto.randomUUID());
  const [busy, setBusy] = useState(false); const [error, setError] = useState('');
  async function save(e) {
    e.preventDefault(); if (!invoice) return; setBusy(true); setError('');
    try { onSaved(await api(`${root}/payments/${payment.id}/allocate`, { method: 'POST', body: { invoiceId: invoice.id, requestId, amount: Number(amount), invoiceVersion: invoice.version, paymentVersion: payment.version } })); }
    catch (e) { setError(e.message); } finally { setBusy(false); }
  }
  return <Dialog title="Apply advance credit" onClose={() => !busy && onClose()}><form onSubmit={save} className="ops-form"><ErrorBox message={error} />
    <p className="ops-hint">{payment.number} · {payment.clientName} · Available {money(payment.available, payment.currencyCode)}</p><fieldset disabled={busy}>
    <Autocomplete id="billing-invoiceId" label="Outstanding invoice *" required value={invoice?.id || ''}
      onChange={(_, selected) => { setInvoice(selected); setAmount(selected ? Math.min(payment.available, selected.due) : ''); }}
      searchPath={`${root}/invoices?clientId=${payment.clientId}&status=Due&pageSize=20`} itemPath={`${root}/invoices`}
      getText={invoiceText} secondary={item => `Due ${money(item.due, item.currencyCode)}`} placeholder="Search invoice number" />
    <Field label="Credit to apply *" name="amount"><input id="billing-amount" type="number" required min="0.01" max={Math.min(payment.available, invoice?.due || payment.available)} step="0.01" value={amount} onChange={e => setAmount(e.target.value)} /></Field></fieldset>
    <footer className="ops-form-footer"><button className="button secondary" type="button" disabled={busy} onClick={onClose}>Cancel</button><button className="button primary" disabled={busy || !invoice}>{busy ? 'Applying…' : 'Apply credit'}</button></footer>
  </form></Dialog>;
}

function Correction({ kind, record, onClose, onSaved }) {
  const [reason, setReason] = useState(''); const [busy, setBusy] = useState(false); const [error, setError] = useState('');
  async function save(e) { e.preventDefault(); setBusy(true); setError(''); try {
    onSaved(await api(`${root}/${kind === 'void' ? 'invoices' : 'payments'}/${record.id}/${kind}`, { method: 'POST', body: { version: record.version, reason } }));
  } catch (e) { setError(e.message); } finally { setBusy(false); } }
  return <Dialog title={kind === 'void' ? 'Void invoice' : 'Reverse receipt'} onClose={() => !busy && onClose()}><form className="ops-form" onSubmit={save}><ErrorBox message={error} />
    <p className="ops-hint">{kind === 'void' ? 'The invoice stays in history. Its payment allocations are released back to client advance credit. No money is refunded.' : 'Use this to correct an incorrectly recorded receipt. Its allocations will be reversed and invoice dues will reopen. This does not send a refund.'}</p>
    <Field label="Correction reason *" name="reason"><textarea id="billing-reason" required minLength={5} maxLength={500} value={reason} disabled={busy} onChange={e => setReason(e.target.value)} /></Field>
    <footer className="ops-form-footer"><button className="button secondary" type="button" disabled={busy} onClick={onClose}>Keep record</button><button className="button danger" disabled={busy}>{busy ? 'Saving…' : kind === 'void' ? 'Void invoice' : 'Reverse receipt'}</button></footer>
  </form></Dialog>;
}

function DocumentDetail({ kind, id, session, onClose, onEdit, onPay, onApply, onCorrect, refresh, onChanged }) {
  const remote = useRemote(`${root}/${kind}/${id}`, refresh); const [busy, setBusy] = useState(false); const [error, setError] = useState('');
  const item = remote.data; const invoice = kind === 'invoices'; const owner = session.user.roles.includes('Owner');
  async function issue() { setBusy(true); setError(''); try { await api(`${root}/invoices/${id}/issue`, { method: 'POST', body: { version: item.version } }); onChanged(); } catch (e) { setError(e.message); } finally { setBusy(false); } }
  return <Dialog title={item ? item.number || 'Draft invoice' : 'Loading document'} wide onClose={() => !busy && onClose()}><div className="ops-detail billing-document">
    <ErrorBox message={remote.error || error} />{remote.loading ? <Busy /> : item && <>
      <div className="billing-document-heading"><div><span className="section-kicker">{invoice ? 'INVOICE' : 'PAYMENT RECEIPT'}</span><h3>{item.number || 'Draft · not issued'}</h3><p>{item.branchName}</p>{invoice && <p>{item.branchAddress}</p>}</div><div><Badge value={invoice ? item.status : item.status} /><p>{dateText(item.issuedAtUtc || item.createdAtUtc, item.timeZoneId)}</p><span>{item.currencyCode}</span></div></div>
      <div className="billing-client"><strong>{item.clientName}</strong><span>{item.clientPhone}</span>{item.clientAddress && <span>{item.clientAddress}</span>}</div>
      {invoice ? <><div className="ops-table-wrap" role="region" aria-label="Invoice items" tabIndex={0}><table className="ops-table"><thead><tr><th>Service / product</th><th>Qty</th><th>Unit price</th><th>Amount</th></tr></thead><tbody>{item.lines.map(line => <tr key={line.id}><td><strong>{line.description}</strong>{line.providerName && <small>{line.providerName}</small>}</td><td>{line.quantity}</td><td>{money(line.unitPrice, item.currencyCode)}</td><td>{money(line.total, item.currencyCode)}</td></tr>)}</tbody></table></div>
        <dl className="billing-totals"><div><dt>Subtotal</dt><dd>{money(item.subtotal, item.currencyCode)}</dd></div><div><dt>Discount {item.discountKind === 'Percent' && `(${item.discountValue}%)`}</dt><dd>−{money(item.discount, item.currencyCode)}</dd></div><div><dt>Tax ({item.taxPercent}%)</dt><dd>{money(item.tax, item.currencyCode)}</dd></div><div className="billing-grand-total"><dt>Total</dt><dd>{money(item.total, item.currencyCode)}</dd></div>{item.status === 'Issued' && <><div><dt>Paid</dt><dd>{money(item.paid, item.currencyCode)}</dd></div><div><dt>Outstanding</dt><dd>{money(item.due, item.currencyCode)}</dd></div></>}</dl>
        <p className="ops-hint">{item.dueOn ? `Due ${dayLabel(item.dueOn, { year: 'numeric' })}. ` : ''}{item.status === 'Draft' ? 'Review totals and issue to create the receivable.' : `Payment status: ${item.paymentStatus}.`}</p>
      </> : <><dl className="billing-totals"><div className="billing-grand-total"><dt>Received</dt><dd>{money(item.amount, item.currencyCode)}</dd></div><div><dt>Unused advance credit</dt><dd>{money(item.available, item.currencyCode)}</dd></div></dl><p>{item.method} {item.reference && `· ${item.reference}`}</p></>}
      {item.notes && <p className="appointment-notes">{item.notes}</p>}
      {item.allocations.length > 0 && <section className="billing-history"><h3>Allocation history</h3>{item.allocations.map(x => <article key={x.id}><strong>{invoice ? x.receiptNumber : x.invoiceNumber}</strong><span>{money(x.amount, item.currencyCode)}</span><Badge value={x.reversedAtUtc ? 'Reversed' : 'Applied'} />{x.reversalReason && <small>{x.reversalReason}</small>}</article>)}</section>}
      {(item.voidReason || item.reversalReason) && <p className="alert" role="note">{item.voidReason || item.reversalReason}</p>}
      <footer className="ops-form-footer billing-document-actions"><button className="button secondary" onClick={() => window.print()}><Printer size={16} /> Print / save PDF</button>
        {invoice && item.status === 'Draft' && <><button className="button secondary" disabled={busy} onClick={() => onEdit(item)}>Edit draft</button><button className="button primary" disabled={busy} onClick={issue}>{busy ? 'Issuing…' : 'Issue invoice'}</button></>}
        {invoice && item.status === 'Issued' && item.due > 0 && <button className="button primary" onClick={() => onPay(item)}>Receive payment</button>}
        {!invoice && item.available > 0 && <button className="button primary" onClick={() => onApply(item)}>Apply credit</button>}
        {owner && ((invoice && item.status !== 'Void') || (!invoice && !item.reversedAtUtc)) && <button className="button danger" disabled={busy} onClick={() => onCorrect(invoice ? 'void' : 'reverse', item)}>{invoice ? 'Void invoice' : 'Reverse receipt'}</button>}
      </footer>
    </>}
  </div></Dialog>;
}

export default function Billing({ session }) {
  const parameters = new URLSearchParams(window.location.hash.split('?')[1] || '');
  const [clientId, setClientId] = useState(parameters.get('client') || ''); const [tab, setTab] = useState(parameters.has('payment') ? 'payments' : 'invoices');
  const [search, setSearch] = useState(''); const q = useDebounced(search); const [status, setStatus] = useState(''); const [page, setPage] = useState(1);
  const [refresh, setRefresh] = useState(0); const [dialog, setDialog] = useState(parameters.get('appointment') ? { type: 'edit', appointmentId: parameters.get('appointment') } : parameters.get('invoice') ? { type: 'detail', kind: 'invoices', id: parameters.get('invoice') } : parameters.get('payment') ? { type: 'detail', kind: 'payments', id: parameters.get('payment') } : null);
  const [notice, setNotice] = useState(''); const branch = session.selectedBranch;
  const params = new URLSearchParams({ page, pageSize: 25, q }); if (clientId) params.set('clientId', clientId); if (tab === 'invoices' && status) params.set('status', status); if (tab === 'advances') params.set('availableOnly', true);
  const remote = useRemote(`${root}/${tab === 'advances' ? 'payments' : tab}?${params}`, refresh);
  const summary = useRemote(`${root}/summary${clientId ? `?clientId=${clientId}` : ''}`, refresh);
  const client = useRemote(clientId ? `/operations/clients/${clientId}` : '/operations/clients?active=true&pageSize=1');
  function close() { setDialog(null); if (parameters.has('appointment') || parameters.has('invoice') || parameters.has('payment')) { parameters.delete('appointment'); parameters.delete('invoice'); parameters.delete('payment'); window.history.replaceState(null, '', `#/workspace/billing${parameters.size ? `?${parameters}` : ''}`); } }
  function saved(item, kind) { close(); setRefresh(x => x + 1); setNotice('Billing record saved.'); if (item?.id) setDialog({ type: 'detail', kind, id: item.id }); }
  function changeTab(value) { setTab(value); setPage(1); setStatus(''); }
  const invoiceList = tab === 'invoices' || tab === 'dues'; const rows = remote.data?.items || [];
  return <div className="billing-workspace"><ErrorBox message={summary.error || client.error} />
    <div className="ops-stats billing-stats">{[{ label: 'Issued invoices', field: 'invoiced', icon: FileText }, { label: 'Payments received', field: 'collected', icon: Banknote }, { label: 'Outstanding dues', field: 'outstanding', icon: Receipt }, { label: 'Unused advances', field: 'advanceCredit', icon: Coins }].map(card => <article key={card.field}><card.icon size={22} /><span>{card.label}</span><strong>{summary.loading ? '…' : money(summary.data?.[card.field], branch.currencyCode)}</strong></article>)}</div>
    <p className="ops-hint billing-summary-caption">{clientId ? `${client.data?.name || 'Client'} totals` : 'Branch totals'} · All time · Net of recorded corrections. Advances and outstanding dues are shown separately.</p>
    {clientId && <div className="billing-client-filter"><strong>Client: {client.data?.name || 'Loading…'}</strong><button className="text-button" onClick={() => { setClientId(''); setPage(1); window.history.replaceState(null, '', '#/workspace/billing'); }}>Show all clients</button></div>}
    <section className="ops-panel"><div className="billing-header"><div className="ops-tabs" role="group" aria-label="Billing view">{[['invoices', 'Invoices'], ['payments', 'Payments'], ['advances', 'Advances'], ['dues', 'Outstanding dues']].map(([value, label]) => <button key={value} aria-pressed={tab === value} className={tab === value ? 'selected' : ''} onClick={() => changeTab(value)}>{label}</button>)}</div><div className="billing-create-actions"><button className="button secondary compact" onClick={() => setDialog({ type: 'payment' })}><Plus size={16} /> Receive advance</button><button className="button primary compact" onClick={() => setDialog({ type: 'edit' })}><Plus size={16} /> Create invoice</button></div></div>
      <div className="ops-toolbar"><label className="sr-only" htmlFor="billing-search">Search billing records</label><input id="billing-search" placeholder="Search client, number or reference" value={search} onChange={e => { setSearch(e.target.value); setPage(1); }} />
        {tab === 'invoices' && <select aria-label="Invoice status filter" value={status} onChange={e => { setStatus(e.target.value); setPage(1); }}><option value="">All invoice statuses</option>{['Draft', 'Issued', 'Paid', 'Due', 'Void'].map(x => <option key={x}>{x}</option>)}</select>}
        <span className="ops-hint">{tab === 'dues' ? `Overdue: ${money(summary.data?.overdue, branch.currencyCode)}` : tab === 'advances' ? 'Receipts with unused credit' : 'Two-decimal amounts · branch currency'}</span></div>
      <ErrorBox message={remote.error} />{notice && <p className="ops-notice" role="status">{notice}</p>}
      {remote.loading ? <Busy /> : rows.length === 0 ? <div className="ops-empty"><Receipt size={30} /><h2>{tab === 'dues' ? 'No outstanding invoices' : 'No matching records yet'}</h2><p>{tab === 'dues' ? 'Issued invoice balances will appear here until they are settled.' : 'Create an invoice or record a client advance to get started.'}</p></div> : <div className="ops-table-wrap" role="region" aria-label="Billing records" tabIndex={0}><table className="ops-table"><thead><tr><th>{invoiceList ? 'Invoice' : 'Receipt'}</th><th>Client</th><th>{invoiceList ? 'Issued / due' : 'Received / method'}</th><th>Amount</th><th>{invoiceList ? 'Outstanding' : 'Unused credit'}</th><th>Status</th><th>Action</th></tr></thead><tbody>{rows.map(item => <tr key={item.id}><td><strong>{item.number || 'Draft invoice'}</strong></td><td><strong>{item.clientName}</strong><small>{item.clientPhone}</small></td><td>{dateText(item.issuedAtUtc || item.createdAtUtc, item.timeZoneId)}<small>{invoiceList ? item.dueOn ? `Due ${dayLabel(item.dueOn)}` : 'No due date' : item.method}</small></td><td>{money(invoiceList ? item.total : item.amount, item.currencyCode)}</td><td>{money(invoiceList ? item.due : item.available, item.currencyCode)}</td><td><Badge value={invoiceList ? item.paymentStatus : item.status} /></td><td><button className="text-button" onClick={() => setDialog({ type: 'detail', kind: invoiceList ? 'invoices' : 'payments', id: item.id })}>{invoiceList ? 'View invoice' : 'View receipt'}</button></td></tr>)}</tbody></table></div>}
      <div className="billing-pagination"><span>{remote.data?.total || 0} records · Page {page} of {Math.max(1, Math.ceil((remote.data?.total || 0) / 25))}</span><button className="button secondary compact" disabled={page <= 1 || remote.loading} onClick={() => setPage(x => x - 1)}>Previous</button><button className="button secondary compact" disabled={page * 25 >= (remote.data?.total || 0) || remote.loading} onClick={() => setPage(x => x + 1)}>Next</button></div>
    </section>
    {dialog?.type === 'edit' && <InvoiceEditor record={dialog.record} appointmentId={dialog.appointmentId} clientId={clientId} currency={branch.currencyCode} onClose={close} onSaved={item => saved(item, 'invoices')} />}
    {dialog?.type === 'payment' && <PaymentForm invoice={dialog.invoice} initialClient={clientId} onClose={close} onSaved={item => saved(item, 'payments')} />}
    {dialog?.type === 'apply' && <ApplyCredit payment={dialog.record} onClose={close} onSaved={item => saved(item, 'payments')} />}
    {dialog?.type === 'correction' && <Correction kind={dialog.kind} record={dialog.record} onClose={close} onSaved={item => saved(item, dialog.kind === 'void' ? 'invoices' : 'payments')} />}
    {dialog?.type === 'detail' && <DocumentDetail {...dialog} session={session} refresh={refresh} onClose={close} onChanged={() => { setRefresh(x => x + 1); setNotice('Invoice issued.'); }} onEdit={record => setDialog({ type: 'edit', record })} onPay={invoice => setDialog({ type: 'payment', invoice })} onApply={record => setDialog({ type: 'apply', record })} onCorrect={(kind, record) => setDialog({ type: 'correction', kind, record })} />}
  </div>;
}
