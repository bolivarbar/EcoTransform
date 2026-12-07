import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { URL_API } from './servicio-auth';
import { Proveedor } from './servicio-proveedores';
import { TipoMaterial } from './servicio-tipos-material';

/** Estado del lote: 1 = recibido, 2 = aceptado, 3 = rechazado. */
export type EstadoLote = 1 | 2 | 3;

/** Texto que se muestra para cada estado. */
export const NOMBRES_ESTADO: Record<EstadoLote, string> = {
  1: 'Recibido',
  2: 'Aceptado',
  3: 'Rechazado',
};

/** Lote de material, tal como lo devuelve la API. */
export interface Lote {
  id: number;
  codigo: string;
  proveedorId: number;
  proveedor: Proveedor | null;
  tipoMaterialId: number;
  tipoMaterial: TipoMaterial | null;
  fechaRecepcion: string;
  pesoKg: number;
  purezaMedida: number;
  contaminacionMedida: number;
  estado: EstadoLote;
  observaciones: string | null;
  registradoPorId: number | null;
    activo: boolean;
}

/** Datos para registrar un lote; el resto lo asigna la API. */
export interface LoteNuevo {
  proveedorId: number;
  tipoMaterialId: number;
  pesoKg: number;
  purezaMedida: number;
  contaminacionMedida: number;
  observaciones: string | null;
}

/** Acceso al endpoint api/lotes. */
@Injectable({ providedIn: 'root' })
export class ServicioLotes {
  private readonly http = inject(HttpClient);
  private readonly url = `${URL_API}/lotes`;

  /** Lista los lotes; si se indica un estado, filtra por él. */
  listar(estado?: EstadoLote): Observable<Lote[]> {
    let parametros = new HttpParams();

    // El filtro solo se envía cuando se eligió un estado.
    if (estado) {
      parametros = parametros.set('estado', estado);
    }

    return this.http.get<Lote[]>(this.url, { params: parametros });
  }

  /** Registra la recepción de un lote (solo ADM y REC). */
  registrar(datos: LoteNuevo): Observable<Lote> {
    return this.http.post<Lote>(this.url, datos);
  }

  /** Acepta o rechaza un lote según los criterios de su tipo de material (solo ADM y REC). */
  clasificar(id: number): Observable<Lote> {
    return this.http.post<Lote>(`${this.url}/${id}/clasificar`, {});
  }
  
  /** Edita un lote que aún no fue clasificado (solo ADM y REC). */
  editar(id: number, datos: LoteNuevo): Observable<Lote> {
    return this.http.put<Lote>(`${this.url}/${id}`, datos);
  }

  /** Desactiva un lote (baja lógica, solo ADM y REC). */
  desactivar(id: number): Observable<void> {
    return this.http.delete<void>(`${this.url}/${id}`);
  }

  /** Reactiva un lote desactivado (solo ADM y REC). */
  reactivar(id: number): Observable<void> {
    return this.http.put<void>(`${this.url}/${id}/reactivar`, {});
  }
}