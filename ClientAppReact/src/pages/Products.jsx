import React, { useEffect, useState } from 'react'
import { fetchProducts } from '../api'

export default function Products() {
  const [products, setProducts] = useState([])
  const [error, setError] = useState(null)

  useEffect(() => {
    fetchProducts().then(setProducts).catch(e => setError('Failed to load products'))
  }, [])

  return (
    <div>
      <div className="hero">
        <div className="lead">
          <h2>Products</h2>
          <p className="small">Explore our curated selection of essentials and highlights.</p>
        </div>
        <div className="cta">
          <button className="btn">Shop Now</button>
        </div>
      </div>
      {error && <div className="error">{error}</div>}
      <div className="grid">
        {products.map(p => (
          <div className="card" key={p.id}>
            <img className="product-img" src={p.imageUrl || p.ImageUrl || `https://via.placeholder.com/420x260.png?text=${encodeURIComponent(p.name)}`} alt={p.name} />
            <div className="card-body">
              <h3>{p.name}</h3>
              <p>{p.description}</p>
            </div>
            <div className="card-footer"><strong className="price">${p.price}</strong></div>
          </div>
        ))}
      </div>
    </div>
  )
}
