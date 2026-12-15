import { Routes } from '@angular/router';
import { Login } from './paginas/login/login';
import { Inicio } from './paginas/inicio/inicio';
import { Proveedores } from './paginas/proveedores/proveedores';
import { TiposMaterial } from './paginas/tipos-material/tipos-material';
import { Productos } from './paginas/productos/productos';
import { Lotes } from './paginas/lotes/lotes';
import { Usuarios } from './paginas/usuarios/usuarios';
import { guardAuth } from './core/guard-auth';
import { Perfil } from './paginas/perfil/perfil';

/**
 * Rutas de la aplicación.
 * - guardAuth() sin parámetros: basta con tener sesión iniciada.
 * - guardAuth('ADM', 'REC'): además exige alguno de esos roles.
 */
export const routes: Routes = [
  // Pantalla pública de inicio de sesión.
  { path: 'login', component: Login },

  // Pantalla de bienvenida: cualquier usuario con sesión.
  { path: 'inicio', component: Inicio, canActivate: [guardAuth()] },

  // Proveedores: solo ADM y REC (mismos permisos que la API).
  { path: 'proveedores', component: Proveedores, canActivate: [guardAuth('ADM', 'REC')] },

  // Tipos de material: lectura para cualquier usuario con sesión; los botones
  // de crear, editar y desactivar se muestran solo a ADM, ING y GES.
  { path: 'tipos-material', component: TiposMaterial, canActivate: [guardAuth()] },

  // Productos: lectura para cualquier usuario con sesión; los botones
  // de crear, editar y desactivar se muestran solo a ADM e ING.
  { path: 'productos', component: Productos, canActivate: [guardAuth()] },

  // Lotes: consultan ADM, REC, ING y GES; los botones de registrar
  // y clasificar se muestran solo a ADM y REC.
  { path: 'lotes', component: Lotes, canActivate: [guardAuth('ADM', 'REC', 'ING', 'GES')] },

  // Perfil propio: cualquier usuario con sesión.
  { path: 'perfil', component: Perfil, canActivate: [guardAuth()] },

  // Usuarios: solo ADM.
  { path: 'usuarios', component: Usuarios, canActivate: [guardAuth('ADM')] },

  // La raíz y cualquier ruta desconocida llevan a inicio (el guard
  // redirige a /login si no hay sesión).
  { path: '', pathMatch: 'full', redirectTo: 'inicio' },
  { path: '**', redirectTo: 'inicio' },
];
