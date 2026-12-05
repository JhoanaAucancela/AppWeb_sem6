# Semana 6 – Tarea 1: Login simple con Angular y .NET

Login en **Angular 22** + **ASP.NET Core (.NET 10)** que:

- guarda el **nombre del usuario en `localStorage`** (clave `usuario`), y
- **valida la sesión desde el backend** con una cookie `HttpOnly` en cada ruta protegida.

![Demo](docs/demo.gif)

## Estructura del repositorio

```
Semana 6/
├── backend/
│   ├── LoginSesion.slnx
│   ├── LoginSesion.Api/                  # API REST
│   │   ├── Controllers/                  # AuthController (csrf, login, sesion, logout), PanelController
│   │   ├── Servicios/                    # AuthServicio (credenciales + bloqueo), SesionAlmacenMemoria
│   │   ├── Repositorios/                 # IUsuarioRepositorio + implementación desde configuración
│   │   ├── Seguridad/                    # XsrfServicio, ValidarXsrfFiltro, claims
│   │   ├── Modelos/ · Dtos/ · Configuracion/
│   │   ├── Program.cs                    # DI, cookie, antiforgery, CORS, manejo de errores
│   │   ├── appsettings.json              # opciones de sesión y usuarios demo (solo hashes)
│   │   └── LoginSesion.Api.http          # peticiones de prueba
│   └── LoginSesion.Tests/                # xUnit: unitarias + integración (WebApplicationFactory)
├── frontend/                             # Angular
│   ├── proxy.conf.json                   # /api -> https://localhost:7138
│   └── src/
│       ├── environments/                 # apiUrl por entorno
│       └── app/
│           ├── services/auth.ts          # estado de sesión centralizado (signals)
│           ├── interceptors/auth-interceptor.ts
│           ├── guards/auth-guard.ts      # authGuard + invitadoGuard
│           ├── views/login/ · views/panel/
│           └── componentes/navbar/
└── docs/
    ├── LoginSesion.postman_collection.json
    ├── demo.gif
    └── capturas/
```

## Requisitos

- .NET SDK 10
- Node.js 20+ y npm
- Certificado HTTPS de desarrollo: `dotnet dev-certs https --trust` (una sola vez)

## Cómo ejecutar

### 1. Backend (.NET)

```bash
cd backend/LoginSesion.Api
dotnet run --launch-profile https
```

La API queda en `https://localhost:7138`.

### 2. Frontend (Angular)

```bash
cd frontend
npm install
npm start
```

Abrir `http://localhost:4200`. El servidor de Angular reenvía `/api/*` a la API mediante `proxy.conf.json`,
así el navegador ve front y API como **el mismo origen** (necesario para `SameSite=Strict` y para que Angular
adjunte automáticamente la cabecera XSRF).

### Usuarios de prueba

| Usuario      | Contraseña  | Rol     |
|--------------|-------------|---------|
| `estudiante` | `Clave123!` | Usuario |
| `admin`      | `Admin123!` | Admin   |

En el repositorio solo se guardan los **hashes PBKDF2** (`PasswordHasher`), nunca las contraseñas.

## Variables de entorno / configuración

Todo se configura en `appsettings.json` y se puede sobrescribir con variables de entorno (`__` separa niveles):

| Variable                         | Por defecto             | Descripción                                    |
|----------------------------------|-------------------------|------------------------------------------------|
| `ASPNETCORE_ENVIRONMENT`         | `Development`           | Entorno de ejecución                           |
| `Sesion__NombreCookie`           | `LoginSesion.Auth`      | Nombre de la cookie de sesión                  |
| `Sesion__MinutosExpiracion`      | `15`                    | Minutos de inactividad antes de expirar        |
| `Sesion__MaxIntentosFallidos`    | `5`                     | Intentos fallidos antes de bloquear el usuario |
| `Sesion__MinutosBloqueo`         | `5`                     | Duración del bloqueo                           |
| `Cors__OrigenesPermitidos__0`    | `http://localhost:4200` | Origen permitido si no se usa el proxy         |

Frontend: `src/environments/environment.ts` (`apiUrl: '/api'`) y `environment.prod.ts` para producción.

Ejemplo para ver la expiración rápido (PowerShell):

```powershell
$env:Sesion__MinutosExpiracion = "1"; dotnet run --launch-profile https
```

## Cómo funciona

```
Angular                                   API .NET
───────                                   ────────
inicio ── GET /api/auth/csrf ───────────► cookie XSRF-TOKEN (legible) + cookie antiforgery (HttpOnly)
login  ── POST /api/auth/login ─────────► valida XSRF -> valida credenciales -> revoca sesión previa
          (cabecera X-XSRF-TOKEN)          -> crea sesión nueva (Id aleatorio) -> cookie LoginSesion.Auth
          guarda nombre en localStorage ◄─ 200 { nombreUsuario, nombreCompleto, rol, expiraEn }
/panel ── authGuard: GET /api/auth/sesion► OnValidatePrincipal: ¿la sesión existe y no expiró? 200 / 401
logout ── POST /api/auth/logout ────────► revoca la sesión en el servidor y borra la cookie
```

