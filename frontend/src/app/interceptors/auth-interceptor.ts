import { HttpErrorResponse, HttpInterceptorFn, HttpXsrfTokenExtractor } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, retry, switchMap, throwError, timer } from 'rxjs';
import { Auth } from '../services/auth';

const RUTAS_SIN_REDIRECCION = ['/auth/login', '/auth/sesion', '/auth/csrf'];

/**
 * - Envía las cookies en todas las peticiones (withCredentials).
 * - Reintenta las peticiones GET si falla la red.
 * - 401: la sesión expiró o no existe -> limpia el estado y lleva al login.
 * - 403 por XSRF inválido: pide un token nuevo y repite la petición una vez.
 */
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(Auth);
  const router = inject(Router);
  const xsrf = inject(HttpXsrfTokenExtractor);

  const peticion = req.clone({ withCredentials: true });

  const envio = req.method === 'GET'
    ? next(peticion).pipe(retry({ count: 2, delay: (error, intento) =>
        error instanceof HttpErrorResponse && error.status === 0 ? timer(500 * intento) : throwError(() => error) }))
    : next(peticion);

  return envio.pipe(
    catchError((error: HttpErrorResponse) => {
      const esRutaAuth = RUTAS_SIN_REDIRECCION.some(ruta => req.url.endsWith(ruta));

      if (error.status === 401 && !esRutaAuth) {
        auth.limpiarSesionLocal();
        router.navigate(['/login'], { queryParams: { motivo: 'expirada', redirect: router.url } });
      }

      if (error.status === 403 && error.error?.codigo === 'xsrf_invalido' && !req.headers.has('X-Reintento')) {
        return auth.refrescarXsrf().pipe(
          switchMap(() => next(peticion.clone({
            setHeaders: { 'X-XSRF-TOKEN': xsrf.getToken() ?? '', 'X-Reintento': '1' }
          })))
        );
      }

      return throwError(() => error);
    })
  );
};
