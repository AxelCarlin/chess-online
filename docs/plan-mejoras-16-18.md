# Plan de mejora - Fases 16-18 (post-cierre)

## 1. Objetivo

Cerrar las brechas detectadas en la evaluación de cierre de las Fases 16-18
(Elo, estadísticas/rankings y logros/rachas) para elevar la calidad del
subsistema sin introducir cambios de esquema invasivos ni alcance ajeno:

1. Cobertura de la capa HTTP (endpoints públicos de lectura).
2. Tests de las ramas de error de los casos de uso de la Fase 18.
3. Robustez de la escritura de logros frente a concurrencia fuera del lock Elo.
4. Exponer `Meta`/`Progreso`/estado de desbloqueo en el contrato de logros.
5. Herramienta de verificación de seeds sin falsos negativos sobre una base de
   desarrollo "sucia".

## 2. Decisiones (interrogadas con la skill socratic)

| # | Decisión | Elección y razón |
|---|---|---|
| Q1 · Alcance | Incluir endurecimiento operativo | **Sí, acotado**: se endurece `tools/phase5/verify_seed.py`. **No** se agrega logging explícito en la liquidación: ASP.NET registra la excepción no controlada y el mensaje de `LiquidarPartidoFin.LiquidarObligatorioAsync` ya incluye `idPartida`; propagar un `ILogger` a 5 casos de uso no aporta valor material. |
| Q2 · Contrato de logros | Exponer progreso | **Sí**: `LogroDatos` gana `Id`, `Meta`, `Progreso` y `Desbloqueado` (campos aditivos). |
| Q3 · `VerificarLogroAsync` | Re-contraer por `IdLogro` | **Sí**: deja de comparar por descripción (texto libre) y mantiene la trazabilidad del plan T18.4. |
| D1 · Esquema | Sin cambios | El índice único `LogroUsuario (IdUsuario, IdLogro)` ya existe; se reutiliza para el `ON CONFLICT` (defensa en profundidad). |

Contexto que sustenta las decisiones:

- `client/chess-client` es un placeholder vacío: no hay consumidores del payload
  actual, por lo que enriquecer `LogroDatos` es seguro (y aditivo).
- `VerificarLogroAsync` no tiene llamadores; endurecerlo no rompe nada.
- El único `(IdUsuario, IdLogro)` está en la base viva y en el SQL normalizado.

## 3. Fases y tareas

### M1 - Robustez de escritura de logros (Data)

| # | Tarea | Detalle |
|---|---|---|
| M1.1 | `AplicarLogrosAsync` con upsert | `INSERT … ON CONFLICT ("IdUsuario","IdLogro") DO UPDATE`; `Progreso = GREATEST(existente, nuevo)`; `FechaObtencion = COALESCE(existente, nuevo)`. Idempotente y seguro fuera del lock del Elo. |
| M1.2 | `VerificarLogroAsync` por `IdLogro` | Cambia el contrato `(idUsuario, tipoLogro)` → `(idUsuario, idLogro)`. |

Aceptación: comportamiento observable idéntico; sin cambios de esquema; build y
suite en verde.

Tests (integración PostgreSQL): doble evaluación idempotente; invocación
concurrente desde dos scopes sin violar el único; regresión de progreso (no
retrocede).

### M2 - Contrato de logros enriquecido (API) y cobertura

| # | Tarea | Detalle |
|---|---|---|
| M2.1 | `LogroDatos` aditivo | `Id`, `Meta`, `Progreso`, `Desbloqueado` junto a `Tipo`, `Descripcion`, `FechaDesbloqueo`, `EstaActivo`. |
| M2.2 | Proyección con `Meta` | `ObtenerLogrosAsync` incluye `Meta`, `Progreso` y `Desbloqueado`. |
| M2.3 | Tests de API | `GET /api/logros`, `/api/estadisticas/mias` y `/api/estadisticas/ranking/{tipo}`: 401 sin token, 200 con token, forma del payload. |
| M2.4 | Tests de casos de uso | Ramas de error de `ObtenerLogrosUsuario`, `ActualizarRachasYLogrosPartida` y delegación de `DesbloquearLogro`. |

