// Configuración de acceso al BFF. El cliente habla con UN solo origen:
// en desarrollo lo hace el proxy de Vite (`/api`, `/hubs`); en producción,
// nginx o el mismo host. `VITE_BFF_BASE` solo se define si el cliente se
// sirve desde un origen distinto al BFF.
const baseBruta = import.meta.env.VITE_BFF_BASE ?? ''

export const BFF_BASE = baseBruta.replace(/\/+$/, '')

export const API_BASE = `${BFF_BASE}/api`

export const HUB_URL = `${BFF_BASE}/hubs/chess`
