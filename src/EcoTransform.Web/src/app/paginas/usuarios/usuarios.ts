import { Component, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import {
  NOMBRES_ROL, NumeroRol, ServicioUsuarios, Usuario, UsuarioNuevo,
} from '../../core/servicio-usuarios';
import { errorCampo } from '../../core/validaciones';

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
          <form class="tarjeta" #frm="ngForm" (ngSubmit)="guardar()" autocomplete="off">
            <h2>{{ idEditando() === null ? 'Nuevo usuario' : 'Editar usuario' }}</h2>
            <p>Los campos con * son obligatorios.</p>

            <div class="campos">
              <label>Nombres *
                <input name="nombre" #c_nombre="ngModel" maxlength="100" [(ngModel)]="formulario.nombre" />
                @if ((c_nombre.dirty || c_nombre.touched || frm.submitted) && errorDe('nombre')) { <small class="error-campo">{{ errorDe('nombre') }}</small> }
              </label>
              <label>Apellidos *
                <input name="apellidos" #c_apellidos="ngModel" maxlength="100" [(ngModel)]="formulario.apellidos" />
                @if ((c_apellidos.dirty || c_apellidos.touched || frm.submitted) && errorDe('apellidos')) { <small class="error-campo">{{ errorDe('apellidos') }}</small> }
              </label>
              <label>Tipo de identificación *
                <select name="tipoIdentificacion" [(ngModel)]="formulario.tipoIdentificacion">
                  <option value="CEDULA">Cédula</option>
                  <option value="RUC">RUC</option>
                </select>
              </label>
              <label>Número de {{ formulario.tipoIdentificacion === 'RUC' ? 'RUC' : 'cédula' }} *
                <input name="numeroIdentificacion" #c_numeroIdentificacion="ngModel" (input)="soloNumeros($event, 'numeroIdentificacion')" inputmode="numeric"
                       [attr.maxlength]="formulario.tipoIdentificacion === 'RUC' ? 13 : 10"
                       [(ngModel)]="formulario.numeroIdentificacion" />
                @if ((c_numeroIdentificacion.dirty || c_numeroIdentificacion.touched || frm.submitted) && errorDe('numeroIdentificacion')) { <small class="error-campo">{{ errorDe('numeroIdentificacion') }}</small> }
              </label>
              <label>Dirección de domicilio *
                <input name="direccion" #c_direccion="ngModel" maxlength="200" [(ngModel)]="formulario.direccion" />
                @if ((c_direccion.touched || frm.submitted) && errorDe('direccion')) { <small class="error-campo">{{ errorDe('direccion') }}</small> }
              </label>
              <label>Teléfono (opcional)
                <input name="telefono" #c_telefono="ngModel" (input)="soloNumeros($event, 'telefono')" inputmode="numeric" maxlength="10" [(ngModel)]="formulario.telefono" />
                @if ((c_telefono.dirty || c_telefono.touched || frm.submitted) && errorDe('telefono')) { <small class="error-campo">{{ errorDe('telefono') }}</small> }
              </label>
              <label>Correo *
                <input name="correo" #c_correo="ngModel" type="email" maxlength="150" [(ngModel)]="formulario.correo" />
                @if ((c_correo.dirty || c_correo.touched || frm.submitted) && errorDe('correo')) { <small class="error-campo">{{ errorDe('correo') }}</small> }
              </label>
              <label>Rol *
                <select name="rol" [(ngModel)]="formulario.rol">
                  @for (r of roles; track r) {
                    <option [ngValue]="r">{{ nombresRol[r] }}</option>
                  }
                </select>
              </label>
              <label>
                {{ idEditando() === null
                  ? 'Clave temporal * (6 dígitos)'
                  : 'Nueva clave temporal (vacía = conservar)' }}
                <input name="contrasena" type="text" inputmode="numeric" maxlength="6" autocomplete="off" (input)="soloNumeros($event, 'contrasena')"
                       [(ngModel)]="formulario.contrasena" />
                @if (formulario.contrasena && formulario.contrasena.length < 6) { <small class="error-campo">Deben ser 6 dígitos.</small> }
              </label>
            </div>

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
                <th>Identificación</th>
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
                  <td class="nombre">{{ u.nombre }} {{ u.apellidos }}</td>
                  <td>{{ u.numeroIdentificacion || 'Sin registrar' }}</td>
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
                  <td colspan="7">No hay usuarios para mostrar.</td>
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
    .error-campo { color: #b71c1c; font-size: .85rem; }
    .botones { white-space: nowrap; }

    /* Formulario: título arriba, campos en 3 columnas y botones a la derecha */
    form.tarjeta { display: block; padding: 28px 32px; }
    form.tarjeta h2 { margin: 0; }
    form.tarjeta p {
      margin: 6px 0 22px; padding-bottom: 14px; border-bottom: 1px solid #dce5dd; color: #5f6b62;
    }
    .campos { display: grid; grid-template-columns: repeat(3, minmax(0, 1fr)); gap: 18px 24px; }
    .campos label { display: flex; flex-direction: column; gap: 6px; margin: 0; }
    .campos input, .campos select { width: 100%; max-width: none; box-sizing: border-box; margin: 0; }
    .acciones {
      display: flex; justify-content: flex-end; gap: 10px;
      margin-top: 24px; padding-top: 16px; border-top: 1px solid #dce5dd;
    }
    @media (max-width: 1100px) { .campos { grid-template-columns: repeat(2, minmax(0, 1fr)); } }
    @media (max-width: 700px) { .campos { grid-template-columns: 1fr; } }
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

  formulario: UsuarioNuevo = this.formularioVacio();

  /** Campo donde se intentó escribir algo que no es un número. */
  readonly letraEn = signal('');

  /** Borra al instante todo lo que no sea número. */
  soloNumeros(evento: Event, campo: 'numeroIdentificacion' | 'telefono' | 'contrasena'): void {
    const caja = evento.target as HTMLInputElement;
    const limpio = caja.value.replace(/\D/g, '');
    this.letraEn.set(limpio === caja.value ? '' : campo);
    caja.value = limpio;
    this.formulario[campo] = limpio;
  }

  /** Aviso que se muestra debajo de cada campo. */
  errorDe(campo: keyof UsuarioNuevo): string {
    if (this.letraEn() === campo) return 'Solo se permiten números.';
    return errorCampo(campo, String(this.formulario[campo] ?? ''), this.formulario.tipoIdentificacion) || this.repetido(campo);
  }

  /** Aviso si otro usuario ya tiene esa identificación, teléfono o correo. */
  private repetido(campo: keyof UsuarioNuevo): string {
    if (campo !== 'numeroIdentificacion' && campo !== 'telefono' && campo !== 'correo') return '';

    const valor = String(this.formulario[campo] ?? '').trim().toLowerCase();
    if (!valor) return '';

    // No se compara con el mismo usuario que se está editando.
    const existe = this.usuarios().some(
      (u) => u.id !== this.idEditando() && String(u[campo] ?? '').trim().toLowerCase() === valor,
    );
    if (!existe) return '';

    if (campo === 'telefono') return 'Ya existe un usuario con ese teléfono.';
    if (campo === 'correo') return 'Ya existe un usuario con ese correo.';
    return 'Ya existe un usuario con esa cédula o RUC.';
  }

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
      apellidos: usuario.apellidos ?? '',
      tipoIdentificacion: usuario.tipoIdentificacion ?? 'CEDULA',
      numeroIdentificacion: usuario.numeroIdentificacion ?? '',
      direccion: usuario.direccion ?? '',
      telefono: usuario.telefono ?? '',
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
    this.letraEn.set('');
    this.idEditando.set(null);
    this.error.set('');
  }

  /** Guarda el formulario: registra o edita según corresponda. */
  guardar(): void {
    const f = this.formulario;
    const id = this.idEditando();

    this.error.set('');
    this.aviso.set('');

    const obligatorios = [f.nombre, f.apellidos, f.numeroIdentificacion, f.direccion, f.correo];

    if (obligatorios.some((campo) => !campo.trim())) {
      this.error.set('Complete todos los campos obligatorios.');
      return;
    }

    if (id === null) {
      // Registro: la contraseña es obligatoria.
      if (!/^\d{6}$/.test(f.contrasena)) {
        this.error.set('La clave temporal debe tener 6 dígitos.');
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
    if (f.contrasena && !/^\d{6}$/.test(f.contrasena)) {
      this.error.set('La clave temporal debe tener 6 dígitos.');
      return;
    }

    this.servicio.editar(id, { ...f, contrasena: f.contrasena || undefined }).subscribe({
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
      this.error.set('No tiene permiso para esta operación.');
    } else if (typeof e.error === 'string') {
      // La API envía el texto del problema en algunos 400 y en los 409.
      this.error.set(e.error);
    } else if (e.error?.errors) {
      // Errores de validación del DTO.
      this.error.set(Object.values(e.error.errors).flat().join(' '));
    } else {
      this.error.set('No se pudo completar la operación.');
    }
  }

  /** Valores iniciales del formulario (rol REC por defecto). */
  private formularioVacio(): UsuarioNuevo {
    return {
      nombre: '', apellidos: '', tipoIdentificacion: 'CEDULA', numeroIdentificacion: '',
      direccion: '', telefono: '', correo: '', contrasena: '', rol: 2,
    };
  }
}
