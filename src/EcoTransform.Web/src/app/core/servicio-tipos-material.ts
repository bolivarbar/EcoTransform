import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { URL_API } from './servicio-auth';

/** Ruta de transformación del material (coincide con el enum RutaMaterial de la API). */
export type RutaMaterial = 1 | 2 | 3;

/** Nombres legibles de cada ruta: 1 = plástico, 2 = caucho, 3 = orgánico. */
export const NOMBRES_RUTA: Record<RutaMaterial, string> = {
  1: 'Plástico',
  2: 'Caucho',
  3: 'Orgánico',
};

/** Tipo de material del catálogo (coincide con la entidad TipoMaterial de la API). */
export interface TipoMaterial {
  id: number;
  nombre: string;
  ruta: RutaMaterial;
  descripcion: string | null;
  /** Pureza mínima (0 a 100) para aceptar un lote de este material. */
  purezaMinima: number;
  /** Contaminación máxima (0 a 100) tolerada para aceptar un lote. */
  contaminacionMaxima: number;
  activo: boolean;
}

/** Datos que se envían al crear o actualizar un tipo de material (el id lo asigna la API). */
export type TipoMaterialEditable = Omit<TipoMaterial, 'id'>;

/**
 * Servicio de acceso a api/tipos-material.
 * Lectura: cualquier usuario con sesión. Escritura: solo ADM, ING y GES.
 */
@Injectable({ providedIn: 'root' })
export class ServicioTiposMaterial {
  private readonly http = inject(HttpClient);
  private readonly url = `${URL_API}/tipos-material`;

  /** Lista los tipos de material; si se indica la ruta, filtra por ella. */
  listar(ruta?: RutaMaterial): Observable<TipoMaterial[]> {
    const params = ruta ? new HttpParams().set('ruta', ruta) : undefined;
    return this.http.get<TipoMaterial[]>(this.url, { params });
  }

  /** Registra un tipo nuevo (la API responde 409 si el nombre se repite, 400 si los porcentajes no son válidos). */
  crear(datos: TipoMaterialEditable): Observable<TipoMaterial> {
    return this.http.post<TipoMaterial>(this.url, datos);
  }

  /** Actualiza un tipo existente (la API responde 204 sin cuerpo). */
  actualizar(id: number, datos: TipoMaterialEditable): Observable<void> {
    return this.http.put<void>(`${this.url}/${id}`, datos);
  }

  /** Desactiva un tipo (baja lógica; la API responde 204 sin cuerpo). */
  desactivar(id: number): Observable<void> {
    return this.http.delete<void>(`${this.url}/${id}`);
  }
}