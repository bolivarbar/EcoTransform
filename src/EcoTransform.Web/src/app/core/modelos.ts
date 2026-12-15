/**
 * Modelos de datos compartidos por la aplicación Angular.
 * Reflejan los DTOs que devuelve la API de EcoTransform.
 */

/** Roles del sistema: administrador, recepción, ingeniería, gestión ambiental y cliente. */
export type RolUsuario = 'ADM' | 'REC' | 'ING' | 'GES' | 'CLI';

/** Solicitud de inicio de sesión (coincide con LoginSolicitudDto de la API). */
export interface LoginSolicitud {
  correo: string;
  contrasena: string;
}

/** Respuesta del login (coincide con LoginRespuestaDto de la API). */
export interface LoginRespuesta {
  token: string;
  expira: string;
  usuarioId: number;
  nombre: string;
  correo: string;
  rol: RolUsuario;
  debeCambiarContrasena?: boolean;
}