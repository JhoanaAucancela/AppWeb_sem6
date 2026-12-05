import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Auth, CLAVE_USUARIO } from './auth';

describe('Auth (servicio)', () => {
  let auth: Auth;
  let http: HttpTestingController;

  const usuario = { nombreUsuario: 'estudiante', nombreCompleto: 'Estudiante Demo', rol: 'Usuario', expiraEn: new Date(Date.now() + 3_600_000).toISOString() };

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    auth = TestBed.inject(Auth);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('login exitoso guarda el nombre en localStorage y marca la sesión', () => {
    auth.login({ nombreUsuario: 'estudiante', contrasena: 'Clave123!' }).subscribe();

    const req = http.expectOne('/api/auth/login');
    expect(req.request.method).toBe('POST');
    req.flush(usuario);

    expect(localStorage.getItem(CLAVE_USUARIO)).toBe('Estudiante Demo');
    expect(auth.autenticado()).toBe(true);
    expect(auth.esAdmin()).toBe(false);
  });

  it('login fallido no guarda nada', () => {
    auth.login({ nombreUsuario: 'estudiante', contrasena: 'mala123' }).subscribe({ error: () => {} });

    http.expectOne('/api/auth/login').flush({ intentosRestantes: 4 }, { status: 401, statusText: 'Unauthorized' });

    expect(localStorage.getItem(CLAVE_USUARIO)).toBeNull();
    expect(auth.autenticado()).toBe(false);
  });

  it('verificarSesion devuelve false y limpia localStorage si el backend responde 401', () => {
    localStorage.setItem(CLAVE_USUARIO, 'Alguien');
    let resultado: boolean | undefined;

    auth.verificarSesion().subscribe(v => resultado = v);
    http.expectOne('/api/auth/sesion').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(resultado).toBe(false);
    expect(localStorage.getItem(CLAVE_USUARIO)).toBeNull();
  });

  it('logout limpia la sesión aunque el servidor falle', () => {
    localStorage.setItem(CLAVE_USUARIO, 'Estudiante Demo');

    auth.logout().subscribe();
    http.expectOne('/api/auth/logout').flush(null, { status: 500, statusText: 'Error' });

    expect(localStorage.getItem(CLAVE_USUARIO)).toBeNull();
    expect(auth.autenticado()).toBe(false);
  });
});
