import { Component, OnInit, inject, signal } from '@angular/core';
import { ReactiveFormsModule, FormBuilder, ValidatorFn } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { Proveedor, ProveedorEditable, ServicioProveedores } from '../../core/servicio-proveedores';

/** Campos del formulario que muestran aviso de error. */
type Campo =
  | 'nombre'
  | 'tipoIdentificacion'
  | 'identificacion'
  | 'telefono'
  | 'correo'
  | 'direccion';

/** Campo obligatorio: no puede estar vacío ni solo con espacios. */
const obligatorio: ValidatorFn = (c) => (c.value?.trim() ? null : { requerido: true });

/** El valor (sin espacios en los extremos) debe cumplir el patrón; vacío se acepta. */
const regla = (patron: RegExp): ValidatorFn => (c) =>
  !c.value?.trim() || patron.test(c.value.trim()) ? null : { formato: true };

/** Los dos primeros dígitos son la provincia: 01 a 24, o 30 (exterior). */
function provinciaValida(numero: string): boolean {
  const provincia = Number(numero.slice(0, 2));
  return (provincia >= 1 && provincia <= 24) || provincia === 30;
}

/** Cédula ecuatoriana: 10 dígitos, provincia y dígito verificador (módulo 10). */
function cedulaValida(cedula: string): boolean {
  if (!/^\d{10}$/.test(cedula) || !provinciaValida(cedula)) return false;

  let suma = 0;

  // Las posiciones impares se multiplican por 2; si pasan de 9 se restan 9.
  for (let i = 0; i < 9; i++) {
    const valor = Number(cedula[i]) * (i % 2 === 0 ? 2 : 1);
    suma += valor > 9 ? valor - 9 : valor;
  }

  return (10 - (suma % 10)) % 10 === Number(cedula[9]);
}

/** RUC ecuatoriano: 13 dígitos (persona natural, pública o privada). */
function rucValido(ruc: string): boolean {
  if (!/^\d{13}$/.test(ruc) || !provinciaValida(ruc)) return false;

  // Persona natural: cédula válida más el número de establecimiento.
  if (cedulaValida(ruc.slice(0, 10))) return ruc.slice(10) !== '000';

  // Entidad pública (6) o sociedad privada (9): se valida la estructura.
  if (ruc[2] === '6') return ruc.slice(9) !== '0000';
  if (ruc[2] === '9') return ruc.slice(10) !== '000';
  return false;
}

/** Identificación: solo dígitos, con la longitud y las reglas de su tipo. */
const validarIdentificacion: ValidatorFn = (c) => {
  const tipo = c.parent?.get('tipoIdentificacion')?.value;
  const valor = (c.value ?? '').trim();

  if (!valor) return { requerido: true };
  if (!/^\d+$/.test(valor)) return { formato: true };

  if (tipo === 'CEDULA') {
    if (valor.length !== 10) return { longitud: true };
    return cedulaValida(valor) ? null : { invalido: true };
  }

  if (tipo === 'RUC') {
    if (valor.length !== 13) return { longitud: true };
    return rucValido(valor) ? null : { invalido: true };
  }

  return { sinTipo: true };
};

/**
 * Pantalla de proveedores (CRUD). Solo ADM y REC pueden entrar;
 * la ruta se protege con guardAuth('ADM', 'REC').
 * Permite listar, registrar, editar y desactivar (baja lógica).
 */
