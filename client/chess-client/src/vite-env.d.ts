/// <reference types="vite/client" />

interface ImportMetaEnv {
  readonly VITE_BFF_BASE?: string
}

interface ImportMeta {
  readonly env: ImportMetaEnv
}
