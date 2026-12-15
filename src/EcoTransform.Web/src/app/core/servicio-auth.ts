import { Injectable, computed, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, tap } from 'rxjs';
import { LoginRespuesta, LoginSolicitud, RolUsuario } from './modelos';

/** Dirección base de la API de EcoTransform (puerto de desarrollo). */
export const URL_API = 'http://localhost:5069/api';

/** Respuesta de la API al pedir un código de recuperación. */
export interface RespuestaOlvide {
  mensaje: string;
  /** Solo viene en desarrollo (no hay servidor de correo). */
  codigoDemo?: string;
}

/** Datos para crear una cuenta nueva. */
export interface RegistroSolicitud {
  apellidos: string;
  tipoIdentificacion: string;
  numeroIdentificacion: string;
  direccion: string;
  telefono: string;
  nombre: string;
  correo: string;
  contrasena: string;
}

/** Datos para cambiar la contraseña con el código recibido. */
export interface RestablecerSolicitud {
  correo: string;
  codigo: string;
  nuevaContrasena: string;
}

/**
 * Servicio de autenticación: inicia y cierra sesión, guarda el token y los
 * datos del usuario en el navegador, y permite consultar su rol.
 * También guarda la foto de perfil para mostrarla en el menú lateral.
 */
@Injectable({ providedIn: 'root' })
export class ServicioAuth {
  // Claves con las que se guarda la sesión en el navegador (sessionStorage).
  private readonly claveToken = 'eco_token';
  private readonly claveUsuario = 'eco_usuario';

  // Sesión actual: null si no hay nadie autenticado.
  private readonly _sesion = signal<LoginRespuesta | null>(this.leerSesionGuardada());

  // Foto de perfil del usuario actual (data URL) o null si no tiene.
  private readonly _fotoPerfil = signal<string | null>(null);

  /** Datos de la sesión actual (solo lectura). */
  readonly sesion = this._sesion.asReadonly();

  /** Foto de perfil del usuario actual (solo lectura). */
  readonly fotoPerfil = this._fotoPerfil.asReadonly();

  /** Indica si hay un usuario autenticado con token vigente. */
  readonly autenticado = computed(() => {
    const s = this._sesion();
    return s !== null && new Date(s.expira).getTime() > Date.now();
  });

  constructor(private http: HttpClient) { }

  /** Envía el correo y la contraseña a la API y guarda la sesión si son correctos. */
  iniciarSesion(datos: LoginSolicitud): Observable<LoginRespuesta> {
    return this.http.post<LoginRespuesta>(`${URL_API}/auth/login`, datos).pipe(
      tap(respuesta => {
        sessionStorage.setItem(this.claveToken, respuesta.token);
        sessionStorage.setItem(this.claveUsuario, JSON.stringify(respuesta));
        this._sesion.set(respuesta);
        this.cargarFoto();
      })
    );
  }

  /** Crea una cuenta nueva (rol cliente). */
  registrar(datos: RegistroSolicitud): Observable<{ mensaje: string }> {
    return this.http.post<{ mensaje: string }>(`${URL_API}/auth/registro`, datos);
  }

  /** Pide un código de recuperación de contraseña para el correo indicado. */
  olvideContrasena(correo: string): Observable<RespuestaOlvide> {
    return this.http.post<RespuestaOlvide>(`${URL_API}/auth/olvide-contrasena`, { correo });
  }

  /** Cambia la contraseña usando el código recibido. */
  restablecerContrasena(datos: RestablecerSolicitud): Observable<{ mensaje: string }> {
    return this.http.post<{ mensaje: string }>(`${URL_API}/auth/restablecer-contrasena`, datos);
  }

  /** Reemplaza la clave temporal por la contraseña definitiva. */
  cambiarContrasena(nuevaContrasena: string): Observable<{ mensaje: string }> {
    return this.http.post<{ mensaje: string }>(`${URL_API}/auth/cambiar-contrasena`, { nuevaContrasena }).pipe(
      tap(() => {
        const actual = this._sesion();
        if (!actual) return;
        const nueva = { ...actual, debeCambiarContrasena: false };
        sessionStorage.setItem(this.claveUsuario, JSON.stringify(nueva));
        this._sesion.set(nueva);
      })
    );
  }

  /** Pide la foto de perfil a la API y la deja disponible para el menú lateral. */
  cargarFoto(): void {
    if (!this._sesion()) return;

    this.http.get<{ fotoPerfil: string | null }>(`${URL_API}/auth/perfil`).subscribe({
      next: p => this._fotoPerfil.set(p.fotoPerfil ?? null),
      error: () => this._fotoPerfil.set(null),
    });
  }

  /** Actualiza la foto mostrada (se usa al guardar el perfil, sin cerrar sesión). */
  establecerFoto(foto: string | null): void {
    this._fotoPerfil.set(foto);
  }

  /** Cierra la sesión: borra el token, los datos y la foto del usuario. */
  cerrarSesion(): void {
    sessionStorage.removeItem(this.claveToken);
    sessionStorage.removeItem(this.claveUsuario);
    this._sesion.set(null);
    this._fotoPerfil.set(null);
  }

  /** Indica si el usuario actual tiene alguno de los roles indicados. */
  tieneRol(...roles: RolUsuario[]): boolean {
    const s = this._sesion();
    return s !== null && roles.includes(s.rol);
  }

  /** Lee la sesión guardada en el navegador (por ejemplo, al recargar la página). */
  private leerSesionGuardada(): LoginRespuesta | null {
    try {
      const texto = sessionStorage.getItem(this.claveUsuario);
      return texto ? (JSON.parse(texto) as LoginRespuesta) : null;
    } catch {
      return null;
    }
  }
}
