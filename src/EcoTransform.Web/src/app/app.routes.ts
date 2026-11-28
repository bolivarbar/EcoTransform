import { Routes } from '@angular/router';
import { Login } from './paginas/login/login';
import { Inicio } from './paginas/inicio/inicio';
import { Proveedores } from './paginas/proveedores/proveedores';
import { guardAuth } from './core/guard-auth';

/**
 * Rutas de la aplicación.
 * - guardAuth() sin parámetros: basta con tener sesión iniciada.
 * - guardAuth('ADM', 'REC'): además exige alguno de esos roles.
 * Las pantallas de tipos de material, lotes, productos y usuarios
 * se agregarán aquí a medida que se creen.
 */
export const routes: Routes = [
  // Pantalla pública de inicio de sesión.
  { path: 'login', component: Login },

  // Pantalla de bienvenida: cualquier usuario con sesión.
  { path: 'inicio', component: Inicio, canActivate: [guardAuth()] },

  // Proveedores: solo ADM y REC (mismos permisos que la API).
  { path: 'proveedores', component: Proveedores, canActivate: [guardAuth('ADM', 'REC')] },

  // La raíz y cualquier ruta desconocida llevan a inicio (el guard
  // redirige a /login si no hay sesión).
  { path: '', pathMatch: 'full', redirectTo: 'inicio' },
  { path: '**', redirectTo: 'inicio' },
];
