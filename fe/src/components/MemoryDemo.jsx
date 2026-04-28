import { useState } from 'react'
import { api } from '../api'
import { SourceBadge, HitBadge, TimingBar, Btn, DemoCard, InfoCard, RawData } from './ui'

export default function MemoryDemo({ addLog }) {
  const [loading, setLoading]   = useState(false)
  const [resetting, setResetting] = useState(false)
  const [result, setResult]     = useState(null)
  const [error, setError]       = useState(null)

  async function call() {
    setLoading(true); setError(null)
    try {
      const r = await api.memory.call()
      setResult(r)
      addLog({ endpoint: '/api/demo/memory/categories', source: r.diagnostics.source, isHit: r.diagnostics.isHit, elapsedMs: r.diagnostics.elapsedMs })
    } catch (e) { setError(e.message) }
    finally { setLoading(false) }
  }

  async function reset() {
    setResetting(true)
    try { await api.memory.reset(); setResult(null) }
    catch (e) { setError(e.message) }
    finally { setResetting(false) }
  }

  const d = result?.diagnostics

  return (
    <div className="demo-grid">
      <div>
        <DemoCard
          title="Memory Cache — L1 (IMemoryCache)"
          subtitle="In-process. Zero network overhead. Fastest possible reads. Lost on restart."
          features={['Absolute TTL', 'Sliding TTL', 'Size Limit', 'Priority Eviction', 'Hit / Miss Counters']}
        >
          <div className="controls">
            <Btn primary onClick={call} loading={loading}>▶ Call API</Btn>
            <Btn onClick={reset} loading={resetting}>↺ Reset Cache</Btn>
          </div>

          {error && <div className="error-box">⚠ {error}</div>}

          {d ? (
            <>
              <div className="result-row">
                <SourceBadge source={d.source} />
                <HitBadge isHit={d.isHit} />
                <span style={{ fontSize: 11, color: 'var(--text2)' }}>TTL: {d.ttl}</span>
              </div>
              <TimingBar elapsedMs={d.elapsedMs} />
              <p className="explanation">{d.explanation}</p>
              <p className="next-step">{d.nextStep}</p>
              <RawData data={result} />
            </>
          ) : !loading && (
            <div className="empty-state">
              <span className="empty-icon">⚡</span>
              Click <strong>Call API</strong> to start.<br />
              1st call → DB ~500 ms &nbsp;|&nbsp; 2nd call → Memory &lt;2 ms
            </div>
          )}
        </DemoCard>
      </div>

      <InfoCard
        steps={[
          'Click "Call API" — cache is empty, DB is queried (~500 ms)',
          'Click "Call API" again — response comes from L1 memory (<2 ms)',
          'Click "Reset Cache" to evict the key',
          'Click "Call API" again to see another miss',
        ]}
        kv={{
          'TTL':        '5 minutes (absolute)',
          'Scope':      'In-process (single instance)',
          'Latency':    '< 1 ms on hit',
          'Persistence':'Lost on restart',
          'Shared':     'No — per-instance only',
        }}
      />
    </div>
  )
}
