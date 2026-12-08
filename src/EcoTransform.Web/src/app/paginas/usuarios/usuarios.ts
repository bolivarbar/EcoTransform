import { Component, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import {
  NOMBRES_ROL, NumeroRol, ServicioUsuarios, Usuario,
} from '../../core/servicio-usuarios';

/** Formulario de usuario: sirve para registrar y para editar. */
interface FormularioUsuario {
  nombre: string;
  correo: string;
  contrasena: string;
  rol: NumeroRol;
}

/** La API devuelve el rol como texto; para editar se necesita su número. */
const NUMERO_POR_ROL: Record<string, NumeroRol> = {
  ADM: 1, REC: 2, ING: 3, GES: 4, CLI: 5,
};

/** Administración de usuarios (solo ADM): listar, registrar, editar, desactivar, reactivar y desbloquear. */
@Component({
  selector: 'app-usuarios',
  imports: [FormsModule, DatePipe],
  template: `
    <section>
      <h2>Usuarios</h2>

      <div class="barra">
        <button type="button" (click)="nuevo()">Nuevo</button>
        <button type="button" (click)="cargar()">Actualizar</button>
      </div>

      @if (error()) {
        <p class="error">{{ error() }}</p>
      }
      @if (aviso()) {
        <p class="aviso">{{ aviso() }}</p>
      }

      @if (mostrarFormulario()) {
        <form (ngSubmit)="guardar()" autocomplete="off">
          <h3>{{ idEditando() === null ? 'Nuevo usuario' : 'Editar usuario' }}</h3>

          <label>Nombre
            <input name="nombre" [(ngModel)]="formulario.nombre" />
          </label>
          <label>Correo
            <input name="correo" type="email" [(ngModel)]="formulario.correo" />
          </label>
          <label>
            {{ idEditando() === null
              ? 'Contraseña (mínimo 8 caracteres)'
              : 'Nueva contraseña (déjala vacía para conservar la actual)' }}
            <input name="contrasena" type="password" autocomplete="new-password"
                   [(ngModel)]="formulario.contrasena" />
          </label>
          <label>Rol
            <select name="rol" [(ngModel)]="formulario.rol">
              @for (r of roles; track r) {
                <option [ngValue]="r">{{ nombresRol[r] }}</option>
              }
            </select>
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
            <th>Correo</th>
            <th>Rol</th>
            <th>Estado</th>
            <th>Registrado</th>
            <th>Acciones</th>
          </tr>
        </thead>
        <tbody>
          @for (u of usuarios(); track u.id) {
            <tr>
              <td>{{ u.nombre }}</td>
              <td>{{ u.correo }}</td>
              <td>{{ u.rol }}</td>
              <td [class.bloqueado]="u.bloqueado">
                {{ u.bloqueado ? 'Bloqueado' : u.activo ? 'Activo' : 'Inactivo' }}
              </td>
              <td>{{ fechaUtc(u.fechaRegistro) | date: 'dd/MM/yyyy' }}</td>
              <td>
                <button type="button" (click)="editar(u)">Editar</button>
                @if (u.activo) {
                  <button type="button" (click)="desactivar(u)">Desactivar</button>
                } @else {
                  <button type="button" (click)="reactivar(u)">Reactivar</button>
                }
                @if (u.bloqueado) {
                  <button type="button" (click)="desbloquear(u)">Desbloquear</button>
                }
              </td>
            </tr>
          } @empty {
            <tr>
              <td colspan="6">No hay usuarios para mostrar.</td>
            </tr>
          }
        </tbody>
      </table>
    </section>
  `,
  styles: `
    section { padding: 1.5rem; }
    .barra { margin-bottom: 1rem; }
    form { display: grid; gap: 0.5rem; max-width: 24rem; margin-bottom: 1.5rem; }
    form input, form select { display: block; width: 100%; }
    table { border-collapse: collapse; width: 100%; }
    th, td { border: 1px solid #ccc; padding: 0.4rem 0.6rem; text-align: left; }
    button { margin-right: 0.4rem; cursor: pointer; }
    .error { color: #b00020; }
    .aviso { color: #2e7d32; }
    .bloqueado { color: #b00020; font-weight: 700; }
  `,
})
export class Usuarios {
  private readonly servicio = inject(ServicioUsuarios);

  // Catálogo fijo de roles.
  readonly nombresRol = NOMBRES_ROL;
  readonly roles: NumeroRol[] = [1, 2, 3, 4, 5];

  // Estado de la pantalla.
  readonly usuarios = signal<Usuario[]>([]);
  readonly error = signal('');
  readonly aviso = signal('');
  readonly mostrarFormulario = signal(false);

  // Id del usuario que se está editando (null = se está registrando uno nuevo).
  readonly idEditando = signal<number | null>(null);

  formulario: FormularioUsuario = this.formularioVacio();

  constructor() {
    this.cargar();
  }

  /** Consulta la lista de usuarios. */
  cargar(): void {
    this.servicio.listar().subscribe({
      next: (lista) => this.usuarios.set(lista),
      error: (e: HttpErrorResponse) => this.mostrarError(e),
    });
  }

  /** Abre el formulario para registrar un usuario nuevo. */
  nuevo(): void {
    this.formulario = this.formularioVacio();
    this.idEditando.set(null);
    this.error.set('');
    this.aviso.set('');
    this.mostrarFormulario.set(true);
  }

  /** Abre el formulario con los datos del usuario para modificarlos. */
  editar(usuario: Usuario): void {
    this.formulario = {
      nombre: usuario.nombre,
      correo: usuario.correo,
      contrasena: '',
      rol: NUMERO_POR_ROL[usuario.rol] ?? 2,
    };
    this.idEditando.set(usuario.id);
    this.error.set('');
    this.aviso.set('');
    this.mostrarFormulario.set(true);
  }

  /** Cierra el formulario sin guardar. */
  cancelar(): void {
    this.mostrarFormulario.set(false);
    this.idEditando.set(null);
    this.error.set('');
  }

  /** Guarda el formulario: registra o edita según corresponda. */
  guardar(): void {
    const f = this.formulario;
    const id = this.idEditando();

    if (!f.nombre.trim() || !f.correo.trim()) {
      this.error.set('Completa el nombre y el correo.');
      return;
    }

    if (id === null) {
      // Registro: la contraseña es obligatoria.
      if (f.contrasena.length < 8) {
        this.error.set('La contraseña debe tener al menos 8 caracteres.');
        return;
      }

      this.servicio.crear(f).subscribe({
        next: (usuario) => {
          this.cancelar();
          this.aviso.set(`Usuario ${usuario.correo} registrado.`);
          this.cargar();
        },
        error: (e: HttpErrorResponse) => this.mostrarError(e),
      });
      return;
    }

    // Edición: la contraseña es opcional, pero si se escribe debe ser válida.
    if (f.contrasena && f.contrasena.length < 8) {
      this.error.set('La nueva contraseña debe tener al menos 8 caracteres.');
      return;
    }

    this.servicio.editar(id, {
      nombre: f.nombre,
      correo: f.correo,
      rol: f.rol,
      contrasena: f.contrasena || undefined,
    }).subscribe({
      next: (usuario) => {
        this.cancelar();
        this.aviso.set(`Usuario ${usuario.correo} actualizado.`);
        this.cargar();
      },
      error: (e: HttpErrorResponse) => this.mostrarError(e),
    });
  }

  /** Desactiva la cuenta, previa confirmación. */
  desactivar(usuario: Usuario): void {
    if (!confirm(`¿Desactivar la cuenta de "${usuario.nombre}"?`)) {
      return;
    }

    this.error.set('');
    this.aviso.set('');

    this.servicio.desactivar(usuario.id).subscribe({
      next: () => this.cargar(),
      error: (e: HttpErrorResponse) => this.mostrarError(e),
    });
  }

  /** Reactiva una cuenta desactivada. */
  reactivar(usuario: Usuario): void {
    this.error.set('');
    this.aviso.set('');

    this.servicio.reactivar(usuario.id).subscribe({
      next: () => {
        this.aviso.set(`Usuario ${usuario.correo} reactivado.`);
        this.cargar();
      },
      error: (e: HttpErrorResponse) => this.mostrarError(e),
    });
  }

  /** Quita el bloqueo por intentos fallidos. */
  desbloquear(usuario: Usuario): void {
    this.error.set('');
    this.aviso.set('');

    this.servicio.desbloquear(usuario.id).subscribe({
      next: () => {
        this.aviso.set(`Usuario ${usuario.correo} desbloqueado.`);
        this.cargar();
      },
      error: (e: HttpErrorResponse) => this.mostrarError(e),
    });
  }

  /** La API guarda la fecha en UTC; se marca con "Z" para mostrarla en hora local. */
  fechaUtc(fecha: string): string {
    return fecha.endsWith('Z') ? fecha : `${fecha}Z`;
  }

  /** Traduce el error de la API a un mensaje en pantalla. */
  private mostrarError(e: HttpErrorResponse): void {
    if (e.status === 403) {
      this.error.set('No tienes permiso para esta operación.');
    } else if (typeof e.error === 'string') {
      // La API envía el texto del problema en algunos 400 y en los 409.
      this.error.set(e.error);
    } else if (e.error?.errors) {
      // Errores de validación del DTO (por ejemplo, correo mal escrito).
      this.error.set(Object.values(e.error.errors).flat().join(' '));
    } else {
      this.error.set('No se pudo completar la operación.');
    }
  }

  /** Valores iniciales del formulario (rol REC por defecto). */
  private formularioVacio(): FormularioUsuario {
    return { nombre: '', correo: '', contrasena: '', rol: 2 };
  }
}