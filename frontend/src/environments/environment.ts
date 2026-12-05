// Desarrollo: las llamadas a /api pasan por el proxy de Angular (proxy.conf.json) hacia la API .NET,
// así el navegador las ve como del mismo origen y las cookies SameSite=Strict + XSRF funcionan.
export const environment = {
  production: false,
  apiUrl: '/api',
};