@Component({
  selector: 'app-proveedores',
  imports: [ReactiveFormsModule],
  template: `
    <section class="pagina">
      <header class="encabezado">
        <h1>Proveedores</h1>
        <button type="button" (click)="cargar()">↻ Actualizar</button>
        <button type="button" class="primario" (click)="nuevo()">+ Nuevo proveedor</button>
      </header>

      <div class="cuerpo">
        <!-- Mensajes de resultado o de error -->
        @if (mensaje()) {
          <p class="aviso">{{ mensaje() }}</p>
        }
        @if (error()) {
          <p class="error">{{ error() }}</p>
        }

        <!-- Formulario de alta y edición -->
        @if (mostrarFormulario()) {
          <form class="tarjeta" [formGroup]="formulario" (ngSubmit)="guardar()" novalidate>
            <h2>{{ editandoId() === null ? 'Nuevo proveedor' : 'Editar proveedor' }}</h2>

            <label>Nombre o razón social
              <input formControlName="nombre" maxlength="150" />
              @if (aviso('nombre'); as m) { <small class="error-campo">{{ m }}</small> }
            </label>

            <label>Tipo de identificación
              <select formControlName="tipoIdentificacion">
                <option value="">Seleccione</option>
                <option value="CEDULA">Cédula</option>
                <option value="RUC">RUC</option>
              </select>
              @if (aviso('tipoIdentificacion'); as m) { <small class="error-campo">{{ m }}</small> }
            </label>

            <label>Número de identificación
              <input inputmode="numeric" formControlName="identificacion"
                     [attr.maxlength]="maximoIdentificacion()"
                     (input)="soloNumeros('identificacion', $event, maximoIdentificacion())"
                     (blur)="rechazo.set(null)" />
              @if (aviso('identificacion'); as m) { <small class="error-campo">{{ m }}</small> }
            </label>

            <label>Teléfono (opcional)
              <input inputmode="numeric" formControlName="telefono" maxlength="10"
                     (input)="soloNumeros('telefono', $event, 10)"
                     (blur)="rechazo.set(null)" />
              @if (aviso('telefono'); as m) { <small class="error-campo">{{ m }}</small> }
            </label>

            <label>Correo (opcional)
              <input type="email" formControlName="correo" maxlength="150" />
              @if (aviso('correo'); as m) { <small class="error-campo">{{ m }}</small> }
            </label>

            <label>Dirección (opcional)
              <input formControlName="direccion" maxlength="250" />
              @if (aviso('direccion'); as m) { <small class="error-campo">{{ m }}</small> }
            </label>

            <label class="casilla">
              <input type="checkbox" formControlName="activo" />
              Activo
            </label>

            <div class="acciones">
              <button type="submit" class="primario">Guardar</button>
              <button type="button" (click)="cancelar()">Cancelar</button>
            </div>
          </form>
        }

        <!-- Listado -->
        @if (cargando()) {
          <p>Cargando proveedores...</p>
        } @else {
          <div class="tarjeta">
            <table>
              <thead>
                <tr>
                  <th>Nombre</th>
                  <th>Identificación</th>
                  <th>Teléfono</th>
                  <th>Correo</th>
                  <th>Estado</th>
                  <th>Acciones</th>
                </tr>
              </thead>
              <tbody>
                @for (p of proveedores(); track p.id) {
                  <tr [class.inactivo]="!p.activo">
                    <td class="nombre">{{ p.nombre }}</td>
                    <td>{{ p.identificacion }}</td>
                    <td>{{ p.telefono }}</td>
                    <td>{{ p.correo }}</td>
                    <td>
                      <span class="etiqueta" [class.activo]="p.activo">
                        {{ p.activo ? '● Activo' : 'Inactivo' }}
                      </span>
                    </td>
                    <td class="botones">
                      <button type="button" (click)="editar(p)">Editar</button>
                      @if (p.activo) {
                        <button type="button" class="peligro" (click)="desactivar(p)">Desactivar</button>
                      }
                    </td>
                  </tr>
                } @empty {
                  <tr><td colspan="6">No hay proveedores registrados.</td></tr>
                }
              </tbody>
            </table>
            <div class="pie">{{ proveedores().length }} proveedores</div>
          </div>
        }
      </div>
    </section>
  `,
  styles: `
    .nombre { font-weight: 700; }
    .botones { white-space: nowrap; }
    tr.inactivo td { color: #888; }
    .error-campo { color: #b71c1c; }
    .casilla { flex-direction: row; align-items: center; }
    .casilla input { width: auto; }
    select { width: 100%; box-sizing: border-box; padding: 8px 10px; border-radius: 0; font: inherit; }
  `,
})
export class Proveedores implements OnInit {
  private readonly servicio = inject(ServicioProveedores);
  private readonly fb = inject(FormBuilder);

  /** Lista de proveedores mostrada en la tabla. */
  protected readonly proveedores = signal<Proveedor[]>([]);
  protected readonly cargando = signal(false);
  protected readonly mensaje = signal('');
  protected readonly error = signal('');

  /** Controla si se muestra el formulario y qué proveedor se edita (null = alta). */
  protected readonly mostrarFormulario = signal(false);
  protected readonly editandoId = signal<number | null>(null);

  /** Campo donde se acaba de rechazar un carácter no permitido (para avisar al instante). */
  protected readonly rechazo = signal<Campo | null>(null);

