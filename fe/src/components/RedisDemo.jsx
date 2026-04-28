import { useState } from 'react'
import { api } from '../api'
import { SourceBadge, HitBadge, TimingBar, Btn, DemoCard, InfoCard, RawData } from './ui'

export default function RedisDemo({ addLog }) {
  const [loading, setLoading]   = useState(false)
  const [resetting, setResetting] = useState(false)
  const [result, setResult]     = useState(null)
  const [error, setError]       = useState(null)

  async function call() {
    setLoading(true); setError(null)
    try {
      const r = await api.redis.call()
      setResult(r)
      addLog({ endpoint: '/api/demo/redis/categories', source: r.diagnostics.source, isHit: r.diagnostics.isHit, elapsedMs: r.diagnostics.elapsedMs })
    } catch (e) { setError(e.message) }
    finally { setLoading(false) }
  }

  async function reset() {
    setResetting(true)
    try { await api.redis.reset(); setResult(null) }
    catch (e) { setError(e.message) }
    finally { setResetting(false) }
  }

  const d = result?.diagnostics

  return (
    <div className="demo-grid">
      <div>
        <DemoCard
          title="Redis Cache — L2 (IDistributedCache)"
          subtitle="Out-of-process via Memurai/Redis. Shared across all API instances. Survives restarts."
          features={['Distributed', 'Survives Restart', 'Multi-Instance Safe', 'Brotli Compression', 'Sliding TTL']}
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

              <div style={{ marginTop: 12, padding: '10px 14px', background: 'var(--surface)', borderRadius: 8, fontSize: 12, color: 'var(--text2)', border: '1px solid var(--border)' }}>
                💡 <strong>vs Memory Cache:</strong> Redis adds ~2–5 ms network round-trip, but data is shared across
                all instances and survives app restarts. Memory cache is faster but isolated.
              </div>

              <RawData data={result} />
            </>
          ) : !loading && (
            <div className="empty-state">
              <span className="empty-icon">🔵</span>
              Click <strong>Call API</strong> to start.<br />
              1st call → DB ~500 ms &nbsp;|&nbsp; 2nd call → Redis ~2–5 ms
            </div>
          )}
        </DemoCard>
      </div>

      <InfoCard
        steps={[
          'Click "Call API" — Redis is empty, DB is queried (~500 ms)',
          'Click "Call API" again — response comes from Redis (~2–5 ms)',
          'Restart the API server (Ctrl+C → dotnet run)',
          'Click "Call API" — still a Redis HIT! (unlike Memory Cache)',
          'Click "Reset Cache" to evict from Redis',
        ]}
        kv={{
          'TTL':        '5 minutes (absolute)',
          'Transport':  'TCP to Memurai/Redis',
          'Latency':    '2–5 ms on hit',
          'Persistence':'Survives restarts',
          'Shared':     'Yes — all instances',
          'Compression':'Brotli (payloads > 1 KB)',
        }}
      />
    </div>
  )
}
