import { useState } from 'react'
import { api } from '../api'
import { Btn, DemoCard, InfoCard } from './ui'

export default function StampedeDemo({ addLog }) {
  const [concurrency, setConcurrency] = useState(10)
  const [loading, setLoading]         = useState(false)
  const [result, setResult]           = useState(null)
  const [error, setError]             = useState(null)

  async function run() {
    setLoading(true); setError(null); setResult(null)
    try {
      const r = await api.stampede.run(concurrency)
      setResult(r)
      addLog({ endpoint: `/api/demo/hybrid/stampede?concurrency=${concurrency}`, method: 'POST', source: 'Database', isHit: false, elapsedMs: r.totalElapsedMs ?? r.elapsedMs ?? 0 })
    } catch (e) { setError(e.message) }
    finally { setLoading(false) }
  }

  const dbCalls = result?.dbCallsMade ?? result?.diagnostics?.dbCallsMade
  const protected_ = dbCalls === 1

  return (
    <div className="demo-grid">
      <div>
        <DemoCard
          title="Stampede Protection — Cache Lock"
          subtitle="N concurrent requests arrive for the same missing key. FusionCache serialises them so only ONE factory call hits the DB."
          features={['Lock-Based Serialisation', 'Single DB Call', 'All Waiters Share Result', 'Zero Redundant Work']}
        >
          <div style={{ marginBottom: 16 }}>
            <label style={{ fontSize: 12, color: 'var(--text2)', display: 'block', marginBottom: 6 }}>
              Concurrent requests: <strong style={{ color: 'var(--accent)' }}>{concurrency}</strong>
            </label>
            <input
              type="range" min={2} max={30} value={concurrency}
              onChange={e => setConcurrency(+e.target.value)}
              style={{ width: '100%', accentColor: 'var(--accent)' }}
            />
            <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 11, color: 'var(--text3)', marginTop: 2 }}>
              <span>2</span><span>30</span>
            </div>
          </div>

          <div className="controls">
            <Btn primary onClick={run} loading={loading}>⛈ Fire {concurrency} Concurrent Requests</Btn>
          </div>

          {error && <div className="error-box">⚠ {error}</div>}

          {loading && (
            <div style={{ textAlign: 'center', padding: '20px 0', color: 'var(--text2)', fontSize: 13 }}>
              <div style={{ display: 'flex', justifyContent: 'center', gap: 4, marginBottom: 8 }}>
                {Array.from({ length: Math.min(concurrency, 15) }).map((_, i) => (
                  <span key={i} style={{
                    width: 10, height: 10, borderRadius: '50%',
                    background: 'var(--accent)',
                    opacity: 0.3 + (i % 3) * 0.35,
                    animation: `pulse ${0.8 + (i % 3) * 0.2}s ease-in-out ${i * 0.05}s infinite alternate`
                  }} />
                ))}
              </div>
              Firing {concurrency} requests simultaneously…
            </div>
          )}

          {result && (
            <div style={{ marginTop: 16 }}>
              <div style={{
                padding: '16px 20px',
                borderRadius: 10,
                border: `2px solid ${protected_ ? 'var(--hit)' : 'var(--miss)'}`,
                background: protected_ ? 'rgba(34,197,94,0.07)' : 'rgba(239,68,68,0.07)',
                marginBottom: 12,
              }}>
                <div style={{ fontSize: 18, fontWeight: 700, color: protected_ ? 'var(--hit)' : 'var(--miss)', marginBottom: 4 }}>
                  {protected_ ? '✓ Stampede Prevented!' : `⚠ ${dbCalls} DB calls made`}
                </div>
                <div style={{ fontSize: 13, color: 'var(--text2)' }}>
                  {concurrency} concurrent requests → <strong style={{ color: protected_ ? 'var(--hit)' : 'var(--miss)' }}>{dbCalls} DB call{dbCalls !== 1 ? 's' : ''}</strong>
                  {protected_ && ' — all others waited and received the cached value'}
                </div>
              </div>

              <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr 1fr', gap: 8 }}>
                {[
                  { label: 'Requests Fired', value: concurrency, color: 'var(--accent)' },
                  { label: 'DB Calls Made', value: dbCalls ?? '?', color: protected_ ? 'var(--hit)' : 'var(--miss)' },
                  { label: 'Saved', value: `${concurrency - (dbCalls ?? 0)}`, color: 'var(--l1)' },
                ].map(({ label, value, color }) => (
                  <div key={label} style={{ background: 'var(--surface)', borderRadius: 8, padding: '10px 12px', textAlign: 'center', border: '1px solid var(--border)' }}>
                    <div style={{ fontSize: 22, fontWeight: 800, color }}>{value}</div>
                    <div style={{ fontSize: 11, color: 'var(--text3)', marginTop: 2 }}>{label}</div>
                  </div>
                ))}
              </div>

              {result.message && (
                <p style={{ fontSize: 12, color: 'var(--text2)', marginTop: 12 }}>{result.message}</p>
              )}
            </div>
          )}

          {!result && !loading && (
            <div className="empty-state">
              <span className="empty-icon">⛈</span>
              Adjust the slider and fire concurrent requests.<br />
              FusionCache allows only <strong>1 DB call</strong> — the rest wait.
            </div>
          )}
        </DemoCard>
      </div>

      <InfoCard
        steps={[
          'Set concurrency to 10 (default)',
          'Click "Fire Concurrent Requests"',
          'Observe: DB Calls Made = 1',
          'All 9 other requests waited, then received the same value',
          'Try increasing to 30 — still only 1 DB call',
        ]}
        kv={{
          'Concurrency':   'Configurable 2–30',
          'DB Calls':      'Always 1 (lock serialises)',
          'Mechanism':     'Async lock per cache key',
          'Provider':      'ZiggyCreatures.FusionCache',
          'Without Cache': `${concurrency} DB calls!`,
        }}
      />
    </div>
  )
}
