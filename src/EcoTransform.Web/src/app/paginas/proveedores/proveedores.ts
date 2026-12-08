import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { Proveedor, ProveedorEditable, ServicioProveedores } from '../../core/servicio-proveedores';

/**
 * Pantalla de proveedores (CRUD). Solo ADM y REC pueden entrar;
 * la ruta se protege con guardAuth('ADM', 'REC').
 * Permite listar, registrar, editar y desactivar (baja lógica).
 */
@Component({
  selector: 'app-proveedores',
  imports: [FormsModule],
  template: `
    <section class="pantalla">
      <div class="encabezado">
        <h1>Proveedores</h1>
        <button type="button" class="primario" (click)="nuevo()">Nuevo proveedor</button>
      </div>

      <!-- Mensajes de resultado o de error -->
      @if (mensaje()) {
        <p class="aviso ok">{{ mensaje() }}</p>
      }
      @if (error()) {
        <p class="aviso mal">{{ error() }}</p>
      }

      <!-- Formulario de alta y edición -->
      @if (mostrarFormulario()) {
        <form class="formulario" #f="ngForm" (ngSubmit)="guardar(f.invalid)">
          <h2>{{ editandoId() === null ? 'Nuevo proveedor' : 'Editar proveedor' }}</h2>

          <label>Nombre o razón social
            <input name="nombre" [(ngModel)]="formulario.nombre" required maxlength="150" />
          </label>
          <label>Identificación (cédula o RUC)
            <input name="identificacion" [(ngModel)]="formulario.identificacion" required maxlength="20" />
          </label>
          <label>Teléfono
            <input name="telefono" [(ngModel)]="formulario.telefono" maxlength="20" />
          </label>
          <label>Correo
            <input name="correo" type="email" email #correo="ngModel"
              [(ngModel)]="formulario.correo" maxlength="150" />
            @if (correo.invalid) {
              <small class="error-campo">El correo no es válido.</small>
            }
          </label>
          <label>Dirección
            <input name="direccion" [(ngModel)]="formulario.direccion" maxlength="250" />
          </label>
          <label class="casilla">
            <input name="activo" type="checkbox" [(ngModel)]="formulario.activo" />
            Activo
          </label>

          <div class="botones">
            <button type="submit" class="primario">Guardar</button>
            <button type="button" (click)="cancelar()">Cancelar</button>
          </div>
        </form>
      }

      <!-- Listado -->
      @if (cargando()) {
        <p>Cargando proveedores...</p>
      } @else {
        <table>
          <thead>
            <tr>
              <th>Nombre</th>
              <th>Identificación</th>
              <th>Teléfono</th>
              <th>Correo</th>
              <th>Estado</th>
              <th>Acciones</th>
            </tr>
          </thead>
          <tbody>
            @for (p of proveedores(); track p.id) {
              <tr [class.inactivo]="!p.activo">
                <td>{{ p.nombre }}</td>
                <td>{{ p.identificacion }}</td>
                <td>{{ p.telefono }}</td>
                <td>{{ p.correo }}</td>
                <td>{{ p.activo ? 'Activo' : 'Inactivo' }}</td>
                <td class="acciones">
                  <button type="button" (click)="editar(p)">Editar</button>
                  @if (p.activo) {
                    <button type="button" class="peligro" (click)="desactivar(p)">Desactivar</button>
                  }
                </td>
              </tr>
            } @empty {
              <tr><td colspan="6">No hay proveedores registrados.</td></tr>
            }
          </tbody>
        </table>
      }
    </section>
  `,
  styles: `
    .pantalla { max-width: 1000px; margin: 0 auto; }
    .encabezado { display: flex; justify-content: space-between; align-items: center; }
    h1 { color: #2e7d32; }
    .aviso { padding: 10px 14px; border-radius: 6px; }
    .ok { background: #e8f5e9; color: #1b5e20; }
    .mal { background: #ffebee; color: #b71c1c; }
    .formulario { display: grid; gap: 12px; background: #fff; padding: 20px;
      border-radius: 10px; box-shadow: 0 2px 10px rgba(0, 0, 0, 0.1); margin-bottom: 20px; }
    .formulario label { display: grid; gap: 4px; font-size: 0.9rem; }
    .formulario input:not([type='checkbox']) { padding: 8px; border: 1px solid #bbb; border-radius: 6px; }
    .error-campo { color: #b71c1c; }
    .casilla { display: flex !important; align-items: center; gap: 8px; }
    .botones { display: flex; gap: 10px; }
    table { width: 100%; border-collapse: collapse; background: #fff; }
    th, td { padding: 10px; text-align: left; border-bottom: 1px solid #e0e0e0; }
    th { background: #f1f8e9; }
    tr.inactivo td { color: #888; }
    .acciones { display: flex; gap: 8px; }
    button { padding: 6px 12px; border: 1px solid #888; border-radius: 6px;
      background: #fff; cursor: pointer; }
    .primario { background: #2e7d32; border-color: #2e7d32; color: #fff; }
    .peligro { border-color: #c62828; color: #c62828; }
  `,
})
export class Proveedores implements OnInit {
  private readonly servicio = inject(ServicioProveedores);