Aceptación: cada test puede fallar por la razón correcta; campos aditivos;
`/api/logros` documentado con progreso.

### M3 - Endurecimiento operativo (opt-in)

| # | Tarea | Detalle |
|---|---|---|
| M3.1 | `verify_seed.py` con datos de ejecución | Flag `--permitir-datos-ejecucion` (alias `--allow-dirty`): relaja el conteo de `Usuario` a `>= 1` y reporta las tablas de ejecución como `[INFO]` sin contarlas como fallo. El modo por defecto sigue siendo estricto (seed fresco). |

### M4 - Documentación y cierre

- Actualizar `docs/fase18-logros-rachas.md` (contrato, tests, limitaciones) y
  `docs/fase17-estadisticas-rankings-historial.md` (shape de `LogroDatos`).
- Registrar el cambio en este documento (sección de ejecución).
- Un commit por fase (M1, M2, M3, M4).

## 4. Criterios de aceptación globales

- Build con 0 errores y sin warnings nuevos.
- Sin cambios de tablas ni columnas (solo reutilización de índices existentes).
- Suite completa en verde y reproducible; los tests nuevos fallan por la razón
  correcta (verificado con control negativo donde aplique).
- `/api/logros` y `/api/estadisticas/mias` cubiertos por tests de contrato.
- `VerificarLogroAsync` sin dependencia de texto libre.
- `AplicarLogrosAsync` idempotente y seguro fuera del lock Elo.

## 5. Riesgos y mitigación

| Riesgo | Mitigación |
|---|---|
| Tests de API frágiles por estado compartido de la BD | Correos únicos y limpieza con `PruebasDatos.LimpiarAsync` (patrón existente). |
| Cambio de contrato de logros | Campos aditivos; sin consumidores detectados. |
| El upsert retrocede progreso o re-fecha logros | `GREATEST` + `COALESCE` con tests explícitos. |
| Divergencia base viva / SQL normalizado | No hay DDL nuevo; verificación al cierre. |

## 6. Estado de ejecución (cierre)

> [!success] Plan ejecutado
> Las tres mejoras están completas, la suite está verde y cada una quedó
> commiteada por separado. Sin cambios de esquema.

| Mejora | Commit | Verificación |
|---|---|---|
| M1 · Robustez de escritura de logros | `608577c` | 3 tests de integración (idempotencia/regresión, concurrencia, por `IdLogro`). |
| M2 · Contrato de logros y cobertura | `7992477` | 7 tests de API + 7 de casos de uso/repositorio. |
| M3 · `verify_seed.py` con datos de ejecución | `8dd955d` | Modo estricto falla en DB sucia; `--permitir-datos-ejecucion` garantiza UNIQUE/FK y sale 0. |

- **Build:** 0 errores; 2 warnings preexistentes (`PartidaRepository`, ajenos).
- **Tests:** 299 → **317/317** en verde (integración PostgreSQL incluida).
- **Sin cambios de tablas ni columnas**: se reutiliza el índice único
  `LogroUsuario (IdUsuario, IdLogro)`.
- **Decisiones:** Q1 acotada (sin logging redundante), Q2 aplicada (contrato
  enriquecido), Q3 aplicada (`VerificarLogroAsync` por `IdLogro`). Q3 se revisó
  en la Ronda R (§7): al no tener llamadores, la función se eliminó.

## 7. Ronda R - cierre de brechas de la evaluación

La evaluación de M1–M4 (9.0/10) enumeró cinco brechas. La Ronda R las cierra sin
cambios de esquema, con un commit por ronda y control negativo donde el riesgo
era la sensibilidad del test.

