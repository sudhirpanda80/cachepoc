import { useState, useEffect, useRef } from 'react'
import { api } from '../api'
import { SourceBadge, HitBadge, TimingBar, Btn, DemoCard, InfoCard, RawData } from './ui'

export default function EagerRefreshDemo({ addLog }) {
  const [loading, setLoading] = useState(false)
  const [result, setResult]   = useState(null)
  const [error, setError]     = useState(null)
  const [events, setEvents]   = useState([])
  const [age, setAge]         = useState(null)
  const timerRef = useRef(null)
  const firstCallTime = useRef(null)

  // Tick age counter after first call
  useEffect(() => {
    if (age === null) return
    timerRef.current = setInterval(() => {
      const elapsed = (Date.now() - firstCallTime.current) / 1000
      setAge(Math.min(elapsed, 30))
    }, 500)
    return () => clearInterval(timerRef.current)
  }, [age !== null])

  function pushEvent(msg, color = 'var(--text2)') {
    setEvents(prev => [{ id: Date.now() + Math.random(), time: new Date().toLocaleTimeString(), msg, color }, ...prev].slice(0, 10))
  }

  async function call() {
    setLoading(true); setError(null)
    try {
      const r = await api.eager.call()
      setResult(r)
      const d = r.diagnostics
      addLog({ endpoint: '/api/demo/hybrid/eager-refresh', source: d?.source, isHit: d?.isHit, elapsedMs: d?.elapsedMs })

      if (age === null) {
        firstCallTime.current = Date.now()
        setAge(0)
        pushEvent('Cache miss → DB queried. Entry cached (TTL 30s, eager at 80%).', 'var(--db)')
      } else {
        const currentAge = (Date.now() - firstCallTime.current) / 1000
        if (d?.eagerRefreshTriggered) {
          pushEvent(`⚡ Eager refresh triggered at ${currentAge.toFixed(1)}s — background refresh started, response still instant!`, 'var(--l1)')
        } else if (d?.source?.includes('L1') || d?.source?.includes('L2') || d?.source?.includes('Cache')) {
          pushEvent(`Cache HIT at ${currentAge.toFixed(1)}s (${d?.elapsedMs}ms) — serving from cache`, 'var(--hit)')
        } else {
          pushEvent(`DB call at ${currentAge.toFixed(1)}s — entry had fully expired`, 'var(--miss)')
          firstCallTime.current = Date.now()
          setAge(0)
        }
      }
    } catch (e) {
      setError(e.message)
      pushEvent(`Error: ${e.message}`, 'var(--miss)')
    }
    finally { setLoading(false) }
  }

  function reset() {
    clearInterval(timerRef.current)
    setResult(null); setError(null); setEvents([]); setAge(null)
    firstCallTime.current = null
  }

  const d = result?.diagnostics
  const pct = age !== null ? Math.min((age / 30) * 100, 100) : 0
  const eagerZone = age !== null && age >= 24
  const barColor = eagerZone ? 'var(--stale)' : 'var(--l2)'

  return (
    <div className="demo-grid">
      <div>
        <DemoCard
          title="Eager Refresh — Background Pre-warming"
          subtitle="When the cache entry is 80% through its TTL (24s of 30s), FusionCache silently refreshes in the background. The response stays instant."
          features={['Background Refresh', 'Zero-Latency Response', 'Configurable Threshold', 'No Stale Serving']}
        >
          <div className="controls">
            <Btn primary onClick={call} loading={loading}>▶ Call API</Btn>
            <Btn onClick={reset}>↺ Reset</Btn>
          </div>

          {error && <div className="error-box">⚠ {error}</div>}

          {age !== null && (
            <div style={{ marginTop: 14 }}>
              <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 12, color: 'var(--text2)', marginBottom: 4 }}>
                <span>Cache age: <strong style={{ color: eagerZone ? 'var(--stale)' : 'var(--text1)' }}>{age.toFixed(1)}s / 30s</strong></span>
                <span style={{ color: eagerZone ? 'var(--stale)' : 'var(--text3)' }}>
                  {eagerZone ? '⚡ Eager zone — background refresh may trigger' : `Eager zone starts at 24s`}
                </span>
              </div>
              <div style={{ height: 10, background: 'var(--border)', borderRadius: 5, overflow: 'hidden', position: 'relative' }}>
                <div style={{ height: '100%', width: `${pct}%`, background: barColor, borderRadius: 5, transition: 'width 0.5s linear, background 0.3s' }} />
                {/* Eager threshold marker */}
                <div style={{
                  position: 'absolute', top: 0, left: '80%', width: 2, height: '100%',
                  background: 'var(--stale)', opacity: 0.8,
                }} />
              </div>
              <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 10, color: 'var(--text3)', marginTop: 3 }}>
                <span>0s</span>
                <span style={{ color: 'var(--stale)' }}>← 24s eager zone →</span>
                <span>30s</span>
              </div>
            </div>
          )}

          {d && (
            <>
              <div className="result-row" style={{ marginTop: 12 }}>
                <SourceBadge source={d.source} />
                <HitBadge isHit={d.isHit} />
                {d.eagerRefreshTriggered && (
                  <span style={{ fontSize: 11, color: 'var(--l1)', fontWeight: 600 }}>EAGER ⚡</span>
                )}
              </div>
              <TimingBar elapsedMs={d.elapsedMs} />
              {d.explanation && <p className="explanation">{d.explanation}</p>}
              <RawData data={result} />
            </>
          )}

          {events.length > 0 && (
            <div style={{ marginTop: 14 }}>
              <div style={{ fontSize: 11, color: 'var(--text3)', marginBottom: 6, fontWeight: 600, textTransform: 'uppercase', letterSpacing: '0.05em' }}>Event Log</div>
              <div style={{ display: 'flex', flexDirection: 'column', gap: 4 }}>
                {events.map(ev => (
                  <div key={ev.id} style={{ fontSize: 11, display: 'flex', gap: 8, background: 'var(--surface)', padding: '5px 8px', borderRadius: 6 }}>
                    <span style={{ color: 'var(--text3)', flexShrink: 0 }}>{ev.time}</span>
                    <span style={{ color: ev.color }}>{ev.msg}</span>
                  </div>
                ))}
              </div>
            </div>
          )}

          {!d && age === null && !loading && (
            <div className="empty-state">
              <span className="empty-icon">🔄</span>
              Click <strong>Call API</strong> once to warm the cache.<br />
              Keep clicking every few seconds — watch the eager refresh fire after 24s.
            </div>
          )}
        </DemoCard>
      </div>

      <InfoCard
        steps={[
          'Click "Call API" — DB miss, entry cached',
          'Click again immediately — instant cache HIT',
          'Wait until age bar crosses 80% (24s)',
          'Click — still instant, but background refresh starts',
          'Response never blocks on the refresh!',
        ]}
        kv={{
          'TTL':              '30 seconds',
          'Eager Threshold':  '80% (24 s)',
          'Background Work':  'Yes — non-blocking',
          'User Latency':     'Always < 2 ms on hit',
          'vs Stale':         'Entry is always fresh after refresh',
        }}
      />
    </div>
  )
}
