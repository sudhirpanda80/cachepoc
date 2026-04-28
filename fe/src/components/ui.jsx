// Shared UI primitives used across all demo components

export function SourceBadge({ source }) {
  const map = {
    'L1 Memory':              { cls: 'l1',    icon: '⚡', label: 'L1 MEMORY' },
    'L2 Redis':               { cls: 'l2',    icon: '🔵', label: 'L2 REDIS'  },
    'Database':               { cls: 'db',    icon: '🗄',  label: 'DATABASE'  },
    'Stale Cache (Fail-Safe)':{ cls: 'stale', icon: '⚠️', label: 'STALE / FAIL-SAFE' },
    'Cache':                  { cls: 'l1',    icon: '⚡', label: 'CACHE HIT'  },
  }
  const c = map[source] || { cls: 'l2', icon: '❓', label: source ?? '—' }
  return (
    <span className={`source-badge ${c.cls}`}>
      {c.icon} {c.label}
    </span>
  )
}

export function HitBadge({ isHit }) {
  return (
    <span className={`hit-badge ${isHit ? 'hit' : 'miss'}`}>
      {isHit ? '✓ HIT' : '✗ MISS'}
    </span>
  )
}

export function TimingBar({ elapsedMs }) {
  const max = 600
  const pct  = Math.min((elapsedMs / max) * 100, 100)
  const cls  = elapsedMs < 10 ? 'fast' : elapsedMs < 100 ? 'mid' : 'slow'
  return (
    <div className="timing-wrap">
      <div className="timing-header">
        <span>Response time</span>
        <span className={`timing-ms ${cls}`}>{elapsedMs} ms</span>
      </div>
      <div className="timing-track">
        <div className={`timing-fill ${cls}`} style={{ width: `${pct}%` }} />
      </div>
    </div>
  )
}

export function Btn({ children, onClick, loading, primary, danger, success, disabled }) {
  const cls = ['btn', primary ? 'primary' : danger ? 'danger' : success ? 'success' : ''].join(' ')
  return (
    <button className={cls} onClick={onClick} disabled={loading || disabled}>
      {loading && <span className="spinner" />}
      {children}
    </button>
  )
}

export function DemoCard({ title, subtitle, features = [], children }) {
  return (
    <div className="card">
      <div className="card-title">{title}</div>
      <div className="card-sub">{subtitle}</div>
      {features.length > 0 && (
        <div className="feature-tags">
          {features.map(f => <span key={f} className="feature-tag">{f}</span>)}
        </div>
      )}
      {children}
    </div>
  )
}

export function InfoCard({ steps, kv, children }) {
  return (
    <div className="card info-card">
      {steps && (
        <div className="info-section">
          <div className="info-label">Demo Steps</div>
          <div className="steps">
            {steps.map((s, i) => (
              <div key={i} className="step">
                <div className="step-num">{i + 1}</div>
                <div className="step-text">{s}</div>
              </div>
            ))}
          </div>
        </div>
      )}
      {kv && (
        <div className="info-section">
          <div className="info-label">Configuration</div>
          <div className="kv-list">
            {Object.entries(kv).map(([k, v]) => (
              <div key={k} className="kv">
                <span className="kv-key">{k}</span>
                <span className="kv-val">{v}</span>
              </div>
            ))}
          </div>
        </div>
      )}
      {children}
    </div>
  )
}

export function RawData({ data }) {
  if (!data) return null
  return (
    <details className="raw-data">
      <summary>▸ Raw response</summary>
      <pre>{JSON.stringify(data, null, 2)}</pre>
    </details>
  )
}

// Derive source CSS key for the call log
export function sourceKey(source) {
  if (!source) return 'db'
  if (source.includes('L1') || source === 'Cache') return 'l1'
  if (source.includes('L2') || source.includes('Redis')) return 'l2'
  if (source.includes('Stale') || source.includes('Fail')) return 'stale'
  return 'db'
}
