import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { URL_API } from './servicio-auth';

/** Proveedor de material reciclable (coincide con la entidad Proveedor de la API). */
export interface Proveedor {
  id: number;
  nombre: string;
  identificacion: string;
  telefono: string | null;
  correo: string | null;
  direccion: string | null;
  activo: boolean;
  fechaRegistro: string;
}

/**
 * Datos que se envían al crear o actualizar un proveedor.
 * El id y la fecha de registro los asigna la API.
 */
export type ProveedorEditable = Omit<Proveedor, 'id' | 'fechaRegistro'>;

/**
 * Servicio de acceso a api/proveedores. Solo ADM y REC tienen permiso;
 * el token se agrega automáticamente con el interceptor de autenticación.
 */
@Injectable({ providedIn: 'root' })
export class ServicioProveedores {
  private readonly http = inject(HttpClient);
  private readonly url = `${URL_API}/proveedores`;

  /** Lista todos los proveedores ordenados por nombre. */
  listar(): Observable<Proveedor[]> {
    return this.http.get<Proveedor[]>(this.url);
  }

  /** Registra un proveedor nuevo (la API responde 409 si la identificación se repite). */
  crear(datos: ProveedorEditable): Observable<Proveedor> {
    return this.http.post<Proveedor>(this.url, datos);
  }

  /** Actualiza los datos de un proveedor existente (la API responde 204 sin cuerpo). */
  actualizar(id: number, datos: ProveedorEditable): Observable<void> {
    return this.http.put<void>(`${this.url}/${id}`, datos);
  }

  /** Desactiva un proveedor (baja lógica; la API responde 204 sin cuerpo). */
  desactivar(id: number): Observable<void> {
    return this.http.delete<void>(`${this.url}/${id}`);
  }
}