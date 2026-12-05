import { Routes } from '@angular/router';
import { authGuard, invitadoGuard } from './guards/auth-guard';
import { Login } from './views/login/login';
import { Panel } from './views/panel/panel';

export const routes: Routes = [
    { path:'', redirectTo:'panel', pathMatch:'full' },
    { path:'login', component:Login, canActivate:[invitadoGuard], title:'Iniciar sesión' },
    { path:'panel', component:Panel, canActivate:[authGuard], title:'Panel' },
    { path:'**', redirectTo:'panel' },
];
