import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import { Router } from '@angular/router';
import { ServicioAuth } from '../../core/servicio-auth';

/** Qué formulario se muestra dentro de la misma pantalla. */
type Modo = 'login' | 'registro' | 'olvide' | 'restablecer';

/**
 * Pantalla de acceso: inicio de sesión, registro de cuenta nueva y recuperación
 * de contraseña con un código temporal. Todo ocurre en la ruta /login.
 */
@Component({
  selector: 'app-login',
  imports: [FormsModule],
  templateUrl: './login.html',
  styleUrl: './login.css'
})
export class Login {
  private readonly auth = inject(ServicioAuth);
  private readonly router = inject(Router);

  /** Formulario que se está mostrando. */
  readonly modo = signal<Modo>('login');

  /** Datos escritos en los formularios. */
  nombre = '';
  correo = '';
  contrasena = '';
  confirmar = '';
  codigo = '';
  nuevaContrasena = '';

  /** Mensajes y estado de carga. */
  readonly error = signal('');
  readonly aviso = signal('');
  readonly cargando = signal(false);

  /** Indica si las contraseñas se muestran como texto (botón del ojo). */
  readonly verContrasena = signal(false);

  /** Código de recuperación mostrado en pantalla (solo en desarrollo, sin servidor de correo). */
  readonly codigoDemo = signal('');

  /** Título del formulario actual. */
  get titulo(): string {
    switch (this.modo()) {
      case 'registro': return 'Crear una cuenta';
      case 'olvide': return 'Recuperar contraseña';
      case 'restablecer': return 'Nueva contraseña';
      default: return 'Iniciar sesión';
    }
  }

  /** Muestra u oculta lo escrito en los campos de contraseña. */
  alternarContrasena(): void {
    this.verContrasena.update((ver) => !ver);
  }

  /** Cambia de formulario y limpia los mensajes y las contraseñas escritas. */
  cambiarModo(modo: Modo): void {
    this.modo.set(modo);
    this.error.set('');
    this.aviso.set('');
    this.codigoDemo.set('');
    this.verContrasena.set(false);
    this.contrasena = '';
    this.confirmar = '';
    this.codigo = '';
    this.nuevaContrasena = '';
  }

  /** Inicia sesión y, si es correcto, redirige al panel principal. */
  ingresar(): void {
    this.error.set('');
    this.aviso.set('');

    if (!this.correo.trim() || !this.contrasena) {
      this.error.set('Escriba su correo y su contraseña.');
      return;
    }

    this.cargando.set(true);

    this.auth.iniciarSesion({ correo: this.correo, contrasena: this.contrasena }).subscribe({
      next: () => {
        this.cargando.set(false);
        this.router.navigate(['/inicio']);
      },
      error: (e: HttpErrorResponse) => {
        this.cargando.set(false);
        // En el 401 la API envía el mensaje con los intentos que quedan.
        this.error.set(e.status === 401
          ? e.error?.mensaje ?? 'Correo o contraseña incorrectos.'
          : this.mensajeError(e));
      }
    });
  }

  /** Crea una cuenta nueva (rol cliente) y vuelve al inicio de sesión. */
  registrar(): void {
    this.error.set('');

    if (!this.nombre.trim() || !this.correo.trim()) {
      this.error.set('Escriba su nombre y su correo.');
      return;
    }

    if (this.contrasena.length < 8) {
      this.error.set('La contraseña debe tener al menos 8 caracteres.');
      return;
    }

    if (this.contrasena !== this.confirmar) {
      this.error.set('Las contraseñas no coinciden.');
      return;
    }

    this.cargando.set(true);

    this.auth.registrar({
      nombre: this.nombre,
      correo: this.correo,
      contrasena: this.contrasena
    }).subscribe({
      next: (r) => {
        this.cargando.set(false);
        const correo = this.correo;
        this.cambiarModo('login');
        this.correo = correo;
        this.aviso.set(r.mensaje);
      },
      error: (e: HttpErrorResponse) => {
        this.cargando.set(false);
        this.error.set(this.mensajeError(e));
      }
    });
  }

  /** Pide el código de recuperación para el correo escrito. */
  pedirCodigo(): void {
    this.error.set('');

    if (!this.correo.trim()) {
      this.error.set('Escriba el correo de su cuenta.');
      return;
    }

    this.cargando.set(true);

    this.auth.olvideContrasena(this.correo).subscribe({
      next: (r) => {
        this.cargando.set(false);
        this.modo.set('restablecer');
        this.aviso.set(r.mensaje);
        this.codigoDemo.set(r.codigoDemo ?? '');
      },
      error: (e: HttpErrorResponse) => {
        this.cargando.set(false);
        this.error.set(this.mensajeError(e));
      }
    });
  }

  /** Cambia la contraseña con el código recibido. */
  restablecer(): void {
    this.error.set('');

    if (!/^\d{6}$/.test(this.codigo.trim())) {
      this.error.set('El código tiene 6 dígitos.');
      return;
    }

    if (this.nuevaContrasena.length < 8) {
      this.error.set('La contraseña debe tener al menos 8 caracteres.');
      return;
    }

    if (this.nuevaContrasena !== this.confirmar) {
      this.error.set('Las contraseñas no coinciden.');
      return;
    }

    this.cargando.set(true);

    this.auth.restablecerContrasena({
      correo: this.correo,
      codigo: this.codigo,
      nuevaContrasena: this.nuevaContrasena
    }).subscribe({
      next: (r) => {
        this.cargando.set(false);
        const correo = this.correo;
        this.cambiarModo('login');
        this.correo = correo;
        this.aviso.set(r.mensaje);
      },
      error: (e: HttpErrorResponse) => {
        this.cargando.set(false);
        this.error.set(this.mensajeError(e));
      }
    });
  }

  /** Traduce el error de la API a un mensaje para el usuario. */
  private mensajeError(e: HttpErrorResponse): string {
    if (e.status === 0) {
      return 'No se pudo conectar con el servidor.';
    }

    if (typeof e.error === 'string' && e.error) {
      // La API envía el texto del problema en los 400, 409 y 423.
      return e.error;
    }

    if (e.error?.errors) {
      // Errores de validación de los datos enviados.
      return Object.values(e.error.errors).flat().join(' ');
    }

    return 'No se pudo completar la operación.';
  }
}