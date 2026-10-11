# ♟️ Ajedrez Online (chess.nexsmart.com.mx)

Plataforma web de ajedrez en tiempo real construida con **Vue 3**, **TypeScript**, **.NET 10 Web API**, **SignalR** y **PostgreSQL**, siguiendo la filosofía estética **Nothing Design System** (negro OLED, tipografía Space Mono / Doto, bordes hairline de 1px y animaciones mecánicas).

---

## 🚀 Contexto del Proyecto

El objetivo de este proyecto es ofrecer una experiencia de ajedrez multijugador fluida, rápida y responsiva en tiempo real. Cuenta con motor de ajedrez y validación de reglas FEN en backend y frontend, emparejamiento automático por salas, control de reloj digital por incrementos, sistema de clasificación Elo, historial interactivo de jugadas con reproductor PGN, estadísticas detalladas y logros.

- **URL de Producción:** [https://chess.nexsmart.com.mx](https://chess.nexsmart.com.mx)

---

## ⚡ Funcionalidades Principales

1. **Matchmaking en Tiempo Real:**
   - Selección de tipo de partida, modo y ritmo (Bullet `1+0`, Blitz `3+0` / `3+2` / `5+3`, Rápida `10+0`).
   - Sala de espera animada con cronómetro en vivo y matriz de puntos 5×5 Nothing.
   - Emparejamiento automático de jugadores y redirección instantánea a la partida.

2. **Partida en Tiempo Real:**
   - Tablero interactivo con arrastrar/clic, resaltado de jugadas válidas y animación de piezas.
   - Validación completa de reglas: enroques, peón al paso, promoción de piezas, jaque, jaque mate y tablas.
   - Reloj digital desincronizable por turno con tiempo de gracia para reconexiones.
   - Botón de rendición (*Abandono*), nueva partida y *Forzar Cierre* (en caso de bloqueo de estado, finaliza como tablas).

3. **Historial de Partidas y Repeticiones (Replay):**
   - Historial paginado con filtros por resultado (Todas, Victorias, Tablas, Derrotas).
   - Visualizador interactivo de repetición PGN con controles paso a paso, atajos de teclado (`←` `→`, `Espacio`) y modo reproducción automática.

4. **Tabla de Líderes (Ranking Elo):**
   - Clasificación global y por categorías (Bullet, Blitz, Rápida, Clásica).
   - Cálculo automático de puntos Elo tras cada partida según la fórmula oficial.

5. **Perfil de Jugador y Logros:**
   - Tarjetas de rendimiento con partidas jugadas, porcentaje de victorias, efectividad y rachas.
   - Sistema de Logros con seguimiento de metas y fecha de desbloqueo.

6. **Gestión de Cuenta y Seguridad:**
   - Autenticación JWT autocontenida y persistente.
   - Revocación dirigida de sesiones por dispositivo o cierre masivo en todas las sesiones.
   - Cambio seguro de contraseña.

7. **Internacionalización y Temas:**
   - Multilenguaje nativo (**Español** / **Inglés**).
   - Alternador de tema **Oscuro OLED** y **Claro (Manual Técnico)**.

---

## 🛠️ Stack Tecnológico

### **Frontend**
- **Framework:** Vue 3 (Composition API + `<script setup lang="ts">`)
- **Arquitectura:** Screaming Architecture (`src/features/*` orientada a dominio/características)
- **Lenguaje:** TypeScript
- **Bundler / Dev Server:** Vite 8 (con PWA Service Worker + Webbox)
- **Estado Global:** Pinia
- **Enrutamiento:** Vue Router
- **Iconos:** Lucide Icons (`lucide-vue-next`)
- **Pruebas Unitarias:** Vitest (66/66 tests pasados)

### **Backend**
- **Framework:** .NET 10 Web API (C# 13)
- **Arquitectura:** Clean Architecture en capas (`Domain`, `Application`, `Infrastructure`, `Api`)
- **Persistencia:** Entity Framework Core 9
- **Comunicación Realtime:** SignalR (WebSockets)
- **Pruebas Backend:** xUnit / dotnet test (363/363 tests pasados)

### **Base de Datos**
- **Motor:** PostgreSQL 16

---

## 🔑 Información Esencial y Credenciales de Entorno

### **Base de Datos PostgreSQL (Local / Producción)**
| Parámetro | Valor |
| :--- | :--- |
| **Host** | `127.0.0.1` / `localhost` |
| **Puerto** | `5433` |
| **Base de Datos** | `ajedrez_online` |
| **Usuario** | `ajedrez` |
| **Contraseña** | `dev-ajedrez-local-2026` |
| **Cadena de Conexión** | `Host=localhost;Port=5433;Database=ajedrez_online;Username=ajedrez;Password=dev-ajedrez-local-2026` |

---

### **Servicios y Puertos en el Servidor**

Los servicios corren administrados mediante `systemd` a nivel de usuario (`systemctl --user`):

| Servicio | Tipo | Puerto Interno | Comando / Ruta |
| :--- | :--- | :--- | :--- |
| `chess-api.service` | Backend .NET 10 | `5001` | `/home/axel/projects/ajedrez-online/publish/Chess.Api` |
| `chess-frontend.service` | Frontend Vite | `5000` | `npx serve -s dist -l 5000` en `client/chess-client` |

---

## 📂 Estructura del Proyecto

```
ajedrez-online/
├── client/chess-client/       # Código fuente del Frontend (Vue 3 + Vite + TS)
│   ├── src/
│   │   ├── features/          # Vistas (sala, partida, historial, perfil, ranking, cuenta)
│   │   ├── shared/            # Componentes compartidos, i18n, stores Pinia, cliente HTTP/SignalR
│   │   └── styles/            # Tokens Nothing DS, base CSS, componentes y temas
│   └── dist/                  # Bundle compilado de producción
├── src/                       # Código fuente del Backend (.NET 10)
│   ├── Chess.Api/             # Controllers, Endpoints HTTP y Hub SignalR
│   ├── Chess.Application/     # Casos de uso (Matchmaking, Partidas, Clasificación, Usuarios)
│   ├── Chess.Domain/          # Entidades de dominio, reglas del juego y tablero FEN
│   └── Chess.Infrastructure/   # DbContext EF Core, Repositorios Npgsql y Hashing
├── database/                  # Scripts DDL y semillas de inicialización (seed/seed.sql)
├── publish/                   # Binarios compilados de producción del Backend .NET
└── README.md                  # Documentación del proyecto
```

---

## 🔧 Comandos Útiles de Despliegue y Mantenimiento

### **1. Ejecutar Pruebas**
```bash
# Pruebas de Frontend (Vitest)
cd client/chess-client
npm run test -- --run

# Check de tipos TypeScript
npx vue-tsc --noEmit

# Pruebas de Backend (.NET)
cd /home/axel/projects/ajedrez-online
dotnet test
```

### **2. Compilar y Publicar Frontend**
```bash
cd client/chess-client
npm run build
systemctl --user restart chess-frontend
```

### **3. Compilar y Publicar Backend**
```bash
cd /home/axel/projects/ajedrez-online
dotnet publish src/Chess.Api/Chess.Api.csproj -c Release -o publish/
systemctl --user restart chess-api
```

### **4. Ver Estado de los Servicios**
```bash
systemctl --user status chess-api chess-frontend --no-pager
```

---

## 📝 Licencia y Autoría

Desarrollado para **Nexsmart** por **Axel Carlin**. Todos los derechos reservados.