  /** Lista de proveedores mostrada en la tabla. */
  protected readonly proveedores = signal<Proveedor[]>([]);
  protected readonly cargando = signal(false);
  protected readonly mensaje = signal('');
  protected readonly error = signal('');

  /** Controla si se muestra el formulario y qué proveedor se edita (null = alta). */
  protected readonly mostrarFormulario = signal(false);
  protected readonly editandoId = signal<number | null>(null);

  /** Datos del formulario (se enlazan con ngModel). */
  protected formulario: ProveedorEditable = this.formularioVacio();

  /** Al abrir la pantalla se carga el listado. */
  ngOnInit(): void {
    this.cargar();
  }

  /** Pide la lista de proveedores a la API. */
  protected cargar(): void {
    this.cargando.set(true);
    this.servicio.listar().subscribe({
      next: lista => {
        this.proveedores.set(lista);
        this.cargando.set(false);
      },
      error: e => {
        this.cargando.set(false);
        this.mostrarError(e);
      },
    });
  }

  /** Abre el formulario vacío para registrar un proveedor nuevo. */
  protected nuevo(): void {
    this.limpiarAvisos();
    this.formulario = this.formularioVacio();
    this.editandoId.set(null);
    this.mostrarFormulario.set(true);
  }

  /** Abre el formulario con los datos del proveedor elegido. */
  protected editar(p: Proveedor): void {
    this.limpiarAvisos();
    this.formulario = {
      nombre: p.nombre,
      identificacion: p.identificacion,
      telefono: p.telefono,
      correo: p.correo,
      direccion: p.direccion,
      activo: p.activo,
    };
    this.editandoId.set(p.id);
    this.mostrarFormulario.set(true);
  }

  /** Cierra el formulario sin guardar. */
  protected cancelar(): void {
    this.mostrarFormulario.set(false);
  }

  /** Crea o actualiza el proveedor según el modo del formulario. */
  protected guardar(invalido: boolean | null): void {
    this.limpiarAvisos();

    // No se envía nada si algún campo no cumple las validaciones.
    if (invalido) {
      this.error.set('Revisa los campos del formulario.');
      return;
    }

    const id = this.editandoId();

    // Los campos opcionales vacíos se envían como null.
    const datos: ProveedorEditable = {
      ...this.formulario,
      telefono: this.formulario.telefono || null,
      correo: this.formulario.correo || null,
      direccion: this.formulario.direccion || null,
    };

    const peticion: Observable<unknown> = id === null
      ? this.servicio.crear(datos)
      : this.servicio.actualizar(id, datos);

    peticion.subscribe({
      next: () => {
        this.mensaje.set(id === null ? 'Proveedor registrado.' : 'Proveedor actualizado.');
        this.mostrarFormulario.set(false);
        this.cargar();
      },
      error: e => this.mostrarError(e),
    });
  }

  /** Da de baja (lógica) al proveedor tras confirmar. */
  protected desactivar(p: Proveedor): void {
    if (!confirm(`¿Desactivar al proveedor "${p.nombre}"?`)) {
      return;
    }
    this.limpiarAvisos();
    this.servicio.desactivar(p.id).subscribe({
      next: () => {
        this.mensaje.set('Proveedor desactivado.');
        this.cargar();
      },
      error: e => this.mostrarError(e),
    });
  }

  /** Traduce el error HTTP a un mensaje comprensible. */
  private mostrarError(e: HttpErrorResponse): void {
    if (e.status === 400 && e.error?.errors) {
      // La API devuelve los mensajes de validación agrupados por campo.
      this.error.set(Object.values(e.error.errors as Record<string, string[]>).flat().join(' '));
    } else if (e.status === 403) {
      this.error.set('No tienes permiso para realizar esta acción.');
    } else if (e.status === 409) {
      // La API devuelve el motivo como texto (identificación repetida).
      this.error.set(typeof e.error === 'string' ? e.error : 'Conflicto con un registro existente.');
    } else if (e.status === 0) {
      this.error.set('No se pudo conectar con la API. Verifica que esté en ejecución.');
    } else if (e.status !== 401) {
      // El 401 (sesión vencida) se maneja de forma global más adelante.
      this.error.set('Ocurrió un error inesperado. Intenta de nuevo.');
    }
  }

  private limpiarAvisos(): void {
    this.mensaje.set('');
    this.error.set('');
  }

  private formularioVacio(): ProveedorEditable {
    return { nombre: '', identificacion: '', telefono: null, correo: null, direccion: null, activo: true };
  }
}