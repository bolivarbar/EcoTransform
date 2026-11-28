import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { ServicioAuth } from '../../core/servicio-auth';

/**
 * Pantalla de inicio de sesión. Envía el correo y la contraseña a la API
 * y, si son correctos, redirige al usuario al panel principal.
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

  /** Datos escritos en el formulario. */
  correo = '';
  contrasena = '';

  /** Mensaje de error a mostrar y estado de carga del botón. */
  error = signal('');
  cargando = signal(false);

  /** Se ejecuta al enviar el formulario. */
  ingresar(): void {
    this.error.set('');
    this.cargando.set(true);

    this.auth.iniciarSesion({ correo: this.correo, contrasena: this.contrasena }).subscribe({
      next: () => {
        this.cargando.set(false);
        this.router.navigate(['/inicio']);
      },
      error: () => {
        this.cargando.set(false);
        this.error.set('Correo o contraseña incorrectos.');
      }
    });
  }
}
