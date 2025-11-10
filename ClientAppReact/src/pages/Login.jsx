import React, { useState } from 'react'
import { login } from '../api'

export default function Login({ onLogin }) {
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState(null)

  async function doLogin(e) {
    e.preventDefault()
    try {
      await login(email, password)
      onLogin && onLogin()
    } catch (err) {
      setError('Login failed')
    }
  }

  return (
    <div className="card">
      <h2>Login</h2>
      {error && <div className="error">{error}</div>}
      <form onSubmit={doLogin}>
        <div className="form-row"><input value={email} onChange={e => setEmail(e.target.value)} placeholder="Email" aria-label="Email" /></div>
        <div className="form-row"><input value={password} onChange={e => setPassword(e.target.value)} type="password" placeholder="Password" aria-label="Password" /></div>
        <div className="form-row">
          <button
            type="submit"
            className="btn"
            disabled={!email || !password}
            aria-disabled={!email || !password}
          >
            Login
          </button>
        </div>
      </form>
    </div>
  )
}
