import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, Router, RouterStateSnapshot, UrlTree } from '@angular/router';
import { Observable, of } from 'rxjs';
import { Auth } from '../services/auth';
import { authGuard } from './auth-guard';

describe('authGuard', () => {
  const ejecutar = (sesionValida: boolean) => {
    TestBed.configureTestingModule({
      providers: [{ provide: Auth, useValue: { verificarSesion: () => of(sesionValida) } }],
    });
    let resultado: boolean | UrlTree | undefined;
    const salida = TestBed.runInInjectionContext(() =>
      authGuard({} as ActivatedRouteSnapshot, { url: '/panel' } as RouterStateSnapshot)) as Observable<boolean | UrlTree>;
    salida.subscribe(r => resultado = r);
    return resultado;
  };

  it('permite el acceso con sesión válida', () => {
    expect(ejecutar(true)).toBe(true);
  });

  it('redirige al login (con la ruta de retorno) si no hay sesión', () => {
    const resultado = ejecutar(false);
    const router = TestBed.inject(Router);

    expect(resultado instanceof UrlTree).toBe(true);
    expect(router.serializeUrl(resultado as UrlTree)).toBe('/login?redirect=%2Fpanel');
  });
});
