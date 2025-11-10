import React, { useState, useEffect } from 'react'
import { Routes, Route, useNavigate, Navigate } from 'react-router-dom'
import Login from './pages/Login'
import Register from './pages/Register'
import Products from './pages/Products'
import { getUser, logout } from './api'
import ProtectedRoute from './components/ProtectedRoute'

export default function App() {
  const [user, setUser] = useState(getUser())
  const navigate = useNavigate()

  useEffect(() => {
    setUser(getUser())
  }, [])

  function handleLogout() {
    logout()
    setUser(null)
    navigate('/register')
  }

  return (
    <div>
      <header className="header">
        <h1>WonderCart</h1>
        <nav>
          {user && <button onClick={() => navigate('/products')}>Products</button>}
          {!user && <button onClick={() => navigate('/login')}>Login</button>}
          {!user && <button onClick={() => navigate('/register')}>Sign Up</button>}
          {user && <button onClick={handleLogout}>Logout</button>}
        </nav>
      </header>
      <main className="container">
        <Routes>
          <Route path="/" element={<Navigate to="/products" replace />} />
          <Route path="/products" element={<ProtectedRoute><Products /></ProtectedRoute>} />
          <Route path="/login" element={<Login onLogin={() => { setUser(getUser()); navigate('/products') }} />} />
          <Route path="/register" element={<Register onRegister={() => navigate('/login')} />} />
        </Routes>
      </main>
    </div>
  )
}
