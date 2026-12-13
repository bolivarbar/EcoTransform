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
    <section class="pagina">
      <header class="encabezado">
        <h1>Usuarios</h1>
        <button type="button" (click)="cargar()">↻ Actualizar</button>
        <button type="button" class="primario" (click)="nuevo()">+ Nuevo usuario</button>
      </header>

      <div class="cuerpo">
        @if (error()) {
          <p class="error">{{ error() }}</p>
        }
        @if (aviso()) {
          <p class="aviso">{{ aviso() }}</p>
        }

        @if (mostrarFormulario()) {
          <form class="tarjeta" (ngSubmit)="guardar()" autocomplete="off">
            <h2>{{ idEditando() === null ? 'Nuevo usuario' : 'Editar usuario' }}</h2>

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

            <div class="acciones">
              <button type="submit" class="primario">Guardar</button>
              <button type="button" (click)="cancelar()">Cancelar</button>
            </div>
          </form>
        }

        <div class="tarjeta">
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
                  <td class="nombre">{{ u.nombre }}</td>
                  <td>{{ u.correo }}</td>
                  <td><span class="etiqueta">{{ u.rol }}</span></td>
                  <td>
                    <span class="etiqueta" [class.activo]="u.activo && !u.bloqueado"
                          [class.alerta]="u.bloqueado">
                      {{ u.bloqueado ? 'Bloqueado' : u.activo ? '● Activo' : 'Inactivo' }}
                    </span>
                  </td>
                  <td>{{ fechaUtc(u.fechaRegistro) | date: 'dd/MM/yyyy' }}</td>
                  <td class="botones">
                    <button type="button" (click)="editar(u)">Editar</button>
                    @if (u.activo) {
                      <button type="button" class="peligro" (click)="desactivar(u)">Desactivar</button>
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
          <div class="pie">{{ usuarios().length }} usuarios</div>
        </div>
      </div>
    </section>
  `,
  styles: `
    .nombre { font-weight: 700; }
    .botones { white-space: nowrap; }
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