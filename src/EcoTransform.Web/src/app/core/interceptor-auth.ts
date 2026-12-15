import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { ServicioAuth } from './servicio-auth';

/**
 * Interceptor HTTP con dos tareas:
 * 1. Agrega el token JWT al encabezado Authorization de cada solicitud.
 * 2. Si la API responde 401 (sesión vencida o token inválido), cierra
 *    la sesión y lleva al usuario a la pantalla de login.
 */
export const interceptorAuth: HttpInterceptorFn = (solicitud, siguiente) => {
  // inject() debe llamarse aquí, antes de cualquier operación asíncrona.
  const auth = inject(ServicioAuth);
  const router = inject(Router);

  // Se lee el token guardado al iniciar sesión (ver servicio-auth.ts).
  const token = sessionStorage.getItem('eco_token');

  // Si hay token, se clona la solicitud con el encabezado Authorization.
  const peticion = token
    ? solicitud.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
    : solicitud;

  return siguiente(peticion).pipe(
    catchError((error: HttpErrorResponse) => {
      // El login se excluye: ahí un 401 significa credenciales incorrectas
      // y el mensaje lo muestra la propia pantalla.
      const esLogin = solicitud.url.endsWith('/auth/login');

      if (error.status === 401 && !esLogin) {
        auth.cerrarSesion();
        router.navigate(['/login']);
      }

      // El error se vuelve a lanzar para que la pantalla también lo reciba.
      return throwError(() => error);
    }),
  );
};
