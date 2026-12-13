import { Component, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import { ServicioAuth } from '../../core/servicio-auth';
import { EstadoLote, Lote, NOMBRES_ESTADO, ServicioLotes } from '../../core/servicio-lotes';
import { Proveedor, ServicioProveedores } from '../../core/servicio-proveedores';
import { ServicioTiposMaterial, TipoMaterial } from '../../core/servicio-tipos-material';

/** Datos del formulario; los números empiezan vacíos (null) hasta que se escriben. */
interface FormularioLote {
  proveedorId: number;
  tipoMaterialId: number;
  pesoKg: number | null;
  purezaMedida: number | null;
  contaminacionMedida: number | null;
  observaciones: string;
}

/**
 * Recepción y clasificación de lotes: ADM y REC registran, editan, clasifican,
 * desactivan y reactivan; ING y GES consultan.
 */
@Component({
  selector: 'app-lotes',
  imports: [FormsModule, DatePipe],
  template: `
    <section class="pagina">
      <header class="encabezado">
        <h1>Lotes</h1>
        <button type="button" (click)="cargar()">↻ Actualizar</button>
        @if (puedeRegistrar) {
          <button type="button" class="primario" (click)="nuevo()">+ Registrar lote</button>
        }
      </header>

      <div class="cuerpo">
        <label class="filtro">Filtrar por estado
          <select [ngModel]="filtroEstado" (ngModelChange)="cambiarFiltro($event)">
            <option [ngValue]="0">Todos</option>
            @for (e of estados; track e) {
              <option [ngValue]="e">{{ nombresEstado[e] }}</option>
            }
          </select>
        </label>

        @if (error()) {
          <p class="error">{{ error() }}</p>
        }
        @if (aviso()) {
          <p class="aviso">{{ aviso() }}</p>
        }

        @if (mostrarFormulario()) {
          <form class="tarjeta" (ngSubmit)="guardar()">
            <h2>{{ idEditando() === null ? 'Registrar lote' : 'Editar lote' }}</h2>

            <label>Proveedor
              <select name="proveedor" [(ngModel)]="formulario.proveedorId">
                <option [ngValue]="0">Seleccione...</option>
                @for (p of proveedores(); track p.id) {
                  <option [ngValue]="p.id">{{ p.nombre }}</option>
                }
              </select>
            </label>
            <label>Tipo de material
              <select name="tipo" [(ngModel)]="formulario.tipoMaterialId">
                <option [ngValue]="0">Seleccione...</option>
                @for (t of tipos(); track t.id) {
                  <option [ngValue]="t.id">{{ t.nombre }}</option>
                }
              </select>
            </label>
            <label>Peso (kg)
              <input name="peso" type="number" step="0.01" [(ngModel)]="formulario.pesoKg" />
            </label>
            <label>Pureza medida (%)
              <input name="pureza" type="number" step="0.01" [(ngModel)]="formulario.purezaMedida" />
            </label>
            <label>Contaminación medida (%)
              <input name="contaminacion" type="number" step="0.01"
                     [(ngModel)]="formulario.contaminacionMedida" />
            </label>
            <label>Observaciones
              <input name="observaciones" [(ngModel)]="formulario.observaciones" />
            </label>

            <div class="acciones">
              <button type="submit" class="primario">Guardar</button>
              <button type="button" (click)="cancelar()">Cancelar</button>
            </div>
          </form>
        }

        <div class="tarjeta">
          <table>
            <thead>
              <tr>
                <th>Código</th>
                <th>Fecha</th>
                <th>Proveedor</th>
                <th>Material</th>
                <th>Peso (kg)</th>
                <th>Pureza %</th>
                <th>Contam. %</th>
                <th>Estado</th>
                <th>Observaciones</th>
                @if (puedeRegistrar) {
                  <th>Acciones</th>
                }
              </tr>
            </thead>
            <tbody>
              @for (l of lotes(); track l.id) {
                <tr [class.inactivo]="!l.activo">
                  <td class="nombre">{{ l.codigo }}</td>
                  <td>{{ fechaUtc(l.fechaRecepcion) | date: 'dd/MM/yyyy HH:mm' }}</td>
                  <td>{{ l.proveedor?.nombre }}</td>
                  <td>{{ l.tipoMaterial?.nombre }}</td>
                  <td>{{ l.pesoKg }}</td>
                  <td>{{ l.purezaMedida }}</td>
                  <td>{{ l.contaminacionMedida }}</td>
                  <td>
                    <span class="etiqueta" [class.activo]="l.estado === 2" [class.alerta]="l.estado === 3">
                      {{ nombresEstado[l.estado] }}{{ l.activo ? '' : ' (inactivo)' }}
                    </span>
                  </td>
                  <td>{{ l.observaciones }}</td>
                  @if (puedeRegistrar) {
                    <td class="botones">
                      <!-- Solo se editan y clasifican los lotes activos que siguen en estado Recibido. -->
                      @if (l.activo && l.estado === 1) {
                        <button type="button" (click)="editar(l)">Editar</button>
                        <button type="button" (click)="clasificar(l)">Clasificar</button>
                      }
                      @if (l.activo) {
                        <button type="button" class="peligro" (click)="desactivar(l)">Desactivar</button>
                      } @else {
                        <button type="button" (click)="reactivar(l)">Reactivar</button>
                      }
                    </td>
                  }
                </tr>
              } @empty {
                <tr>
                  <td colspan="10">No hay lotes para mostrar.</td>
                </tr>
              }
            </tbody>
          </table>
          <div class="pie">{{ lotes().length }} lotes</div>
        </div>
      </div>
    </section>
  `,
  styles: `
    .tarjeta th, .tarjeta td { padding: 11px 10px; }
    .nombre { font-weight: 700; white-space: nowrap; }
    .botones { white-space: nowrap; }
    tr.inactivo td { color: #888; }
    .filtro { max-width: 260px; margin-bottom: 16px; }
  `,
})
export class Lotes {
  private readonly servicio = inject(ServicioLotes);
  private readonly servicioProveedores = inject(ServicioProveedores);
  private readonly servicioTipos = inject(ServicioTiposMaterial);
  private readonly auth = inject(ServicioAuth);

  // Catálogo fijo de estados.
  readonly nombresEstado = NOMBRES_ESTADO;
  readonly estados: EstadoLote[] = [1, 2, 3];

  // Solo ADM y REC registran, editan, clasifican, desactivan y reactivan.
  readonly puedeRegistrar = this.auth.tieneRol('ADM', 'REC');

  // Estado de la pantalla.
  readonly lotes = signal<Lote[]>([]);
  readonly proveedores = signal<Proveedor[]>([]);
  readonly tipos = signal<TipoMaterial[]>([]);
  readonly error = signal('');
  readonly aviso = signal('');
  readonly mostrarFormulario = signal(false);

  // Id del lote que se está editando (null = se está registrando uno nuevo).
  readonly idEditando = signal<number | null>(null);

  filtroEstado: EstadoLote | 0 = 0;
  formulario: FormularioLote = this.formularioVacio();

  constructor() {
    this.cargar();

    // Las listas del formulario solo las necesita quien registra
    // (además, api/proveedores responde 403 a ING y GES).
    if (this.puedeRegistrar) {
      this.cargarListas();
    }
  }

  /** Consulta los lotes aplicando el filtro de estado. */
  cargar(): void {
    this.servicio.listar(this.filtroEstado || undefined).subscribe({
      next: (lista) => this.lotes.set(lista),
      error: (e: HttpErrorResponse) => this.mostrarError(e),
    });
  }

  /** Cambia el filtro y vuelve a consultar. */
  cambiarFiltro(estado: EstadoLote | 0): void {
    this.filtroEstado = estado;
    this.cargar();
  }

  /** Abre el formulario para registrar un lote nuevo. */
  nuevo(): void {
    this.formulario = this.formularioVacio();
    this.idEditando.set(null);
    this.error.set('');
    this.aviso.set('');
    this.mostrarFormulario.set(true);
  }

  /** Abre el formulario con los datos del lote para modificarlos. */
  editar(lote: Lote): void {
    this.formulario = {
      proveedorId: lote.proveedorId,
      tipoMaterialId: lote.tipoMaterialId,
      pesoKg: lote.pesoKg,
      purezaMedida: lote.purezaMedida,
      contaminacionMedida: lote.contaminacionMedida,
      observaciones: lote.observaciones ?? '',
    };
    this.idEditando.set(lote.id);
    this.error.set('');
    this.aviso.set('');
    this.mostrarFormulario.set(true);
  }

  /** Cierra el formulario sin guardar. */
  cancelar(): void {
    this.mostrarFormulario.set(false);
    this.idEditando.set(null);
    this.error.set('');
  }

  /** Guarda el formulario: registra o edita según corresponda. */
  guardar(): void {
    const f = this.formulario;

    // Todos los datos son obligatorios, salvo las observaciones.
    if (!f.proveedorId || !f.tipoMaterialId || f.pesoKg === null ||
        f.purezaMedida === null || f.contaminacionMedida === null) {
      this.error.set('Completa proveedor, tipo de material, peso, pureza y contaminación.');
      return;
    }

    const datos = {
      proveedorId: f.proveedorId,
      tipoMaterialId: f.tipoMaterialId,
      pesoKg: f.pesoKg,
      purezaMedida: f.purezaMedida,
      contaminacionMedida: f.contaminacionMedida,
      observaciones: f.observaciones.trim() || null,
    };

    const id = this.idEditando();

    if (id === null) {
      this.servicio.registrar(datos).subscribe({
        next: (lote) => {
          this.cancelar();
          this.aviso.set(`Lote ${lote.codigo} registrado.`);
          this.cargar();
        },
        error: (e: HttpErrorResponse) => this.mostrarError(e),
      });
      return;
    }

    this.servicio.editar(id, datos).subscribe({
      next: (lote) => {
        this.cancelar();
        this.aviso.set(`Lote ${lote.codigo} actualizado.`);
        this.cargar();
      },
      error: (e: HttpErrorResponse) => this.mostrarError(e),
    });
  }

  /** Pide a la API que acepte o rechace el lote. */
  clasificar(lote: Lote): void {
    this.error.set('');
    this.aviso.set('');

    this.servicio.clasificar(lote.id).subscribe({
      next: (resultado) => {
        this.aviso.set(`Lote ${resultado.codigo}: ${this.nombresEstado[resultado.estado]}.`);
        this.cargar();
      },
      error: (e: HttpErrorResponse) => this.mostrarError(e),
    });
  }

  /** Desactiva el lote (baja lógica), previa confirmación. */
  desactivar(lote: Lote): void {
    if (!confirm(`¿Desactivar el lote "${lote.codigo}"?`)) {
      return;
    }

    this.error.set('');
    this.aviso.set('');

    this.servicio.desactivar(lote.id).subscribe({
      next: () => {
        this.aviso.set(`Lote ${lote.codigo} desactivado.`);
        this.cargar();
      },
      error: (e: HttpErrorResponse) => this.mostrarError(e),
    });
  }

  /** Reactiva un lote desactivado. */
  reactivar(lote: Lote): void {
    this.error.set('');
    this.aviso.set('');

    this.servicio.reactivar(lote.id).subscribe({
      next: () => {
        this.aviso.set(`Lote ${lote.codigo} reactivado.`);
        this.cargar();
      },
      error: (e: HttpErrorResponse) => this.mostrarError(e),
    });
  }

  /** La API guarda la fecha en UTC; se marca con "Z" para mostrarla en hora local. */
  fechaUtc(fecha: string): string {
    return fecha.endsWith('Z') ? fecha : `${fecha}Z`;
  }

  /** Carga proveedores y tipos de material activos para el formulario. */
  private cargarListas(): void {
    this.servicioProveedores.listar().subscribe({
      next: (lista) => this.proveedores.set(lista.filter((p) => p.activo)),
      error: (e: HttpErrorResponse) => this.mostrarError(e),
    });

    this.servicioTipos.listar().subscribe({
      next: (lista) => this.tipos.set(lista.filter((t) => t.activo)),
      error: (e: HttpErrorResponse) => this.mostrarError(e),
    });
  }

  /** Traduce el error de la API a un mensaje en pantalla. */
  private mostrarError(e: HttpErrorResponse): void {
    if (e.status === 403) {
      this.error.set('No tienes permiso para esta operación.');
    } else if (typeof e.error === 'string') {
      // La API envía el texto del problema en los 400 y 409.
      this.error.set(e.error);
    } else {
      this.error.set('No se pudo completar la operación.');
    }
  }

  /** Valores iniciales del formulario. */
  private formularioVacio(): FormularioLote {
    return {
      proveedorId: 0,
      tipoMaterialId: 0,
      pesoKg: null,
      purezaMedida: null,
      contaminacionMedida: null,
      observaciones: '',
    };
  }
}