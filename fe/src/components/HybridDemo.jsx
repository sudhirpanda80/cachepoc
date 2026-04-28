import { useState } from 'react'
import { api } from '../api'
import { SourceBadge, HitBadge, TimingBar, Btn, DemoCard, InfoCard, RawData } from './ui'

function LayerDiagram({ source }) {
  const activeL1 = source === 'L1 Memory'
  const activeL2 = source === 'L2 Redis'
  const activeDB = source === 'Database'
  return (
    <div className="layer-diagram">
      <div className={`layer-box ${activeL1 ? 'active-l1' : ''}`}>
        <span className="layer-icon">⚡</span>
        <div className="layer-name">L1 MEMORY</div>
        <div className="layer-speed">&lt;2 ms</div>
      </div>
      <span className="layer-arrow">→</span>
      <div className={`layer-box ${activeL2 ? 'active-l2' : ''}`}>
        <span className="layer-icon">🔵</span>
        <div className="layer-name">L2 REDIS</div>
        <div className="layer-speed">2–5 ms</div>
      </div>
      <span className="layer-arrow">→</span>
      <div className={`layer-box ${activeDB ? 'active-db' : ''}`}>
        <span className="layer-icon">🗄</span>
        <div className="layer-name">DATABASE</div>
        <div className="layer-speed">~500 ms</div>
      </div>
    </div>
  )
}

export default function HybridDemo({ addLog }) {
  const [loading, setLoading]   = useState(false)
  const [resetting, setResetting] = useState(false)
  const [result, setResult]     = useState(null)
  const [error, setError]       = useState(null)

  async function call() {
    setLoading(true); setError(null)
    try {
      const r = await api.hybrid.call()
      setResult(r)
      addLog({ endpoint: '/api/demo/hybrid/layers', source: r.diagnostics.source, isHit: r.diagnostics.isHit, elapsedMs: r.diagnostics.elapsedMs })
    } catch (e) { setError(e.message) }
    finally { setLoading(false) }
  }

  async function reset() {
    setResetting(true)
    try { await api.hybrid.reset(); setResult(null) }
    catch (e) { setError(e.message) }
    finally { setResetting(false) }
  }

  const d = result?.diagnostics

  return (
    <div className="demo-grid">
      <div>
        <DemoCard
          title="Hybrid Cache — FusionCache (L1 + L2)"
          subtitle="Checks L1 (memory) first, then L2 (Redis), then calls the factory. Best of both worlds."
          features={['L1 Memory', 'L2 Redis', 'Fail-Safe', 'Stampede Protection', 'Backplane', 'Auto Recovery']}
        >
          <div className="controls">
            <Btn primary onClick={call} loading={loading}>▶ Call API</Btn>
            <Btn onClick={reset} loading={resetting}>↺ Reset Both Layers</Btn>
          </div>

          {error && <div className="error-box">⚠ {error}</div>}

          {d ? (
            <>
              <LayerDiagram source={d.source} />
              <div className="result-row">
                <SourceBadge source={d.source} />
                <HitBadge isHit={d.isHit} />
                {d.l1Hit && <span style={{ fontSize: 11, color: 'var(--l1)' }}>L1 ✓</span>}
                {d.l2Hit && <span style={{ fontSize: 11, color: 'var(--l2)' }}>L2 ✓</span>}
              </div>
              <TimingBar elapsedMs={d.elapsedMs} />
              <p className="explanation">{d.explanation}</p>
              <p className="next-step">{d.howToSeeEachLayer?.[0]}</p>
              <RawData data={result} />
            </>
          ) : !loading && (
            <div className="empty-state">
              <span className="empty-icon">🔀</span>
              Click <strong>Call API</strong> to start.<br />
              DB → L2 Redis → L1 Memory (each layer warms the one above)
            </div>
          )}
        </DemoCard>
      </div>

      <InfoCard
        steps={[
          'Click "Call API" — both empty, DB queried (~500 ms)',
          'Click again immediately — L1 Memory hit (<2 ms)',
          'Wait 15 s (L1 expires, L2 valid for 30 s)',
          'Click again — L2 Redis hit (~5 ms), L1 re-warms',
          'Click "Reset Both Layers" to go back to start',
        ]}
        kv={{
          'L1 TTL':     '15 seconds',
          'L2 TTL':     '30 seconds (2× L1)',
          'L1 Latency': '< 2 ms',
          'L2 Latency': '2–5 ms',
          'DB Latency': '~500 ms (simulated)',
          'Provider':   'ZiggyCreatures.FusionCache',
        }}
      />
    </div>
  )
}