### 7.1 Decisiones

| # | Decisión | Elección y razón |
|---|---|---|
| D-R1 · `VerificarLogroAsync` | Eliminar | No tenía llamadores en `src/` (código muerto, YAGNI) ni endpoint propio. Se retira del puerto, la implementación y el fake. Reintroducir es trivial si aparece un consumidor real. Supersede M1.2. |
| D-R2 · `EstaActivo` | Eliminar | `EstaActivo = (Estatus == 1)` es siempre `true` (la fila solo existe estando activa). El desbloqueo se lee de `Desbloqueado` + `FechaDesbloqueo`; se evita un campo redundante y engañoso. |

### 7.2 Tareas y resultado

| # | Tarea | Resultado |
|---|---|---|
| R1 | Control negativo del test de concurrencia | Se revirtió temporalmente `AplicarLogrosAsync` al read-then-write previo y se corrió el test 20 veces: **20/20 fallos** con `23505 duplicate key value violates unique constraint "LogroUsuario_IdUsuario_IdLogro_idx"`. Con el upsert actual volvió a **4/4** verde. El test es sensible: no requirió rediseño. |
| R2 | Cobertura de `/api/estadisticas/mias` | 2 tests: **404** con usuario eliminado y token vigente (claims ya emitidos); payload **anidado** de logros con `id`/`meta`/`progreso`/`desbloqueado`/`fechaDesbloqueo`. |
| R3 | Limpieza de contrato | D-R1 y D-R2 aplicadas en puerto, implementación, fake, `LogroDatos` y proyección; se retira el test del código muerto. |
| R4 | Documentación y cierre | Esta sección y actualización de `fase18` / `plan-fases-16-18`. |

### 7.3 Estado de ejecución

| Ronda | Commit | Verificación |
|---|---|---|
| R1 · Control negativo | (sin código; evidencia en §7.2) | 20/20 fallos con la implementación antigua; 4/4 verde tras restaurar. |
| R2 · Cobertura `/mias` | `126b825` | `LogrosEstadisticasEndpointsTests`: 9/9 en verde. |
| R3 · Limpieza de contrato | `6a7b213` | `VerificarLogroAsync` y `EstaActivo` sin referencias. |
| R4 · Documentación | este commit | Este documento y las notas de fase. |

- **Build:** 0 errores; 2 warnings preexistentes (`PartidaRepository`, ajenos).
- **Tests:** 317 → **318/318** en verde (se retiró 1 test de código muerto y se
  añadieron 2 de contrato HTTP).
- **Sin cambios de tablas ni columnas.**

## 8. Ronda S - endurecimiento post-evaluación

La evaluación de la Ronda R (8.5/10) señaló tres brechas residuales. La Ronda S
las cierra sin cambios de esquema y con un commit por tarea.

### 8.1 Decisiones

| # | Decisión | Elección y razón |
|---|---|---|
| S1 · Concurrencia | Endurecer el test existente | Se añaden aserciones de *semántica* (estado final y desbloqueo único) y se sube a 8 evaluaciones simultáneas; no se duplica el andamiaje de scopes. |
| S2 · Control negativo | Script reproducible | `tools/quality/control_negativo_concurrencia.py` revierte el upsert, exige fallo y restaura; además un test blinda el índice único, base del `ON CONFLICT`. |
| S3 · Contrato | Snapshot de propiedades | Fija el contrato JSON de `LogroDatos` y de `/mias`: un alta/baja de campo rompe el test. |
| S4 · `VerificarLogroAsync` | No resucitar | Se documenta el criterio de reintroducción (solo con consumidor + endpoint + test) en `fase18` §13. |

### 8.2 Tareas y resultado

