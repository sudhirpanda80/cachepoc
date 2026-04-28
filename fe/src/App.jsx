import { useState, useEffect, useCallback } from 'react'
import { api } from './api'
import MemoryDemo      from './components/MemoryDemo'
import RedisDemo       from './components/RedisDemo'
import HybridDemo      from './components/HybridDemo'
import StampedeDemo    from './components/StampedeDemo'
import FailsafeDemo    from './components/FailsafeDemo'
import EagerRefreshDemo from './components/EagerRefreshDemo'
import StatsPanel      from './components/StatsPanel'
import { sourceKey }   from './components/ui'

const TABS = [
  { id: 'memory',   label: '⚡ Memory',    desc: 'L1 In-Process'   },
  { id: 'redis',    label: '🔵 Redis',     desc: 'L2 Distributed'  },
  { id: 'hybrid',   label: '🔀 Hybrid',    desc: 'L1 + L2 Layers'  },
  { id: 'stampede', label: '⛈ Stampede',  desc: 'Protection'       },
  { id: 'failsafe', label: '🛡 Fail-Safe', desc: 'Stale Serve'     },
  { id: 'eager',    label: '🔄 Eager',     desc: 'Refresh'         },
  { id: 'stats',    label: '📊 Stats',     desc: 'Hit Ratio'       },
]

const DEMOS = { memory: MemoryDemo, redis: RedisDemo, hybrid: HybridDemo, stampede: StampedeDemo, failsafe: FailsafeDemo, eager: EagerRefreshDemo, stats: StatsPanel }

export default function App() {
  const [tab, setTab]           = useState('memory')
  const [logs, setLogs]         = useState([])
  const [logOpen, setLogOpen]   = useState(true)
  const [online, setOnline]     = useState(null)

  useEffect(() => {
    api.health().then(setOnline).catch(() => setOnline(false))
  }, [])

  const addLog = useCallback((entry) => {
    setLogs(prev => [{
      id: Date.now() + Math.random(),
      time: new Date().toLocaleTimeString(),
      ...entry,
    }, ...prev].slice(0, 60))
  }, [])

  const Demo = DEMOS[tab]

  return (
    <div className="app">
      {/* Header */}
      <header className="header">
        <div className="header-left">
          <span className="logo">◈</span>
          <h1>CachingPOC Dashboard</h1>
          <span className="version">.NET 9 + FusionCache</span>
        </div>
        <div className="header-right">
          <span className={`health-dot ${online === true ? 'online' : online === false ? 'offline' : 'checking'}`} />
          <span className="health-label">
            {online === true ? 'API Online' : online === false ? 'API Offline — start dotnet run' : 'Connecting…'}
          </span>
          <a href="/swagger" target="_blank" rel="noreferrer" className="swagger-link">Swagger ↗</a>
        </div>
      </header>

      {/* Tabs */}
      <nav className="tabs">
        {TABS.map(t => (
          <button key={t.id} className={`tab ${tab === t.id ? 'active' : ''}`} onClick={() => setTab(t.id)}>
            <span className="tab-label">{t.label}</span>
            <span className="tab-desc">{t.desc}</span>
          </button>
        ))}
      </nav>

      {/* Main */}
      <main className="main">
        <Demo addLog={addLog} />
      </main>

      {/* Call Log */}
      <div className="log-panel">
        <button className="log-toggle" onClick={() => setLogOpen(o => !o)}>
          <span>📋 API Call Log</span>
          <span className="log-count">{logs.length}</span>
          <span style={{ marginLeft: 'auto' }}>{logOpen ? '▼' : '▲'}</span>
        </button>
        {logOpen && (
          <div className="log-list">
            {logs.length === 0
              ? <div className="log-empty">No API calls yet — start a demo above.</div>
              : logs.map(log => (
                  <div key={log.id} className="log-entry">
                    <span className="log-time">{log.time}</span>
                    <span className="log-method">{log.method ?? 'GET'}</span>
                    <span className="log-endpoint">{log.endpoint}</span>
                    <span className={`log-src ${sourceKey(log.source)}`}>{log.source ?? '—'}</span>
                    <span className={`log-badge ${log.isHit ? 'hit' : 'miss'}`}>{log.isHit ? 'HIT' : 'MISS'}</span>
                    <span className={`log-ms ${log.elapsedMs < 10 ? 'fast' : log.elapsedMs < 100 ? 'mid' : 'slow'}`}>
                      {log.elapsedMs}ms
                    </span>
                  </div>
                ))
            }
          </div>
        )}
      </div>
    </div>
  )
}
