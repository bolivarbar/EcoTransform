import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { ServicioAuth } from '../../core/servicio-auth';
import {
  NOMBRES_RUTA,
  RutaMaterial,
  ServicioTiposMaterial,
  TipoMaterial,
  TipoMaterialEditable,
} from '../../core/servicio-tipos-material';

/**
 * Pantalla de tipos de material (catálogo con criterios de pureza y contaminación).
 * - Cualquier usuario con sesión puede ver el listado y filtrarlo por ruta.
 * - Solo ADM, ING y GES ven los botones de crear, editar y desactivar
 *   (mismos permisos que la API).
 */
@Component({
  selector: 'app-tipos-material',
  imports: [FormsModule],
  template: `
    <section class="pagina">
      <header class="encabezado">
        <h1>Tipos de material</h1>
        <button type="button" (click)="cargar()">↻ Actualizar</button>
        @if (puedeEditar) {
          <button type="button" class="primario" (click)="nuevo()">+ Nuevo tipo de material</button>
        }
      </header>

      <div class="cuerpo">
        <!-- Filtro por ruta de transformación -->
        <label class="filtro">Filtrar por ruta
          <select [ngModel]="filtroRuta()" (ngModelChange)="cambiarFiltro($event)">
            <option [ngValue]="null">Todas</option>
            <option [ngValue]="1">Plástico</option>
            <option [ngValue]="2">Caucho</option>
            <option [ngValue]="3">Orgánico</option>
          </select>
        </label>

        <!-- Mensajes de resultado o de error -->
        @if (mensaje()) {
          <p class="aviso">{{ mensaje() }}</p>
        }
        @if (error()) {
          <p class="error">{{ error() }}</p>
        }

        <!-- Formulario de alta y edición (solo roles con permiso) -->
        @if (mostrarFormulario()) {
          <form class="tarjeta" (ngSubmit)="guardar()">
            <h2>{{ editandoId() === null ? 'Nuevo tipo de material' : 'Editar tipo de material' }}</h2>

            <label>Nombre
              <input name="nombre" [(ngModel)]="formulario.nombre" required />
            </label>
            <label>Ruta de transformación
              <select name="ruta" [(ngModel)]="formulario.ruta">
                <option [ngValue]="1">Plástico</option>
                <option [ngValue]="2">Caucho</option>
                <option [ngValue]="3">Orgánico</option>
              </select>
            </label>
            <label>Descripción
              <input name="descripcion" [(ngModel)]="formulario.descripcion" />
            </label>
            <label>Pureza mínima (%)
              <input name="purezaMinima" type="number" min="0" max="100" step="0.01"
                [(ngModel)]="formulario.purezaMinima" required />
            </label>
            <label>Contaminación máxima (%)
              <input name="contaminacionMaxima" type="number" min="0" max="100" step="0.01"
                [(ngModel)]="formulario.contaminacionMaxima" required />
            </label>
            <label class="casilla">
              <input name="activo" type="checkbox" [(ngModel)]="formulario.activo" />
              Activo
            </label>

            <div class="acciones">
              <button type="submit" class="primario">Guardar</button>
              <button type="button" (click)="cancelar()">Cancelar</button>
            </div>
          </form>
        }

        <!-- Listado -->
        @if (cargando()) {
          <p>Cargando tipos de material...</p>
        } @else {
          <div class="tarjeta">
            <table>
              <thead>
                <tr>
                  <th>Nombre</th>
                  <th>Ruta</th>
                  <th>Pureza mínima</th>
                  <th>Contaminación máx.</th>
                  <th>Estado</th>
                  @if (puedeEditar) {
                    <th>Acciones</th>
                  }
                </tr>
              </thead>
              <tbody>
                @for (t of tipos(); track t.id) {
                  <tr [class.inactivo]="!t.activo">
                    <td class="nombre">{{ t.nombre }}</td>
                    <td><span class="etiqueta">{{ nombreRuta(t.ruta) }}</span></td>
                    <td>{{ t.purezaMinima }} %</td>
                    <td>{{ t.contaminacionMaxima }} %</td>
                    <td>
                      <span class="etiqueta" [class.activo]="t.activo">
                        {{ t.activo ? '● Activo' : 'Inactivo' }}
                      </span>
                    </td>
                    @if (puedeEditar) {
                      <td class="botones">
                        <button type="button" (click)="editar(t)">Editar</button>
                        @if (t.activo) {
                          <button type="button" class="peligro" (click)="desactivar(t)">Desactivar</button>
                        }
                      </td>
                    }
                  </tr>
                } @empty {
                  <tr><td colspan="6">No hay tipos de material para mostrar.</td></tr>
                }
              </tbody>
            </table>
            <div class="pie">{{ tipos().length }} tipos de material</div>
          </div>
        }
      </div>
    </section>
  `,
  styles: `
    .nombre { font-weight: 700; }
    .botones { white-space: nowrap; }
    tr.inactivo td { color: #888; }
    .filtro { max-width: 260px; margin-bottom: 16px; }
    .casilla { flex-direction: row; align-items: center; }
    .casilla input { width: auto; }
  `,
})
export class TiposMaterial implements OnInit {
  private readonly servicio = inject(ServicioTiposMaterial);
  private readonly auth = inject(ServicioAuth);