| # | Tarea | Resultado |
|---|---|---|
| S1 | Test de concurrencia con semántica | `Aplicar_logros_concurrente_conserva_el_estado`: 8 evaluaciones en paralelo; 6 filas, `Progreso == 2` en todas, desbloqueo solo en Id 1 y 3, y una segunda tanda no re-fecha. Estable en 12/12 ejecuciones. |
| S2 | Control negativo reproducible | El script falla con el read-then-write (`23505`) y pasa restaurado (salida 0). `Indice_unico_de_LogroUsuario_rechaza_duplicados` verifica la defensa en profundidad. |
| S3 | Snapshot de contrato | Claves de `/api/logros` (7) y de `/mias` (10 top-level + 7 anidadas). Control negativo: reinyectar `EstaActivo` rompe ambos tests (2/2). |
| S4 | Documentación y cierre | Esta sección y actualización de `fase18`/`plan-fases-16-18`. |

### 8.3 Uso del control negativo

```bash
python3 tools/quality/control_negativo_concurrencia.py
```

Salida `0` = el test de concurrencia es sensible (falla con la implementación no
atómica y pasa con la actual). Si `AplicarLogrosAsync` se refactoriza, el script
falla pidiendo actualizar su fixture: nunca da un falso verde.

### 8.4 Estado de ejecución

| Tarea | Commit | Verificación |
|---|---|---|
| S1 · Concurrencia semántica | `f1f64d5` | 0/12 fallos; 4/4 en el archivo de integración. |
| S2 · Control negativo reproducible | `0f9c580` | Script sale 0; invariante del índice único verde. |
| S3 · Snapshot de contrato | `fc21f96` | 2/2 snapshot; control negativo 2/2 fallos al reinyectar `EstaActivo`. |
| S4 · Documentación | este commit | — |

- **Build:** 0 errores; 2 warnings preexistentes (`PartidaRepository`, ajenos).
- **Tests:** 318 → **321/321** en verde.
- **Sin cambios de tablas ni columnas.**

## 9. Ronda T - coherencia de autenticación

La Ronda S cerró las brechas del subsistema de logros/estadísticas; quedaba una
brecha transversal señalada desde la Ronda R: el JWT es autocontenido y solo se
valida por firma/emisor/audiencia/vigencia, de modo que una cuenta borrada o
desactivada seguía operando hasta 60 minutos, y el login tampoco miraba el estado.

### 9.1 Decisiones

| # | Decisión | Elección y razón |
|---|---|---|
| T-a | Dónde revalidar | `JwtBearerEvents.OnTokenValidated`: produce 401 con `context.Fail`, cubre la API **y** el handshake de SignalR, y no obliga a recordar una policy en cada grupo. |
| T-b | Qué cuenta como "activa" | `Estatus == 1` **y** `IdEstadoUsuario == 1` (Activo). El primero es soft-delete; el segundo, el estado funcional (1=Activo, 2=Inactivo). |
| T-c | Login | Rechaza cuentas no activas con el **mismo** 401 genérico (no filtra si el correo existe). |
| T-d | Revocación dirigida (security stamp / token version) | Fuera de alcance: exigiría columna + migración. La revalidación por petición la hace innecesaria (YAGNI). |
| T-e | Test 404 de R2 | Pasa a **401**: con revalidación, el token inválido se corta antes de llegar al caso de uso. La rama 404 sigue cubierta por el test de caso de uso (`EstadisticasNoEncontradas`). |

### 9.2 Tareas y resultado

| # | Tarea | Resultado |
|---|---|---|
| T1 | Revalidación por petición | `IUsuarioRepository.EstaActivoAsync` (lookup por PK) + `OnTokenValidated`: un usuario borrado/inactivo deja de valer aunque el token siga vigente. |
| T2 | Login rechaza cuentas no activas | `UsuarioDatos` gana `Estatus` (opcional, aditivo); `IniciarSesion` rechaza `Estatus != 1` o `IdEstadoUsuario != Activo`. |
| T3 | Tests | API (token con cuenta desactivada → 401), login inactiva/borrada → 401 genérico, infra `EstaActivoAsync` (activa/inactiva/soft-deleted/inexistente) y negotiate de SignalR con cuenta inactiva → 401. |
| T4 | Documentación y cierre | Esta sección y notas en `fase9`/`fase18`. |

