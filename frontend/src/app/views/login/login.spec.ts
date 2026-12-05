import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { Login } from './login';

describe('Login (componente)', () => {
  beforeEach(async () => {
    localStorage.clear();
    await TestBed.configureTestingModule({
      imports: [Login],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
  });

  it('el botón Ingresar está deshabilitado mientras el formulario es inválido', async () => {
    const fixture = TestBed.createComponent(Login);
    await fixture.whenStable();
    const boton = (fixture.nativeElement as HTMLElement).querySelector('button[type=submit]') as HTMLButtonElement;

    expect(boton.disabled).toBe(true);

    fixture.componentInstance.frmLogin.setValue({ nombreUsuario: 'estudiante', contrasena: 'Clave123!' });
    fixture.detectChanges();
    await fixture.whenStable();

    expect(boton.disabled).toBe(false);
  });

  it('muestra los intentos restantes cuando las credenciales son inválidas', async () => {
    const fixture = TestBed.createComponent(Login);
    const http = TestBed.inject(HttpTestingController);
    fixture.componentInstance.frmLogin.setValue({ nombreUsuario: 'estudiante', contrasena: 'mala123' });

    fixture.componentInstance.ingresar();
    http.expectOne('/api/auth/login').flush({ intentosRestantes: 3 }, { status: 401, statusText: 'Unauthorized' });
    fixture.detectChanges();
    await fixture.whenStable();

    expect(fixture.componentInstance.error()).toContain('3 intento(s)');
    expect((fixture.nativeElement as HTMLElement).querySelector('[role=alert]')?.textContent).toContain('incorrectos');
  });
});
