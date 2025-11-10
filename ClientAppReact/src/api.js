const apiBase = '/api'

function getToken() {
  return localStorage.getItem('token')
}

export function getUser() {
  const raw = localStorage.getItem('user')
  return raw ? JSON.parse(raw) : null
}

export function logout() {
  localStorage.removeItem('token')
  localStorage.removeItem('user')
}

export async function login(email, password) {
  const res = await fetch(`${apiBase}/auth/login`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ email, password })
  })
  if (!res.ok) throw new Error('Login failed')
  const data = await res.json()
  localStorage.setItem('token', data.token)
  localStorage.setItem('user', JSON.stringify(data.user))
  return data
}

export async function register(name, email, password) {
  const res = await fetch(`${apiBase}/auth/register`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ name, email, password })
  })
  return res
}

export async function fetchProducts() {
  const res = await fetch(`${apiBase}/products`, { headers: { Authorization: getToken() ? `Bearer ${getToken()}` : undefined } })
  if (res.status === 401) {
    throw new Error('Unauthorized')
  }
  if (!res.ok) throw new Error('Failed to fetch products')
  return res.json()
}