### 9.3 Control negativo

Neutralizando `EstaActivoAsync` (`Task.FromResult(true)`), los tests de
revalidación (`Endpoint_protegido_con_cuenta_desactivada`,
`Negotiate_con_cuenta_inactiva`) fallan; los de login no, pues prueban el otro
mecanismo. El archivo se restaura (`git checkout`) y la suite vuelve a verde.

### 9.4 Límites conocidos (fuera de alcance)

- **Conexiones SignalR ya establecidas**: `OnTokenValidated` actúa solo en el
  handshake; una sesión viva continúa hasta cerrarse.
- **Revocación dirigida** (p. ej. al cambiar contraseña) y **refresh tokens**.
- **Caché** de la comprobación: un lookup por PK y petición es trivial a esta
  escala; si crece la carga, cachear con TTL corto.

### 9.5 Estado de ejecución

| Tarea | Commit | Verificación |
|---|---|---|
| T1 · Revalidación por petición | `1b357e2` | `/mias` con usuario borrado: 404 → 401. |
| T2 · Login rechaza cuentas no activas | `c79ea18` | Inactiva/soft-deleted → 401 genérico. |
| T3 · Tests | `c75678b` | 321 → **326/326**; control negativo 2/2. |
| T4 · Documentación | este commit | — |

- **Build:** 0 errores; 2 warnings preexistentes (`PartidaRepository`, ajenos).
- **Tests:** 321 → **326/326** en verde.
- **Sin cambios de tablas ni columnas.**

## 10. Ronda U - revocación dirigida de sesiones y cierre de conexiones

La Ronda T cerró la coherencia de autenticación para cuentas borradas o
desactivadas, pero dejó dos brechas explícitas (§9.4): (a) no había revocación
dirigida —un token robado seguía valiendo hasta 60 min— y (b) las conexiones
SignalR ya establecidas no se cerraban al revocar. La Ronda U las cierra
reutilizando la tabla existente `SesionUsuario`, **sin cambios de esquema**.

### 10.1 Decisiones

| # | Decisión | Elección y razón |
|---|---|---|
| U-a | Almacenamiento | Reutilizar `SesionUsuario` (esquema database-first, hasta ahora vacía). Sin cambios de tablas ni columnas. |
| U-b | Qué guarda `Token` | El **jti** del JWT (identificador único, no secreto), nunca el token completo: la base no almacena credenciales usables. |
| U-c | Dónde revalidar | Extender `OnTokenValidated`: se conserva `EstaActivoAsync` (Ronda T) y se añade `SesionActivaAsync(jti, idUsuario)`. Mismo 401 genérico; cubre la API y el handshake de SignalR. |
| U-d | Disparadores | `POST /logout` (sesión actual), `POST /logout-todo` (todas) y `POST /cambiar-contrasena` (revoca todas y reemite). |
| U-e | Cierre de conexiones vivas | El hub publica su `Context.Abort` en `IAbortadorConexiones`; el servicio de revocación notifica `SesionRevocada` y aborta. Se descartó sustituir `DefaultHubLifetimeManager<THub>` (mayor radio de impacto sobre el registro DI) por el delegado directo, que reutiliza el mismo `Context.Abort` ya empleado por el hub. |
| U-f | Fuera de alcance | Refresh tokens, endpoint de baja/desactivación y backplane multi-nodo (el cierre solo alcanza al proceso actual). |

### 10.2 Tareas y resultado

