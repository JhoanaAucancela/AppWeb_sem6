import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, input, OnDestroy, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { Auth } from '../../services/auth';

@Component({
  imports: [ReactiveFormsModule],
  selector: 'app-login',
  styleUrl: './login.css',
  templateUrl: './login.html',
})
export class Login implements OnDestroy {

  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(Auth);
  private readonly router = inject(Router);

  /** Parámetros de la URL (?motivo=expirada&redirect=/panel). */
  readonly motivo = input<string>();
  readonly redirect = input<string>();

  readonly cargando = signal(false);
  readonly error = signal<string | null>(null);
  readonly segundosBloqueo = signal(0);
  readonly mostrarContrasena = signal(false);

  private temporizador?: ReturnType<typeof setInterval>;

  readonly frmLogin = this.fb.nonNullable.group({
    nombreUsuario: ['', [Validators.required, Validators.minLength(3), Validators.maxLength(50)]],
    contrasena: ['', [Validators.required, Validators.minLength(6), Validators.maxLength(100)]],
  });

  ingresar(){
    if(this.frmLogin.invalid || this.cargando() || this.segundosBloqueo() > 0){
      this.frmLogin.markAllAsTouched();
      return;
    }

    this.cargando.set(true);
    this.error.set(null);

    this.auth.login(this.frmLogin.getRawValue()).subscribe({
      next: () => {
        this.cargando.set(false);
        const destino = this.redirect()?.startsWith('/') ? this.redirect()! : '/panel';
        this.router.navigateByUrl(destino);
      },
      error: (err: HttpErrorResponse) => {
        this.cargando.set(false);
        this.frmLogin.controls.contrasena.reset();
        this.error.set(this.mensajeDeError(err));
      }
    });
  }

  private mensajeDeError(err: HttpErrorResponse): string {
    switch(err.status){
      case 0:
        return 'No se pudo conectar con el servidor. Verifique que la API esté en ejecución.';
      case 400:
        return 'Datos inválidos: ' + Object.values(err.error?.errors ?? {}).flat().join(' ');
      case 401: {
        const restantes = err.error?.intentosRestantes;
        return restantes !== undefined
          ? `Usuario o contraseña incorrectos. Le quedan ${restantes} intento(s).`
          : 'Usuario o contraseña incorrectos.';
      }
      case 403:
        return 'La petición fue rechazada por seguridad. Recargue la página e intente de nuevo.';
      case 429:
        this.iniciarBloqueo(Number(err.headers.get('Retry-After')) || 60);
        return 'Demasiados intentos fallidos. Su usuario quedó bloqueado temporalmente.';
      default:
        return 'Ocurrió un error inesperado. Intente más tarde.';
    }
  }

  private iniciarBloqueo(segundos: number){
    clearInterval(this.temporizador);
    this.segundosBloqueo.set(segundos);
    this.temporizador = setInterval(() => {
      this.segundosBloqueo.update(s => s - 1);
      if(this.segundosBloqueo() <= 0){
        clearInterval(this.temporizador);
        this.error.set(null);
      }
    }, 1000);
  }

  ngOnDestroy(){
    clearInterval(this.temporizador);
  }
}
