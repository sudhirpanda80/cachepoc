import { useState, useEffect, useCallback } from 'react'
import { api } from '../api'
import { Btn } from './ui'

function RingChart({ pct, color, size = 80, stroke = 9 }) {
  const r = (size - stroke) / 2
  const circ = 2 * Math.PI * r
  const offset = circ - (pct / 100) * circ
  return (
    <svg width={size} height={size} style={{ transform: 'rotate(-90deg)' }}>
      <circle cx={size / 2} cy={size / 2} r={r} fill="none" stroke="var(--border)" strokeWidth={stroke} />
      <circle
        cx={size / 2} cy={size / 2} r={r} fill="none"
        stroke={color} strokeWidth={stroke}
        strokeDasharray={circ} strokeDashoffset={offset}
        strokeLinecap="round"
        style={{ transition: 'stroke-dashoffset 0.5s ease' }}
      />
      <text x={size / 2} y={size / 2} textAnchor="middle" dominantBaseline="central"
        fill="var(--text1)" fontSize={14} fontWeight={700}
        style={{ transform: `rotate(90deg) translate(0, -${size}px)` }}>
        {pct.toFixed(0)}%
      </text>
    </svg>
  )
}

function StatCard({ label, value, sub, color = 'var(--text1)' }) {
  return (
    <div style={{
      background: 'var(--surface)', borderRadius: 10, padding: '14px 16px',
      border: '1px solid var(--border)', textAlign: 'center',
    }}>
      <div style={{ fontSize: 26, fontWeight: 800, color }}>{value ?? '—'}</div>
      <div style={{ fontSize: 12, color: 'var(--text2)', marginTop: 2 }}>{label}</div>
      {sub && <div style={{ fontSize: 10, color: 'var(--text3)', marginTop: 3 }}>{sub}</div>}
    </div>
  )
}

export default function StatsPanel({ addLog }) {
  const [stats, setStats]     = useState(null)
  const [error, setError]     = useState(null)
  const [loading, setLoading] = useState(false)
  const [autoRefresh, setAutoRefresh] = useState(false)

  const fetchStats = useCallback(async () => {
    setLoading(true); setError(null)
    try {
      const r = await api.stats.get()
      setStats(r)
    } catch (e) { setError(e.message) }
    finally { setLoading(false) }
  }, [])

  useEffect(() => { fetchStats() }, [fetchStats])

  useEffect(() => {
    if (!autoRefresh) return
    const id = setInterval(fetchStats, 2000)
    return () => clearInterval(id)
  }, [autoRefresh, fetchStats])

  const mem  = stats?.memory
  const red  = stats?.redis
  const hyb  = stats?.hybrid

  function hitPct(hits, misses) {
    const total = (hits ?? 0) + (misses ?? 0)
    return total === 0 ? 0 : ((hits ?? 0) / total) * 100
  }

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 20, maxWidth: 900, margin: '0 auto' }}>

      {/* Controls */}
      <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
        <Btn primary onClick={fetchStats} loading={loading}>↻ Refresh Stats</Btn>
        <label style={{ display: 'flex', alignItems: 'center', gap: 8, cursor: 'pointer', fontSize: 13, color: 'var(--text2)' }}>
          <div
            onClick={() => setAutoRefresh(v => !v)}
            style={{
              width: 38, height: 20, borderRadius: 10,
              background: autoRefresh ? 'var(--accent)' : 'var(--border)',
              position: 'relative', cursor: 'pointer', transition: 'background 0.2s',
            }}
          >
            <div style={{
              width: 14, height: 14, borderRadius: '50%', background: '#fff',
              position: 'absolute', top: 3,
              left: autoRefresh ? 21 : 3,
              transition: 'left 0.2s',
            }} />
          </div>
          Auto-refresh every 2s
        </label>
        {autoRefresh && <span style={{ fontSize: 11, color: 'var(--accent)' }}>● Live</span>}
      </div>

      {error && <div className="error-box">⚠ {error}</div>}

      {stats && (
        <>
          {/* Hit Ratio Ring Charts */}
          <div style={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: 16 }}>
            {[
              { label: 'Memory Cache', pct: hitPct(mem?.hits, mem?.misses), color: 'var(--l1)', hits: mem?.hits, misses: mem?.misses },
              { label: 'Redis Cache',  pct: hitPct(red?.hits, red?.misses), color: 'var(--l2)', hits: red?.hits, misses: red?.misses },
              { label: 'Hybrid Cache', pct: hitPct(hyb?.hits, hyb?.misses), color: 'var(--accent)', hits: hyb?.hits, misses: hyb?.misses },
            ].map(({ label, pct, color, hits, misses }) => (
              <div key={label} style={{
                background: 'var(--card)', borderRadius: 12, padding: '20px 16px',
                border: '1px solid var(--border)', textAlign: 'center',
              }}>
                <div style={{ display: 'flex', justifyContent: 'center', marginBottom: 10 }}>
                  <div style={{ position: 'relative', width: 80, height: 80 }}>
                    <RingChart pct={pct} color={color} />
                  </div>
                </div>
                <div style={{ fontSize: 13, fontWeight: 600, color: 'var(--text1)' }}>{label}</div>
                <div style={{ fontSize: 11, color: 'var(--text2)', marginTop: 4 }}>
                  <span style={{ color: 'var(--hit)' }}>{hits ?? 0} hits</span>
                  {' / '}
                  <span style={{ color: 'var(--miss)' }}>{misses ?? 0} misses</span>
                </div>
              </div>
            ))}
          </div>

          {/* Detailed counters */}
          <div>
            <div style={{ fontSize: 12, color: 'var(--text3)', fontWeight: 600, textTransform: 'uppercase', letterSpacing: '0.05em', marginBottom: 12 }}>Memory Cache Detail</div>
            <div style={{ display: 'grid', gridTemplateColumns: 'repeat(4, 1fr)', gap: 10 }}>
              <StatCard label="Hits"    value={mem?.hits    ?? 0} color="var(--hit)"  />
              <StatCard label="Misses"  value={mem?.misses  ?? 0} color="var(--miss)" />
              <StatCard label="Evictions" value={mem?.evictions ?? 0} color="var(--stale)" />
              <StatCard label="Size"    value={mem?.currentEntryCount ?? '—'} sub="entries" color="var(--l1)" />
            </div>
          </div>

          {/* Raw */}
          <details className="raw-data" style={{ marginTop: 4 }}>
            <summary>▸ Raw stats response</summary>
            <pre>{JSON.stringify(stats, null, 2)}</pre>
          </details>
        </>
      )}

      {!stats && !loading && (
        <div className="card" style={{ textAlign: 'center', padding: 40, color: 'var(--text3)' }}>
          <div style={{ fontSize: 40, marginBottom: 12 }}>📊</div>
          Click <strong>Refresh Stats</strong> to load cache counters.<br />
          Run some demos first to generate hits and misses.
        </div>
      )}
    </div>
  )
}