| # | Tarea | Resultado |
|---|---|---|
| U1 | Infraestructura de sesiones | `ISesionUsuarioRepository`/`SesionUsuarioRepository` sobre `SesionUsuario`; `RegistrarSesion` (purga expiradas + inserta); `JwtService.ResultadoToken.Jti`; `ObtenerJti`; `OnTokenValidated` exige sesión activa y vigente. |
| U2 | Revocación explícita | `CerrarSesion`/`CerrarTodasLasSesiones` + `POST /logout` y `POST /logout-todo` (204; 401 sin token). |
| U3 | Cambio de contraseña | `ErrorCode.ContrasenaActualIncorrecta`; `CambiarContrasena` verifica la actual, hashea la nueva y revoca todas las sesiones; `POST /cambiar-contrasena` reemite token nuevo. |
| U4 | Cierre de conexiones SignalR | `IAbortadorConexiones` + jti por conexión en el registro + `IServicioRevocacionSesion`; el hub registra jti/abort al conectar y los retira al desconectar. |
| U5 | Tests, control negativo y docs | Tests de `RegistrarSesion`; control negativo reproducible; esta sección y notas de fase. |

### 10.3 Endpoints

| Método | Ruta | Protegido | Respuesta |
|---|---|---|---|
| POST | `/api/auth/logout` | sí | 204 (revoca la sesión del token) / 401 |
| POST | `/api/auth/logout-todo` | sí | 204 (revoca todas) / 401 |
| POST | `/api/auth/cambiar-contrasena` | sí | 200 `{ token, expiraEn }` / 400 (actual incorrecta o nueva inválida) / 401 |

### 10.4 Control negativo reproducible

```bash
python3 tools/quality/control_negativo_revocacion.py
```

Neutraliza `SesionUsuarioRepository.SesionActivaAsync` (`Task.FromResult(true)`)
y exige que fallen los tests de revocación
(`Token_con_sesion_cerrada_devuelve_401`,
`Token_con_sesion_expirada_devuelve_401`,
`Logout_invalida_el_token_actual`,
`Logout_todo_invalida_todos_los_tokens_del_usuario`); después restaura el archivo
y exige que pasen. Salida `0` = los tests son sensibles (nunca falso verde).

### 10.5 Límites conocidos

- **Transporte LongPolling**: el cierre se verifica sobre LongPolling (el del
  cliente oficial en los tests); en WebSocket el mecanismo es el mismo
  (`HubConnectionContext.Abort`). El cliente recibe `SesionRevocada` antes del
  cierre; si el envío falla, se aborta igualmente (el cierre es la garantía).
- **Backplane**: registro y abortador viven en memoria del proceso; el escalado
  horizontal necesita propagar el cierre entre nodos (fuera de alcance).
- **Refresh tokens** y endpoint de baja/desactivación: fuera de alcance (U-f).
- **Coste por petición**: la comprobación de sesión es un lookup por el índice
  único `SesionUsuario_Token_key`; si crece la carga, cachear con TTL corto.

### 10.6 Estado de ejecución

| Ronda | Commit | Verificación |
|---|---|---|
| U1 · Infraestructura de sesiones | `92c9e73` | Login persiste el jti; sesión cerrada/expirada → 401. |
| U2 · Revocación explícita | `810a996` | `logout` invalida su token sin tocar los demás; `logout-todo` invalida todos y solo los del usuario. |
| U3 · Cambio de contraseña | `b13c54f` | Revoca todos los tokens, emite uno nuevo y el login con la nueva contraseña funciona. |
| U4 · Cierre de conexiones SignalR | `18735bf` | Cierre real sobre LongPolling; aislamiento por sesión y entre usuarios. |
| U5 · Tests, control negativo y docs | este commit | `RegistrarSesion` 2/2; control negativo sale 0. |

- **Build:** 0 errores; 2 warnings preexistentes (`PartidaRepository`, ajenos).
- **Tests:** 326 → **358/358** en verde (32 nuevos en la Ronda U).
- **Sin cambios de tablas ni columnas:** se reutiliza `SesionUsuario` y su índice
  único `SesionUsuario_Token_key`.
