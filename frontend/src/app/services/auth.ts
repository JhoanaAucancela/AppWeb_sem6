import { HttpClient } from '@angular/common/http';
import { computed, inject, Service, signal } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, map, Observable, of, tap } from 'rxjs';
import { environment } from '../../environments/environment';
import { ILogin, IUsuarioSesion } from '../interfases/iusuario-sesion';

/** Clave de localStorage donde se guarda el nombre del usuario (solo para mostrarlo; no es la sesión). */
export const CLAVE_USUARIO = 'usuario';

/**
 * Estado de autenticación centralizado.
 * La sesión real vive en una cookie HttpOnly que JavaScript no puede leer;
 * localStorage solo guarda el nombre y el backend siempre tiene la última palabra.
 */
@Service()
export class Auth {

  private readonly _http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly ruta = `${environment.apiUrl}/auth`;
  private temporizadorExpiracion?: ReturnType<typeof setTimeout>;

  private readonly _usuario = signal<IUsuarioSesion | null>(null);
  private readonly _nombreGuardado = signal<string | null>(localStorage.getItem(CLAVE_USUARIO));

  readonly usuario = this._usuario.asReadonly();
  readonly nombre = computed(() => this._usuario()?.nombreCompleto ?? this._nombreGuardado());
  readonly autenticado = computed(() => this._usuario() !== null);
  readonly esAdmin = computed(() => this._usuario()?.rol === 'Admin');

  /** Pide la cookie XSRF-TOKEN; se llama al iniciar la app y cuando el token queda inválido. */
  refrescarXsrf(): Observable<void> {
    return this._http.get<{ token: string }>(`${this.ruta}/csrf`).pipe(map(() => undefined));
  }

  login(datos: ILogin): Observable<IUsuarioSesion> {
    return this._http.post<IUsuarioSesion>(`${this.ruta}/login`, datos).pipe(
      tap(usuario => this.guardarSesion(usuario))
    );
  }

  logout(): Observable<void> {
    return this._http.post<void>(`${this.ruta}/logout`, {}).pipe(
      // Aunque el servidor falle, el cliente no debe quedarse con datos de la sesión.
      catchError(() => of(undefined)),
      tap(() => this.limpiarSesionLocal())
    );
  }

  /** Pregunta al backend si la cookie de sesión sigue siendo válida. */
  verificarSesion(): Observable<boolean> {
    return this._http.get<IUsuarioSesion>(`${this.ruta}/sesion`).pipe(
      tap(usuario => this.guardarSesion(usuario)),
      map(() => true),
      catchError(() => {
        this.limpiarSesionLocal();
        return of(false);
      })
    );
  }

  /** Valida la sesión y, si ya no es válida, lleva al login avisando que expiró. */
  comprobarExpiracion(): void {
    this.verificarSesion().subscribe(valida => {
      if (!valida) {
        this.router.navigate(['/login'], { queryParams: { motivo: 'expirada' } });
      }
    });
  }

  limpiarSesionLocal(): void {
    clearTimeout(this.temporizadorExpiracion);
    localStorage.removeItem(CLAVE_USUARIO);
    this._nombreGuardado.set(null);
    this._usuario.set(null);
  }

  private guardarSesion(usuario: IUsuarioSesion): void {
    localStorage.setItem(CLAVE_USUARIO, usuario.nombreCompleto);
    this._nombreGuardado.set(usuario.nombreCompleto);
    this._usuario.set(usuario);
    this.programarExpiracion(usuario.expiraEn);
  }

  /** Cuando llega la hora de expiración se consulta al backend (la actividad pudo haberla renovado). */
  private programarExpiracion(expiraEn: string): void {
    clearTimeout(this.temporizadorExpiracion);
    const ms = new Date(expiraEn).getTime() - Date.now() + 1000;
    this.temporizadorExpiracion = setTimeout(() => this.comprobarExpiracion(), Math.min(Math.max(ms, 0), 2_000_000_000));
  }
}
