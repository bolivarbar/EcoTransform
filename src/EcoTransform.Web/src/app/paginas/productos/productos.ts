import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { ServicioAuth } from '../../core/servicio-auth';
import { Producto, ProductoEditable, ServicioProductos } from '../../core/servicio-productos';
import { NOMBRES_RUTA, RutaMaterial } from '../../core/servicio-tipos-material';

/** Pantalla del catálogo de productos: todos consultan; solo ADM e ING modifican. */
@Component({
  selector: 'app-productos',
  imports: [FormsModule],
  template: `
    <section class="pagina">
      <header class="encabezado">
        <h1>Productos</h1>
        <button type="button" (click)="cargar()">↻ Actualizar</button>
        @if (puedeEditar) {
          <button type="button" class="primario" (click)="nuevo()">+ Nuevo producto</button>
        }
      </header>

      <div class="cuerpo">
        <label class="filtro">Filtrar por ruta
          <select [ngModel]="filtroRuta" (ngModelChange)="cambiarFiltro($event)">
            <option [ngValue]="0">Todas</option>
            @for (r of rutas; track r) {
              <option [ngValue]="r">{{ nombresRuta[r] }}</option>
            }
          </select>
        </label>

        @if (error()) {
          <p class="error">{{ error() }}</p>
        }

        @if (mostrarFormulario()) {
          <form class="tarjeta" (ngSubmit)="guardar()">
            <h2>{{ idEdicion === null ? 'Nuevo producto' : 'Editar producto' }}</h2>

            <label>Nombre
              <input name="nombre" [(ngModel)]="formulario.nombre" />
            </label>
            <label>Ruta
              <select name="ruta" [(ngModel)]="formulario.ruta">
                @for (r of rutas; track r) {
                  <option [ngValue]="r">{{ nombresRuta[r] }}</option>
                }
              </select>
            </label>
            <label>Categoría
              <input name="categoria" [(ngModel)]="formulario.categoria" />
            </label>
            <label>Unidad
              <input name="unidad" [(ngModel)]="formulario.unidad" />
            </label>
            <label>Peso unitario (kg)
              <input name="peso" type="number" step="0.01" [(ngModel)]="formulario.pesoUnitarioKg" />
            </label>
            <label>Descripción
              <input name="descripcion" [(ngModel)]="formulario.descripcion" />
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

        <div class="tarjeta">
          <table>
            <thead>
              <tr>
                <th>Nombre</th>
                <th>Ruta</th>
                <th>Categoría</th>
                <th>Unidad</th>
                <th>Peso (kg)</th>
                <th>Estado</th>
                @if (puedeEditar) {
                  <th>Acciones</th>
                }
              </tr>
            </thead>
            <tbody>
              @for (p of productos(); track p.id) {
                <tr [class.inactivo]="!p.activo">
                  <td class="nombre">{{ p.nombre }}</td>
                  <td><span class="etiqueta">{{ nombresRuta[p.ruta] }}</span></td>
                  <td>{{ p.categoria }}</td>
                  <td>{{ p.unidad }}</td>
                  <td>{{ p.pesoUnitarioKg }}</td>
                  <td>
                    <span class="etiqueta" [class.activo]="p.activo">
                      {{ p.activo ? '● Activo' : 'Inactivo' }}
                    </span>
                  </td>
                  @if (puedeEditar) {
                    <td class="botones">
                      <button type="button" (click)="editar(p)">Editar</button>
                      @if (p.activo) {
                        <button type="button" class="peligro" (click)="desactivar(p)">Desactivar</button>
                      }
                    </td>
                  }
                </tr>
              } @empty {
                <tr>
                  <td colspan="7">No hay productos para mostrar.</td>
                </tr>
              }
            </tbody>
          </table>
          <div class="pie">{{ productos().length }} productos</div>
        </div>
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
export class Productos {
  private readonly servicio = inject(ServicioProductos);
  private readonly auth = inject(ServicioAuth);

  // Catálogos fijos para las listas desplegables.
  readonly nombresRuta = NOMBRES_RUTA;
  readonly rutas: RutaMaterial[] = [1, 2, 3];

  // Solo ADM e ING ven los botones de modificación.
  readonly puedeEditar = this.auth.tieneRol('ADM', 'ING');

  // Estado de la pantalla.
  readonly productos = signal<Producto[]>([]);
  readonly error = signal('');
  readonly mostrarFormulario = signal(false);

  filtroRuta: RutaMaterial | 0 = 0;
  idEdicion: number | null = null;
  formulario: ProductoEditable = this.formularioVacio();

  constructor() {
    this.cargar();
  }

  /** Consulta los productos aplicando el filtro de ruta. */
  cargar(): void {
    this.servicio.listar(this.filtroRuta || undefined).subscribe({
      next: (lista) => this.productos.set(lista),
      error: (e: HttpErrorResponse) => this.mostrarError(e),
    });
  }

  /** Cambia el filtro y vuelve a consultar. */
  cambiarFiltro(ruta: RutaMaterial | 0): void {
    this.filtroRuta = ruta;
    this.cargar();
  }

  /** Abre el formulario en modo alta. */
  nuevo(): void {
    this.idEdicion = null;
    this.formulario = this.formularioVacio();
    this.error.set('');
    this.mostrarFormulario.set(true);
  }

  /** Abre el formulario con los datos del producto elegido. */
  editar(producto: Producto): void {
    const { id, ...datos } = producto;
    this.idEdicion = id;
    this.formulario = { ...datos };
    this.error.set('');
    this.mostrarFormulario.set(true);
  }

  /** Cierra el formulario sin guardar. */
  cancelar(): void {
    this.mostrarFormulario.set(false);
    this.error.set('');
  }

  /** Crea o actualiza según haya un producto en edición. */
  guardar(): void {
    const f = this.formulario;

    // Validación básica antes de llamar a la API.
    if (!f.nombre.trim() || !f.categoria.trim() || !f.unidad.trim() || !(f.pesoUnitarioKg > 0)) {
      this.error.set('Completa nombre, categoría, unidad y un peso mayor a 0.');
      return;
    }

    const peticion: Observable<unknown> =
      this.idEdicion === null
        ? this.servicio.crear(f)
        : this.servicio.actualizar(this.idEdicion, f);

    peticion.subscribe({
      next: () => {
        this.cancelar();
        this.cargar();
      },
      error: (e: HttpErrorResponse) => this.mostrarError(e),
    });
  }

  /** Baja lógica del producto, previa confirmación. */
  desactivar(producto: Producto): void {
    if (!confirm(`¿Desactivar el producto "${producto.nombre}"?`)) {
      return;
    }

    this.servicio.desactivar(producto.id).subscribe({
      next: () => this.cargar(),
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
  private formularioVacio(): ProductoEditable {
    return {
      nombre: '',
      ruta: 1,
      categoria: '',
      unidad: 'unidad',
      pesoUnitarioKg: 0,
      descripcion: null,
      activo: true,
    };
  }
}