import { Component, inject } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Auth } from '../../services/auth';

@Component({
  imports: [RouterLink],
  selector: 'app-navbar',
  templateUrl: './navbar.html',
})
export class Navbar {

  protected readonly auth = inject(Auth);
  private readonly router = inject(Router);

  cerrarSesion(){
    this.auth.logout().subscribe(() => {
      this.router.navigate(['/login'], { queryParams: { motivo: 'logout' } });
    });
  }
}
