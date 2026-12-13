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
    <section class="pagina">
      <header class="encabezado">
        <h1>Inicio</h1>
      </header>

      <div class="cuerpo">
        <div class="tarjeta bienvenida">
          <h2>Bienvenido, {{ auth.sesion()?.nombre }}</h2>
          <p><span class="etiqueta activo">{{ nombreRol() }}</span></p>
          <p>{{ descripcionRol() }}</p>
          <p class="ayuda">Usa el menú de la izquierda para acceder a los módulos disponibles para tu rol.</p>
        </div>
      </div>
    </section>
  `,
  styles: `
    .bienvenida { padding: 32px; }
    h2 { margin-top: 0; font-size: 1.8rem; }
    .ayuda { margin-bottom: 0; color: #56665b; }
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