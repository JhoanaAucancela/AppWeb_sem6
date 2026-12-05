export interface IUsuarioSesion {
  nombreUsuario: string;
  nombreCompleto: string;
  rol: string;
  expiraEn: string;
}

export interface ILogin {
  nombreUsuario: string;
  contrasena: string;
}
