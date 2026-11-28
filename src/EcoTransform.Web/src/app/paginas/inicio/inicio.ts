import { Component, inject } from '@angular/core';
import { ServicioAuth } from '../../core/servicio-auth';
import { RolUsuario } from '../../core/modelos';

/**
 * Pantalla de inicio: saluda al usuario con sesión iniciada y le indica
 * su rol y lo que puede hacer en el sistema.
 */
@Component({
  selector: 'app-inicio',
  template: `
    <section class="inicio">
      <h1>Bienvenido, {{ auth.sesion()?.nombre }}</h1>
      <p class="rol">Rol: <strong>{{ nombreRol() }}</strong></p>
      <p>{{ descripcionRol() }}</p>
      <p class="ayuda">Usa el menú superior para acceder a los módulos disponibles para tu rol.</p>
    </section>
  `,
  styles: `
    .inicio {
      max-width: 640px;
      margin: 40px auto;
      padding: 28px;
      background: #ffffff;
      border-radius: 12px;
      box-shadow: 0 2px 12px rgba(0, 0, 0, 0.1);
    }
    h1 { color: #2e7d32; margin-top: 0; }
    .rol { font-size: 1.05rem; }
    .ayuda { color: #666; margin-top: 24px; }
  `,
})
export class Inicio {
  /** Servicio de autenticación (público para usarlo en la plantilla). */
  protected readonly auth = inject(ServicioAuth);

  /** Nombres legibles de cada rol. */
  private readonly nombres: Record<RolUsuario, string> = {
    ADM: 'Administrador',
    REC: 'Encargado de recepción',
    ING: 'Analista de procesos',
    GES: 'Gestor ambiental / calidad',
    CLI: 'Cliente / aliado',
  };

  /** Descripción breve de las responsabilidades de cada rol. */
  private readonly descripciones: Record<RolUsuario, string> = {
    ADM: 'Administras usuarios, permisos y la configuración general del sistema.',
    REC: 'Registras proveedores y lotes, y clasificas el material que llega.',
    ING: 'Mantienes los productos, recetas y parámetros de proceso.',
    GES: 'Revisas los criterios de calidad y validas los resultados.',
    CLI: 'Consultas las fichas y resultados aprobados.',
  };

  /** Nombre legible del rol del usuario actual. */
  protected nombreRol(): string {
    const rol = this.auth.sesion()?.rol;
    return rol ? this.nombres[rol] : '';
  }

  /** Descripción del rol del usuario actual. */
  protected descripcionRol(): string {
    const rol = this.auth.sesion()?.rol;
    return rol ? this.descripciones[rol] : '';
  }
}