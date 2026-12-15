import { Component, computed, effect, inject, signal } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { ServicioAuth } from './core/servicio-auth';
import { RolUsuario } from './core/modelos';

/** Opción del menú de navegación con los roles que pueden verla. */
interface OpcionMenu {
  /** Texto que se muestra en el menú. */
  texto: string;
  /** Ruta a la que navega. */
  ruta: string;
  /** Roles autorizados; si está vacío, cualquier usuario con sesión la ve. */
  roles: RolUsuario[];
}

/** Grupo de opciones que se muestra como submenú. */
interface SeccionMenu {
  /** Título del submenú. */
  titulo: string;
  /** Opciones que contiene. */
  opciones: OpcionMenu[];
}

/**
 * Componente raíz: muestra el menú lateral (solo con sesión iniciada),
 * filtra las opciones según el rol del usuario y aloja las pantallas
 * mediante <router-outlet>. El acceso al perfil y el cierre de sesión
 * están en el menú desplegable de la esquina superior derecha.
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

  constructor() {
    // Si hay sesión (por ejemplo, al recargar la página), se pide la foto de perfil.
    effect(() => {
      if (this.auth.autenticado()) {
        this.auth.cargarFoto();
      }
    });
  }

  /** Menú completo por secciones; los roles replican los permisos de la API. */
  private readonly todas: SeccionMenu[] = [
    {
      titulo: 'Abastecimiento',
      opciones: [
        { texto: 'Proveedores', ruta: '/proveedores', roles: ['ADM', 'REC'] },
        { texto: 'Tipos de material', ruta: '/tipos-material', roles: [] },
        { texto: 'Lotes', ruta: '/lotes', roles: ['ADM', 'REC', 'ING', 'GES'] },
      ],
    },
    {
      titulo: 'Producción',
      opciones: [{ texto: 'Productos', ruta: '/productos', roles: [] }],
    },
    {
      titulo: 'Administración',
      opciones: [{ texto: 'Usuarios', ruta: '/usuarios', roles: ['ADM'] }],
    },
  ];

  /** Secciones visibles para el usuario actual (se recalcula al cambiar la sesión). */
  protected readonly secciones = computed(() => {
    const sesion = this.auth.sesion();
    if (!sesion) {
      return [];
    }
    return this.todas
      .map(seccion => ({
        titulo: seccion.titulo,
        opciones: seccion.opciones.filter(
          o => o.roles.length === 0 || o.roles.includes(sesion.rol)
        ),
      }))
      .filter(seccion => seccion.opciones.length > 0);
  });

  /** Indica si el menú desplegable del perfil (esquina superior derecha) está abierto. */
  protected readonly menuPerfilAbierto = signal(false);

  /** Abre o cierra el menú desplegable del perfil. */
  protected alternarMenuPerfil(): void {
    this.menuPerfilAbierto.update(abierto => !abierto);
  }

  /** Cierra el menú desplegable del perfil. */
  protected cerrarMenuPerfil(): void {
    this.menuPerfilAbierto.set(false);
  }

  /** Indica si se muestra la advertencia antes de cerrar sesión. */
  protected readonly confirmandoSalida = signal(false);

  /** Abre la advertencia de cierre de sesión. */
  protected pedirSalida(): void {
    this.menuPerfilAbierto.set(false);
    this.confirmandoSalida.set(true);
  }

  /** Cierra la advertencia y mantiene la sesión. */
  protected cancelarSalida(): void {
    this.confirmandoSalida.set(false);
  }

  /** Confirma la salida: cierra la sesión y vuelve a la pantalla de login. */
  protected salir(): void {
    this.confirmandoSalida.set(false);
    this.menuPerfilAbierto.set(false);
    this.auth.cerrarSesion();
    this.router.navigateByUrl('/login');
  }
}