  /** Solo ADM, ING y GES pueden modificar el catálogo. */
  protected readonly puedeEditar = this.auth.tieneRol('ADM', 'ING', 'GES');

  /** Lista mostrada en la tabla y filtro de ruta activo (null = todas). */
  protected readonly tipos = signal<TipoMaterial[]>([]);
  protected readonly filtroRuta = signal<RutaMaterial | null>(null);
  protected readonly cargando = signal(false);
  protected readonly mensaje = signal('');
  protected readonly error = signal('');

  /** Controla si se muestra el formulario y qué tipo se edita (null = alta). */
  protected readonly mostrarFormulario = signal(false);
  protected readonly editandoId = signal<number | null>(null);

  /** Datos del formulario (se enlazan con ngModel). */
  protected formulario: TipoMaterialEditable = this.formularioVacio();

  /** Al abrir la pantalla se carga el listado. */
  ngOnInit(): void {
    this.cargar();
  }

  /** Nombre legible de una ruta (1, 2 o 3). */
  protected nombreRuta(ruta: RutaMaterial): string {
    return NOMBRES_RUTA[ruta] ?? String(ruta);
  }

  /** Cambia el filtro de ruta y vuelve a pedir el listado. */
  protected cambiarFiltro(ruta: RutaMaterial | null): void {
    this.filtroRuta.set(ruta);
    this.cargar();
  }

  /** Pide la lista a la API (con el filtro de ruta si hay uno elegido). */
  protected cargar(): void {
    this.cargando.set(true);
    this.servicio.listar(this.filtroRuta() ?? undefined).subscribe({
      next: lista => {
        this.tipos.set(lista);
        this.cargando.set(false);
      },
      error: e => {
        this.cargando.set(false);
        this.mostrarError(e);
      },
    });
  }

  /** Abre el formulario vacío para registrar un tipo nuevo. */
  protected nuevo(): void {
    this.limpiarAvisos();
    this.formulario = this.formularioVacio();
    this.editandoId.set(null);
    this.mostrarFormulario.set(true);
  }

  /** Abre el formulario con los datos del tipo elegido. */
  protected editar(t: TipoMaterial): void {
    this.limpiarAvisos();
    this.formulario = {
      nombre: t.nombre,
      ruta: t.ruta,
      descripcion: t.descripcion,
      purezaMinima: t.purezaMinima,
      contaminacionMaxima: t.contaminacionMaxima,
      activo: t.activo,
    };
    this.editandoId.set(t.id);
    this.mostrarFormulario.set(true);
  }

  /** Cierra el formulario sin guardar. */
  protected cancelar(): void {
    this.mostrarFormulario.set(false);
  }

  /** Crea o actualiza el tipo según el modo del formulario. */
  protected guardar(): void {
    this.limpiarAvisos();
    const id = this.editandoId();

    // La descripción vacía se envía como null.
    const datos: TipoMaterialEditable = {
      ...this.formulario,
      descripcion: this.formulario.descripcion || null,
    };

    const peticion: Observable<unknown> = id === null
      ? this.servicio.crear(datos)
      : this.servicio.actualizar(id, datos);

    peticion.subscribe({
      next: () => {
        this.mensaje.set(id === null ? 'Tipo de material registrado.' : 'Tipo de material actualizado.');
        this.mostrarFormulario.set(false);
        this.cargar();
      },
      error: e => this.mostrarError(e),
    });
  }

  /** Da de baja (lógica) al tipo tras confirmar. */
  protected desactivar(t: TipoMaterial): void {
    if (!confirm(`¿Desactivar el tipo de material "${t.nombre}"?`)) {
      return;
    }
    this.limpiarAvisos();
    this.servicio.desactivar(t.id).subscribe({
      next: () => {
        this.mensaje.set('Tipo de material desactivado.');
        this.cargar();
      },
      error: e => this.mostrarError(e),
    });
  }

  /** Traduce el error HTTP a un mensaje comprensible. */
  private mostrarError(e: HttpErrorResponse): void {
    if (e.status === 403) {
      this.error.set('No tienes permiso para realizar esta acción.');
    } else if (e.status === 409 || e.status === 400) {
      // La API devuelve el motivo como texto (nombre repetido o porcentajes fuera de rango).
      this.error.set(typeof e.error === 'string' ? e.error : 'Los datos enviados no son válidos.');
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

  private formularioVacio(): TipoMaterialEditable {
    return { nombre: '', ruta: 1, descripcion: null, purezaMinima: 0, contaminacionMaxima: 0, activo: true };
  }
}