  /** Formulario reactivo con las validaciones de cada campo. */
  protected readonly formulario = this.fb.nonNullable.group({
    nombre: ['', [obligatorio, regla(/^.{2,150}$/), this.validarDuplicado('nombre')]],
    tipoIdentificacion: ['', [obligatorio]],
    identificacion: ['', [validarIdentificacion, this.validarDuplicado('identificacion')]],
    telefono: ['', [regla(/^(09\d{8}|0[2-7]\d{7})$/), this.validarDuplicado('telefono')]],
    correo: ['', [regla(/^[^\s@]+@[^\s@]+\.[A-Za-z]{2,}$/), this.validarDuplicado('correo')]],
    direccion: ['', [regla(/^.{5,250}$/)]],
    activo: [true],
  });

  constructor() {
    // Al cambiar el tipo de identificación se ajusta el número ya escrito.
    this.formulario.controls.tipoIdentificacion.valueChanges.subscribe(() => this.ajustarNumero());
  }

  /** Al abrir la pantalla se carga el listado. */
  ngOnInit(): void {
    this.cargar();
  }

  /** Comprueba que el valor no pertenezca a otro proveedor ya cargado en la lista. */
  private validarDuplicado(campo: 'nombre' | 'identificacion' | 'telefono' | 'correo'): ValidatorFn {
    return (control) => {
      const valor = (control.value ?? '').trim();
      if (!valor) return null;

      const actualId = this.editandoId();
      const ignorarCaso = campo === 'nombre' || campo === 'correo';
      const normalizado = ignorarCaso ? valor.toLowerCase() : valor;

      const repetido = this.proveedores().some((p) => {
        if (p.id === actualId) return false;
        const existente = (p[campo] ?? '').trim();
        if (!existente) return false;
        return (ignorarCaso ? existente.toLowerCase() : existente) === normalizado;
      });

      return repetido ? { duplicado: true } : null;
    };
  }

  /** Longitud de la identificación: 10 para cédula, 13 para RUC. */
  protected maximoIdentificacion(): number {
    return this.formulario.controls.tipoIdentificacion.value === 'CEDULA' ? 10 : 13;
  }

  /** Recorta el número si ya no cabe en el nuevo tipo y vuelve a validarlo. */
  private ajustarNumero(): void {
    const numero = this.formulario.controls.identificacion;
    numero.setValue(numero.value.slice(0, this.maximoIdentificacion()));

    if (numero.value) numero.markAsTouched();
  }

  /** Deja solo dígitos en el campo y avisa al instante si se intentó escribir otra cosa. */
  protected soloNumeros(campo: 'identificacion' | 'telefono', evento: Event, maximo: number): void {
    const entrada = evento.target as HTMLInputElement;
    const original = entrada.value;
    const limpio = original.replace(/\D/g, '').slice(0, maximo);

    this.formulario.controls[campo].setValue(limpio);
    this.rechazo.set(/\D/.test(original) ? campo : null);
  }

  /** Texto del aviso de un campo, o vacío si no hay que mostrarlo. */
  protected aviso(campo: Campo): string {
    // Carácter no permitido: se avisa en el momento, sin esperar a salir del campo.
    if (this.rechazo() === campo) {
      return 'No se permiten letras ni símbolos: escriba solo números.';
    }

    const control = this.formulario.controls[campo];

    if (control.valid) return '';

    if (control.errors?.['duplicado'] && (control.dirty || control.touched)) {
      const etiquetas: Record<string, string> = {
        nombre: 'ese nombre',
        identificacion: 'esa identificación',
        telefono: 'ese teléfono',
        correo: 'ese correo',
      };
      return `Ya existe un proveedor con ${etiquetas[campo]}.`;
    }

    if (!control.touched) return '';

    switch (campo) {
      case 'nombre':
        return 'Escriba el nombre o razón social (entre 2 y 150 caracteres).';
      case 'tipoIdentificacion':
        return 'Seleccione cédula o RUC.';
      case 'identificacion': {
        const errores = control.errors;
        const cedula = this.formulario.controls.tipoIdentificacion.value === 'CEDULA';

        if (errores?.['sinTipo']) return 'Primero elija el tipo de identificación.';
        if (errores?.['requerido']) return 'Escriba el número de identificación.';
        if (errores?.['longitud']) {
          return cedula ? 'La cédula debe tener 10 dígitos.' : 'El RUC debe tener 13 dígitos.';
        }
        return cedula ? 'El número de cédula no es válido.' : 'El número de RUC no es válido.';
      }
      case 'telefono':
        return 'Celular: 09 y 8 dígitos más. Fijo: 02 a 07 y 7 dígitos más.';
      case 'correo':
        return 'Escriba un correo válido.';
      case 'direccion':
        return 'La dirección debe tener entre 5 y 250 caracteres.';
    }
  }

