import React, { useState } from 'react'
import { register } from '../api'

export default function Register({ onRegister }) {
  const [name, setName] = useState('')
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [message, setMessage] = useState(null)

  async function doRegister(e) {
    e.preventDefault()
    try {
      const res = await register(name, email, password)
      if (res.status === 201) {
        setMessage('Registered. Please login.')
        onRegister && onRegister()
      } else if (res.status === 409) {
        setMessage('Email already in use')
      } else {
        setMessage('Registration failed')
      }
    } catch (err) {
      setMessage('Registration error')
    }
  }

  return (
    <div className="card">
      <h2>Sign Up</h2>
      {message && <div className="info">{message}</div>}
      <form onSubmit={doRegister}>
        <div className="form-row"><input value={name} onChange={e => setName(e.target.value)} placeholder="Name" aria-label="Name" /></div>
        <div className="form-row"><input value={email} onChange={e => setEmail(e.target.value)} placeholder="Email" aria-label="Email" /></div>
        <div className="form-row"><input value={password} onChange={e => setPassword(e.target.value)} type="password" placeholder="Password" aria-label="Password" /></div>
        <div className="form-row">
          <button
            type="submit"
            className="btn"
            disabled={!name || !email || !password}
            aria-disabled={!name || !email || !password}
          >
            Sign Up
          </button>
        </div>
      </form>
    </div>
  )
}
