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
    <section>
      <h2>Productos</h2>

      <div class="barra">
        <label>Ruta:
          <select [ngModel]="filtroRuta" (ngModelChange)="cambiarFiltro($event)">
            <option [ngValue]="0">Todas</option>
            @for (r of rutas; track r) {
              <option [ngValue]="r">{{ nombresRuta[r] }}</option>
            }
          </select>
        </label>

        @if (puedeEditar) {
          <button type="button" (click)="nuevo()">Nuevo</button>
        }
      </div>

      @if (error()) {
        <p class="error">{{ error() }}</p>
      }

      @if (mostrarFormulario()) {
        <form (ngSubmit)="guardar()">
          <h3>{{ idEdicion === null ? 'Nuevo producto' : 'Editar producto' }}</h3>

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
          <label>
            <input name="activo" type="checkbox" [(ngModel)]="formulario.activo" /> Activo
          </label>

          <div>
            <button type="submit">Guardar</button>
            <button type="button" (click)="cancelar()">Cancelar</button>
          </div>
        </form>
      }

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
            <tr>
              <td>{{ p.nombre }}</td>
              <td>{{ nombresRuta[p.ruta] }}</td>
              <td>{{ p.categoria }}</td>
              <td>{{ p.unidad }}</td>
              <td>{{ p.pesoUnitarioKg }}</td>
              <td>{{ p.activo ? 'Activo' : 'Inactivo' }}</td>
              @if (puedeEditar) {
                <td>
                  <button type="button" (click)="editar(p)">Editar</button>
                  @if (p.activo) {
                    <button type="button" (click)="desactivar(p)">Desactivar</button>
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
    </section>
  `,
  styles: `
    section { padding: 1.5rem; }
    .barra { display: flex; gap: 1rem; margin-bottom: 1rem; }
    form { display: grid; gap: 0.5rem; max-width: 24rem; margin-bottom: 1.5rem; }
    form input:not([type='checkbox']), form select { display: block; width: 100%; }
    table { border-collapse: collapse; width: 100%; }
    th, td { border: 1px solid #ccc; padding: 0.4rem 0.6rem; text-align: left; }
    button { margin-right: 0.4rem; cursor: pointer; }
    .error { color: #b00020; }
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