  /** Pide la lista de proveedores a la API. */
  protected cargar(): void {
    this.cargando.set(true);
    this.servicio.listar().subscribe({
      next: lista => {
        this.proveedores.set(lista);
        this.cargando.set(false);
      },
      error: e => {
        this.cargando.set(false);
        this.mostrarError(e);
      },
    });
  }

  /** Abre el formulario vacío para registrar un proveedor nuevo. */
  protected nuevo(): void {
    this.limpiarAvisos();
    this.editandoId.set(null);
    this.formulario.reset(
      { nombre: '', tipoIdentificacion: '', identificacion: '', telefono: '', correo: '', direccion: '', activo: true },
      { emitEvent: false },
    );
    this.rechazo.set(null);
    this.mostrarFormulario.set(true);
  }

  /** Abre el formulario con los datos del proveedor elegido. */
  protected editar(p: Proveedor): void {
    this.limpiarAvisos();

    // El tipo se deduce de la longitud guardada: 13 dígitos = RUC, 10 = cédula.
    const tipo = p.identificacion.length === 13 ? 'RUC' : p.identificacion.length === 10 ? 'CEDULA' : '';

    this.editandoId.set(p.id);
    this.formulario.reset({
      nombre: p.nombre,
      tipoIdentificacion: tipo,
      identificacion: p.identificacion,
      telefono: p.telefono ?? '',
      correo: p.correo ?? '',
      direccion: p.direccion ?? '',
      activo: p.activo,
    }, { emitEvent: false });
    this.rechazo.set(null);
    this.mostrarFormulario.set(true);
  }

  /** Cierra el formulario sin guardar. */
  protected cancelar(): void {
    this.rechazo.set(null);
    this.mostrarFormulario.set(false);
  }

  /** Crea o actualiza el proveedor según el modo del formulario. */
  protected guardar(): void {
    this.limpiarAvisos();

    // No se envía nada si algún campo no cumple las validaciones.
    if (this.formulario.invalid) {
      this.formulario.markAllAsTouched();
      this.error.set('Revisa los campos del formulario.');
      return;
    }

    const id = this.editandoId();
    const v = this.formulario.getRawValue();

    // Los campos opcionales vacíos se envían como null.
    const datos: ProveedorEditable = {
      nombre: v.nombre.trim(),
      identificacion: v.identificacion.trim(),
      telefono: v.telefono.trim() || null,
      correo: v.correo.trim() || null,
      direccion: v.direccion.trim() || null,
      activo: v.activo,
    };

    const peticion: Observable<unknown> = id === null
      ? this.servicio.crear(datos)
      : this.servicio.actualizar(id, datos);

    peticion.subscribe({
      next: () => {
        this.mensaje.set(id === null ? 'Proveedor registrado.' : 'Proveedor actualizado.');
        this.mostrarFormulario.set(false);
        this.cargar();
      },
      error: e => this.mostrarError(e),
    });
  }

  /** Da de baja (lógica) al proveedor tras confirmar. */
  protected desactivar(p: Proveedor): void {
    if (!confirm(`¿Desactivar al proveedor "${p.nombre}"?`)) {
      return;
    }
    this.limpiarAvisos();
    this.servicio.desactivar(p.id).subscribe({
      next: () => {
        this.mensaje.set('Proveedor desactivado.');
        this.cargar();
      },
      error: e => this.mostrarError(e),
    });
  }

  /** Traduce el error HTTP a un mensaje comprensible. */
  private mostrarError(e: HttpErrorResponse): void {
    if (e.status === 400 && e.error?.errors) {
      // La API devuelve los mensajes de validación agrupados por campo.
      this.error.set(Object.values(e.error.errors as Record<string, string[]>).flat().join(' '));
    } else if (e.status === 400 && typeof e.error === 'string' && e.error.trim()) {
      this.error.set(e.error);
    } else if (e.status === 403) {
      this.error.set('No tienes permiso para realizar esta acción.');
    } else if (e.status === 409) {
      // La API devuelve el motivo como texto (dato único repetido).
      this.error.set(typeof e.error === 'string' ? e.error : 'Conflicto con un registro existente.');
    } else if (e.status === 0) {
      this.error.set('No se pudo conectar con la API. Verifica que esté en ejecución.');
    } else if (e.status !== 401) {
      // El 401 (sesión vencida) se maneja de forma global más adelante.
      this.error.set('Ocurrió un error inesperado. Intenta de nuevo.');
    }
  }

  private limpiarAvisos(): void {
    this.mensaje.set('');
    this.error.set('');
  }
}
