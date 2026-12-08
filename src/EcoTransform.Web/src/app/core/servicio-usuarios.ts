import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { URL_API } from './servicio-auth';

/** Número de rol que espera la API al crear: ADM=1, REC=2, ING=3, GES=4, CLI=5. */
export type NumeroRol = 1 | 2 | 3 | 4 | 5;

/** Texto que se muestra para cada rol en la lista desplegable. */
export const NOMBRES_ROL: Record<NumeroRol, string> = {
  1: 'ADM - Administrador',
  2: 'REC - Recepción',
  3: 'ING - Analista de procesos',
  4: 'GES - Gestor ambiental/calidad',
  5: 'CLI - Cliente/aliado',
};

/** Usuario tal como lo devuelve la API (sin contraseña; el rol llega como texto). */
export interface Usuario {
  id: number;
  nombre: string;
  correo: string;
  rol: string;
  activo: boolean;
  fechaRegistro: string;
  bloqueado: boolean;
}

/** Datos para registrar un usuario (el rol se envía como número). */
export interface UsuarioNuevo {
  nombre: string;
  correo: string;
  contrasena: string;
  rol: NumeroRol;
}

/** Datos para editar un usuario. La contraseña es opcional (si va vacía se conserva). */
export interface UsuarioEdicion {
  nombre: string;
  correo: string;
  rol: NumeroRol;
  contrasena?: string;
}

/** Acceso al endpoint api/usuarios (solo ADM). */
@Injectable({ providedIn: 'root' })
export class ServicioUsuarios {
  private readonly http = inject(HttpClient);
  private readonly url = `${URL_API}/usuarios`;

  /** Lista los usuarios ordenados por nombre. */
  listar(): Observable<Usuario[]> {
    return this.http.get<Usuario[]>(this.url);
  }

  /** Registra un usuario (la API responde 409 si el correo se repite). */
  crear(datos: UsuarioNuevo): Observable<Usuario> {
    return this.http.post<Usuario>(this.url, datos);
  }

  /** Desactiva una cuenta (la API no permite desactivar la propia). */
  desactivar(id: number): Observable<void> {
    return this.http.delete<void>(`${this.url}/${id}`);
  }

  /** Edita nombre, correo, rol y, si se indica, la contraseña. */
  editar(id: number, datos: UsuarioEdicion): Observable<Usuario> {
    return this.http.put<Usuario>(`${this.url}/${id}`, datos);
  }

  /** Reactiva una cuenta desactivada. */
  reactivar(id: number): Observable<void> {
    return this.http.put<void>(`${this.url}/${id}/reactivar`, {});
  }

  /** Quita el bloqueo por intentos fallidos. */
  desbloquear(id: number): Observable<void> {
    return this.http.put<void>(`${this.url}/${id}/desbloquear`, {});
  }
}
