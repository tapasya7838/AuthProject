import React from 'react'
import { Navigate } from 'react-router-dom'
import { getUser } from '../api'

export default function ProtectedRoute({ children }) {
  const user = getUser()
  if (!user) {
    return <Navigate to="/register" replace />
  }
  return children
}
