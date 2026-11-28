import { HttpInterceptorFn } from '@angular/common/http';

/**
 * Interceptor HTTP: agrega el token JWT guardado en el navegador
 * al encabezado Authorization de cada solicitud que sale hacia la API.
 * Así las pantallas no tienen que enviar el token manualmente.
 */
export const interceptorAuth: HttpInterceptorFn = (solicitud, siguiente) => {
  // Se lee el token guardado al iniciar sesión (ver servicio-auth.ts).
  const token = localStorage.getItem('eco_token');

  // Si hay token, se clona la solicitud con el encabezado Authorization.
  if (token) {
    const conToken = solicitud.clone({
      setHeaders: { Authorization: `Bearer ${token}` }
    });
    return siguiente(conToken);
  }

  // Sin token (por ejemplo en el login), la solicitud sale sin modificar.
  return siguiente(solicitud);
};