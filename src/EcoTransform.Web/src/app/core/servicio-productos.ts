import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { URL_API } from './servicio-auth';
import { RutaMaterial } from './servicio-tipos-material';

/** Producto del catálogo, tal como lo devuelve la API. */
export interface Producto {
  id: number;
  nombre: string;
  ruta: RutaMaterial;
  categoria: string;
  unidad: string;
  pesoUnitarioKg: number;
  descripcion: string | null;
  activo: boolean;
}

/** Datos que se envían al crear o actualizar (el id lo asigna la base de datos). */
export type ProductoEditable = Omit<Producto, 'id'>;

/** Acceso al endpoint api/productos. */
@Injectable({ providedIn: 'root' })
export class ServicioProductos {
  private readonly http = inject(HttpClient);
  private readonly url = `${URL_API}/productos`;

  /** Lista los productos; si se indica una ruta, filtra por ella. */
  listar(ruta?: RutaMaterial): Observable<Producto[]> {
    let parametros = new HttpParams();

    // El filtro solo se envía cuando se eligió una ruta.
    if (ruta) {
      parametros = parametros.set('ruta', ruta);
    }

    return this.http.get<Producto[]>(this.url, { params: parametros });
  }

  /** Registra un producto nuevo (solo ADM e ING). */
  crear(producto: ProductoEditable): Observable<Producto> {
    return this.http.post<Producto>(this.url, producto);
  }

  /** Actualiza un producto existente (solo ADM e ING). */
  actualizar(id: number, producto: ProductoEditable): Observable<void> {
    // La API recibe la entidad completa, por eso se incluye el id.
    return this.http.put<void>(`${this.url}/${id}`, { id, ...producto });
  }

  /** Desactiva un producto (baja lógica, solo ADM e ING). */
  desactivar(id: number): Observable<void> {
    return this.http.delete<void>(`${this.url}/${id}`);
  }
}