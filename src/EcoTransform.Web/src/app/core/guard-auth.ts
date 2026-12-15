import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { ServicioAuth } from './servicio-auth';
import { RolUsuario } from './modelos';

/**
 * Guard de rutas: protege una ruta exigiendo sesión iniciada y,
 * opcionalmente, que el usuario tenga alguno de los roles indicados.
 *
 * Uso en app.routes.ts:
 *   { path: 'proveedores', canActivate: [guardAuth('ADM', 'REC')], ... }
 *   { path: 'inicio', canActivate: [guardAuth()], ... }   // cualquier usuario con sesión
 *
 * - Sin sesión (o con el token vencido): limpia la sesión y redirige a /login.
 * - Con sesión pero sin el rol requerido: redirige a /inicio.
 */
export function guardAuth(...rolesPermitidos: RolUsuario[]): CanActivateFn {
  return () => {
    const auth = inject(ServicioAuth);
    const router = inject(Router);

    // 1. Exigir sesión vigente.
    if (!auth.autenticado()) {
      // Si había una sesión vencida, se borra para no dejar datos obsoletos.
      auth.cerrarSesion();
      return router.createUrlTree(['/login']);
    }

    if (auth.sesion()?.debeCambiarContrasena) {
      return router.createUrlTree(['/login']);
    }

    // 2. Si la ruta no pide roles concretos, basta con tener sesión.
    if (rolesPermitidos.length === 0) {
      return true;
    }

    // 3. Comprobar que el rol del usuario esté entre los permitidos.
    if (auth.tieneRol(...rolesPermitidos)) {
      return true;
    }

    // 4. Sin permiso: volver a la pantalla de inicio.
    return router.createUrlTree(['/inicio']);
  };
}
