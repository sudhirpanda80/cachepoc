import { useState } from 'react'
import { api } from '../api'
import { SourceBadge, HitBadge, TimingBar, Btn, DemoCard, InfoCard, RawData } from './ui'

export default function FailsafeDemo({ addLog }) {
  const [loading, setLoading]       = useState(false)
  const [simFailure, setSimFailure] = useState(false)
  const [result, setResult]         = useState(null)
  const [error, setError]           = useState(null)

  async function run() {
    setLoading(true); setError(null)
    try {
      const r = await api.failsafe.run(simFailure)
      setResult(r)
      addLog({
        endpoint: `/api/demo/hybrid/failsafe?simulateFailure=${simFailure}`,
        source: r.diagnostics?.source,
        isHit: r.diagnostics?.isHit,
        elapsedMs: r.diagnostics?.elapsedMs,
      })
    } catch (e) { setError(e.message) }
    finally { setLoading(false) }
  }

  const d = result?.diagnostics
  const isStale = d?.source === 'Stale Cache (Fail-Safe)'

  return (
    <div className="demo-grid">
      <div>
        <DemoCard
          title="Fail-Safe — Serve Stale on DB Failure"
          subtitle="When the DB is broken and the entry is expired, FusionCache serves the last-known-good value instead of throwing."
          features={['Stale Value Fallback', 'Zero Downtime', 'Configurable Stale TTL', 'Transparent Recovery']}
        >
          {/* DB toggle */}
          <div style={{
            display: 'flex', alignItems: 'center', gap: 12,
            padding: '10px 14px', borderRadius: 8,
            background: simFailure ? 'rgba(239,68,68,0.08)' : 'rgba(34,197,94,0.08)',
            border: `1px solid ${simFailure ? 'var(--miss)' : 'var(--hit)'}`,
            marginBottom: 14,
          }}>
            <div style={{ flex: 1 }}>
              <div style={{ fontSize: 13, fontWeight: 600, color: simFailure ? 'var(--miss)' : 'var(--hit)' }}>
                {simFailure ? '💥 DB Failure Simulated' : '✓ DB Healthy'}
              </div>
              <div style={{ fontSize: 11, color: 'var(--text2)', marginTop: 2 }}>
                {simFailure
                  ? 'Factory throws — FusionCache will serve stale value if available'
                  : 'Normal operation — cache miss refreshes from DB'}
              </div>
            </div>
            <label style={{ display: 'flex', alignItems: 'center', gap: 8, cursor: 'pointer', userSelect: 'none' }}>
              <span style={{ fontSize: 12, color: 'var(--text2)' }}>Simulate failure</span>
              <div
                onClick={() => setSimFailure(v => !v)}
                style={{
                  width: 40, height: 22, borderRadius: 11,
                  background: simFailure ? 'var(--miss)' : 'var(--border)',
                  position: 'relative', cursor: 'pointer', transition: 'background 0.2s',
                }}
              >
                <div style={{
                  width: 16, height: 16, borderRadius: '50%', background: '#fff',
                  position: 'absolute', top: 3,
                  left: simFailure ? 21 : 3,
                  transition: 'left 0.2s',
                }} />
              </div>
            </label>
          </div>

          <div className="controls">
            <Btn primary onClick={run} loading={loading}>
              {simFailure ? '💥 Call with DB Broken' : '▶ Call API'}
            </Btn>
          </div>

          {error && <div className="error-box">⚠ {error}</div>}

          {d ? (
            <>
              {isStale && (
                <div style={{
                  padding: '10px 14px', borderRadius: 8, marginTop: 12,
                  background: 'rgba(245,158,11,0.1)', border: '1px solid var(--stale)',
                  fontSize: 13, color: 'var(--stale)',
                }}>
                  🛡 <strong>Fail-Safe Activated</strong> — serving stale value. DB was unreachable but the user got a response.
                </div>
              )}
              <div className="result-row" style={{ marginTop: 12 }}>
                <SourceBadge source={d.source} />
                <HitBadge isHit={d.isHit} />
                {d.failSafeActivated && (
                  <span style={{ fontSize: 11, color: 'var(--stale)', fontWeight: 600 }}>FAIL-SAFE ✓</span>
                )}
              </div>
              <TimingBar elapsedMs={d.elapsedMs} />
              <p className="explanation">{d.explanation}</p>
              <p className="next-step">{d.nextStep}</p>
              <RawData data={result} />
            </>
          ) : !loading && (
            <div className="empty-state">
              <span className="empty-icon">🛡</span>
              First click <strong>Call API</strong> (DB healthy) to warm the cache.<br />
              Then toggle <strong>Simulate Failure</strong> and click again.
            </div>
          )}
        </DemoCard>
      </div>

      <InfoCard
        steps={[
          'Click "Call API" (DB healthy) — warms the cache',
          'Toggle "Simulate failure" ON',
          'Click "Call with DB Broken"',
          'Cache entry expires but stale value is served — no 500 error!',
          'Toggle failure OFF — recovery happens automatically',
        ]}
        kv={{
          'Normal TTL':     '15 seconds',
          'Stale TTL':      '60 seconds (after expiry)',
          'Fail-Safe':      'Enabled (serves stale on throw)',
          'Recovery':       'Automatic (next successful call)',
          'User Impact':    'Zero — stale value returned',
        }}
      />
    </div>
  )
}
