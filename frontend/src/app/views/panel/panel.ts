import { DatePipe } from '@angular/common';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Component, inject, OnInit, signal } from '@angular/core';
import { environment } from '../../../environments/environment';
import { Auth } from '../../services/auth';

@Component({
  imports: [DatePipe],
  selector: 'app-panel',
  templateUrl: './panel.html',
})
export class Panel implements OnInit {

  protected readonly auth = inject(Auth);
  private readonly _http = inject(HttpClient);

  readonly mensaje = signal<string | null>(null);
  readonly resultadoAdmin = signal<{ ok: boolean, texto: string } | null>(null);

  ngOnInit(){
    this._http.get<{ mensaje: string }>(`${environment.apiUrl}/panel`).subscribe({
      next: datos => this.mensaje.set(datos.mensaje)
    });
  }

  /** Prueba de autorización por rol: estudiante => 403, admin => 200. */
  probarZonaAdmin(){
    this._http.get<{ mensaje: string }>(`${environment.apiUrl}/panel/admin`).subscribe({
      next: datos => this.resultadoAdmin.set({ ok: true, texto: `200 OK: ${datos.mensaje}` }),
      error: (err: HttpErrorResponse) => this.resultadoAdmin.set({
        ok: false,
        texto: err.status === 403 ? '403 Forbidden: su rol no tiene permiso para esta zona.' : `Error ${err.status}`
      })
    });
  }

  /** Vuelve a validar la sesión; si expiró, lleva al login. */
  verificarSesion(){
    this.auth.comprobarExpiracion();
  }
}
