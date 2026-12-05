import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { map } from 'rxjs';
import { Auth } from '../services/auth';

/** Rutas protegidas: siempre valida la sesión contra el backend (no basta con localStorage). */
export const authGuard: CanActivateFn = (_ruta, estado) => {
  const auth = inject(Auth);
  const router = inject(Router);

  return auth.verificarSesion().pipe(
    map(valida => valida
      ? true
      : router.createUrlTree(['/login'], { queryParams: { redirect: estado.url } }))
  );
};

/** Pantalla de login: si ya hay sesión válida, envía directo al panel. */
export const invitadoGuard: CanActivateFn = () => {
  const auth = inject(Auth);
  const router = inject(Router);

  if (!localStorage.getItem('usuario')) {
    return true;
  }
  return auth.verificarSesion().pipe(
    map(valida => valida ? router.createUrlTree(['/panel']) : true)
  );
};
