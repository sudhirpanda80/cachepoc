const BASE = '/api/demo'

async function req(path, options = {}) {
  const res = await fetch(BASE + path, options)
  const text = await res.text()
  if (!res.ok) throw new Error(text || `HTTP ${res.status}`)
  return text ? JSON.parse(text) : null
}

export const api = {
  memory: {
    call:  ()  => req('/memory/categories'),
    reset: ()  => req('/reset/memory', { method: 'DELETE' }),
  },
  redis: {
    call:  ()  => req('/redis/categories'),
    reset: ()  => req('/reset/redis', { method: 'DELETE' }),
  },
  hybrid: {
    call:  ()  => req('/hybrid/layers'),
    reset: ()  => req('/reset/hybrid', { method: 'DELETE' }),
  },
  stampede: {
    run: (n)   => req(`/hybrid/stampede?concurrency=${n}`, { method: 'POST' }),
  },
  failsafe: {
    run: (sim) => req(`/hybrid/failsafe?simulateFailure=${sim}`),
  },
  eager: {
    call:  ()  => req('/hybrid/eager-refresh'),
  },
  stats: {
    get:   ()  => req('/stats'),
  },
  health: () => fetch('/health').then(r => r.ok),
}
