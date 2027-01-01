export default function ReportsNav({ current, scope = {} }) {
  const params = new URLSearchParams(scope); const suffix = params.size ? `?${params}` : '';
  return <nav className="stock-tabs" aria-label="Reports navigation"><a className={`button ${current === 'daily' ? 'primary' : 'secondary'}`} href={`#/workspace/reports${suffix}`} aria-current={current === 'daily' ? 'page' : undefined}>Daily report</a><a className={`button ${current === 'summary' ? 'primary' : 'secondary'}`} href={`#/workspace/day-summary${suffix}`} aria-current={current === 'summary' ? 'page' : undefined}>Day summary</a></nav>;
}