### Seguridad de la cookie y la sesión

- Cookie **`LoginSesion.Auth`**: `HttpOnly` (JavaScript no la lee), `Secure` (solo HTTPS), `SameSite=Strict`.
- La cookie solo transporta un **Id de sesión** cifrado; la sesión vive en el servidor (`SesionAlmacenMemoria`),
  por eso el logout la invalida de verdad aunque alguien haya copiado la cookie.
- **Regeneración de sesión** tras el login: se revoca la sesión anterior y se emite un Id nuevo (evita *session fixation*).
- **Expiración deslizante**: 15 min sin actividad. El front programa una verificación a la hora de expiración y,
  si el backend responde 401, redirige a `/login?motivo=expirada`.
- **CSRF/XSRF**: antiforgery de ASP.NET con la convención de Angular (`XSRF-TOKEN` → `X-XSRF-TOKEN`).
  Un filtro global exige el token en todo POST/PUT/PATCH/DELETE (si falta → 403).
- **Reintentos**: tras 5 intentos fallidos el usuario se bloquea 5 min (429 + `Retry-After`); el front muestra
  los intentos restantes y una cuenta regresiva.
- `localStorage` solo guarda el nombre para mostrarlo; **nunca** tokens ni datos sensibles.

### Angular

- **Servicio `Auth`**: estado centralizado con signals (`usuario`, `nombre`, `autenticado`, `esAdmin`).
- **Interceptor**: `withCredentials`, reintento de GET ante fallos de red, 401 → limpia sesión y va al login,
  403 por XSRF → pide un token nuevo y repite la petición una vez.
- **Guards**: `authGuard` valida contra el backend en cada navegación protegida; `invitadoGuard` evita ver
  el login si ya hay sesión.
- **Formulario reactivo**: validaciones con mensajes, botón deshabilitado mientras es inválido o está enviando,
  `label`/`aria-*`, `autocomplete`, navegación por teclado y redirección post-login a la ruta solicitada.

## Endpoints y códigos HTTP

| Método | Ruta                | Respuestas                                                              |
|--------|---------------------|-------------------------------------------------------------------------|
| GET    | `/api/auth/csrf`    | `200` `{ token }` + cookie `XSRF-TOKEN`                                 |
| POST   | `/api/auth/login`   | `200` usuario · `400` validación · `401` credenciales · `403` sin XSRF · `429` bloqueado |
| GET    | `/api/auth/sesion`  | `200` usuario · `401` sin sesión / expirada                             |
| POST   | `/api/auth/logout`  | `204` · `403` sin XSRF                                                  |
| GET    | `/api/panel`        | `200` · `401`                                                           |
| GET    | `/api/panel/admin`  | `200` (rol Admin) · `403` (otro rol) · `401`                            |

Los errores se devuelven en formato `ProblemDetails` (JSON); excepciones no controladas → `500`.

## Pruebas

### Backend (xUnit – 23 pruebas)

```bash
cd backend
dotnet test
```

- `AuthServicioTests`: credenciales válidas/ inválidas, intentos restantes, bloqueo y desbloqueo.
- `SesionAlmacenTests`: Id único, expiración, renovación por actividad, revocación.
- `FlujoAuthTests` (integración): 401 sin sesión, 403 sin XSRF, 400 datos inválidos, 401 credenciales,
  flags de la cookie, flujo login → sesión → logout, cookie robada inútil tras logout, regeneración de sesión,
  403 por rol y 200 para admin.

### Frontend (Vitest – 9 pruebas)

```bash
cd frontend
npm test -- --watch=false
```

Servicio `Auth` (localStorage, logout, sesión inválida), `authGuard` y componente `Login`
(botón deshabilitado, mensaje de intentos restantes).

### Pruebas manuales

- **`.http`**: `backend/LoginSesion.Api/LoginSesion.Api.http` (Visual Studio o VS Code + REST Client).
- **Postman**: importar `docs/LoginSesion.postman_collection.json`, desactivar *SSL certificate verification*
  y ejecutar la colección completa con el *Runner* (cada petición tiene sus tests de código HTTP).

## Capturas

| | |
|---|---|
| ![Login](docs/capturas/01-login.jpg) | ![Credenciales inválidas](docs/capturas/02-credenciales-invalidas.jpg) |
| ![Panel](docs/capturas/03-panel-estudiante.jpg) | ![403 por rol](docs/capturas/04-403-sin-rol-admin.jpg) |
| ![Logout](docs/capturas/05-logout.jpg) | ![Admin 200](docs/capturas/06-admin-200.jpg) |
| ![Sesión expirada](docs/capturas/07-sesion-expirada.jpg) | ![Bloqueo](docs/capturas/08-bloqueo-reintentos.jpg) |
