import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { App } from './App.tsx'
import './index.css'

export function mount(element: HTMLElement | null): void {
  if (!element) {
    return
  }
  createRoot(element).render(
    <StrictMode>
      <App />
    </StrictMode>,
  )
}

mount(document.getElementById('root'))
