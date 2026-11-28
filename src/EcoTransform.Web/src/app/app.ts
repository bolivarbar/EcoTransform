import { Component, computed, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { ServicioAuth } from './core/servicio-auth';
import { RolUsuario } from './core/modelos';

/** Opción del menú de navegación con los roles que pueden verla. */
interface OpcionMenu {
  /** Texto que se muestra en la barra. */
  texto: string;
  /** Ruta a la que navega. */
  ruta: string;
  /** Roles autorizados; si está vacío, cualquier usuario con sesión la ve. */
  roles: RolUsuario[];
}

/**
 * Componente raíz: muestra la barra de navegación (solo con sesión iniciada),
 * filtra las opciones según el rol del usuario y aloja las pantallas
 * mediante <router-outlet>.
 */
@Component({
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  selector: 'app-root',
  styleUrl: './app.css',
  templateUrl: './app.html',
})
export class App {
  /** Servicio de autenticación (público para usarlo en la plantilla). */
  protected readonly auth = inject(ServicioAuth);
  private readonly router = inject(Router);

  /** Todas las opciones del menú; los roles replican los permisos de la API. */
  private readonly opciones: OpcionMenu[] = [
    { texto: 'Inicio', ruta: '/inicio', roles: [] },
    { texto: 'Proveedores', ruta: '/proveedores', roles: ['ADM', 'REC'] },
    { texto: 'Tipos de material', ruta: '/tipos-material', roles: [] },
    { texto: 'Lotes', ruta: '/lotes', roles: ['ADM', 'REC', 'ING', 'GES'] },
    { texto: 'Productos', ruta: '/productos', roles: [] },
    { texto: 'Usuarios', ruta: '/usuarios', roles: ['ADM'] },
  ];

  /** Opciones visibles para el usuario actual (se recalcula al cambiar la sesión). */
  protected readonly menu = computed(() => {
    const sesion = this.auth.sesion();
    if (!sesion) {
      return [];
    }
    return this.opciones.filter(
      o => o.roles.length === 0 || o.roles.includes(sesion.rol)
    );
  });

  /** Cierra la sesión y vuelve a la pantalla de login. */
  protected salir(): void {
    this.auth.cerrarSesion();
    this.router.navigateByUrl('/login');
  }
}
