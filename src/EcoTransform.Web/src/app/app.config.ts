import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter } from '@angular/router';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { routes } from './app.routes';
import { interceptorAuth } from './core/interceptor-auth';

/**
 * Configuración global de la aplicación Angular.
 * - provideRouter: habilita las rutas definidas en app.routes.ts.
 * - provideHttpClient: habilita las llamadas HTTP a la API; el interceptor
 *   agrega automáticamente el token JWT a cada solicitud.
 */
export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes),
    provideHttpClient(withInterceptors([interceptorAuth]))
  ]
};
