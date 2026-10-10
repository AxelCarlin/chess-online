# chess-client

Cliente SPA (Vue 3 + TypeScript) del BFF `Chess.Api`. Consume **exclusivamente**
la API BFF; el servidor es autoritativo (legalidad, FEN, reloj y resultado se
calculan en el servidor, nunca aquí).

## Requisitos

- Node 20.19+ (usa Vite 8).
- El BFF `Chess.Api` en marcha (`http://localhost:5062`) para datos reales.

## Comandos

```bash
npm install
npm run dev        # http://localhost:5173 (proxy /api y /hubs al BFF)
npm run typecheck  # vue-tsc --noEmit
npm run build      # vue-tsc -b && vite build
npm test           # vitest
```

## Arquitectura (Screaming Architecture)

```
src/
  app/          # arranque y router
  features/     # negocio en primer nivel: auth, lobby, partida, historial...
  shared/       # transversal: bff (HTTP), i18n, stores, components
  styles/       # sistema Nothing: tokens.css + base.css + components/*.css
```

Cada feature aísla su UI, estado, tipos y acceso a API. El transporte al BFF
vive en `shared/bff`; la sesión y el tema en `shared/stores`.

## Sistema de diseño

Nothing Design: negro OLED, tipografía Doto / Space Grotesk / Space Mono,
hairline, dot-matrix, sin sombras ni gradientes. Tokens `--nd-*` en
`src/styles/tokens.css`. El rojo (`--nd-accent`) se reserva para interrupción
o acción destructiva.

## i18n

Español e inglés, con botón `[ES/EN]` en la barra lateral. Los diccionarios
viven en `src/shared/i18n/locales/`; `en.ts` está tipado contra las claves de
`es.ts`, así que una traducción faltante rompe el build.
