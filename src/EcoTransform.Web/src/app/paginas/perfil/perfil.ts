import { Component, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { FormBuilder, ReactiveFormsModule, ValidatorFn } from '@angular/forms';
import { ServicioAuth, URL_API } from '../../core/servicio-auth';

/** Datos de la propia cuenta, tal como los devuelve api/auth/perfil. */
interface DatosPerfil {
  nombre: string;
  apellidos: string | null;
  tipoIdentificacion: string | null;
  numeroIdentificacion: string | null;
  direccion: string | null;
  telefono: string | null;
  correo: string;
  rol: string;
  fechaRegistro: string;
  fotoPerfil: string | null;
}

/** Campos del formulario que muestran aviso de error. */
type Campo =
  | 'nombre'
  | 'apellidos'
  | 'tipoIdentificacion'
  | 'numeroIdentificacion'
  | 'direccion'
  | 'telefono'
  | 'correo';

/** Lado máximo (en píxeles) al que se reduce la foto antes de enviarla. */
const LADO_MAXIMO_FOTO = 256;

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

/** Número de identificación: solo dígitos, con la longitud y las reglas de su tipo. */
const validarNumero: ValidatorFn = (c) => {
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

/** Pantalla para consultar y editar el perfil del usuario que inició sesión. */
@Component({
  selector: 'app-perfil',
  imports: [DatePipe, ReactiveFormsModule],
  template: `
    <section class="pagina">
      <header class="encabezado">
        <h1>Mi perfil</h1>
      </header>

      <div class="cuerpo">
        @if (mensajeExito()) {
          <p class="exito">{{ mensajeExito() }}</p>
        }
        @if (error()) {
          <p class="error">{{ error() }}</p>
        }

        @if (perfil(); as p) {
          <div class="perfil">
            <div class="columna-foto">
              @if (vistaFoto(); as foto) {
                <img class="foto" [src]="foto" alt="Foto de perfil" />
              } @else {
                <div class="foto sin-foto">{{ p.nombre.charAt(0).toUpperCase() }}</div>
              }

              @if (editando()) {
                <label class="boton secundario">
                  Cambiar foto
                  <input type="file" accept="image/*" hidden (change)="elegirFoto($event)" />
                </label>
                @if (vistaFoto()) {
                  <button type="button" class="boton secundario" (click)="quitarFoto()">Quitar foto</button>
                }
              }
            </div>

            @if (!editando()) {
              <div class="ficha">
                <div class="dato"><span>Nombres</span>{{ p.nombre }}</div>
                <div class="dato"><span>Apellidos</span>{{ p.apellidos || 'Sin registrar' }}</div>
                <div class="dato"><span>Correo</span>{{ p.correo }}</div>
                <div class="dato"><span>Tipo de identificación</span>{{ p.tipoIdentificacion || 'Sin registrar' }}</div>
                <div class="dato"><span>Número de identificación</span>{{ p.numeroIdentificacion || 'Sin registrar' }}</div>
                <div class="dato"><span>Teléfono</span>{{ p.telefono || 'Sin registrar' }}</div>
                <div class="dato"><span>Dirección</span>{{ p.direccion || 'Sin registrar' }}</div>
                <div class="dato"><span>Rol</span>{{ p.rol }}</div>
                <div class="dato"><span>Registrado</span>{{ p.fechaRegistro | date: 'dd/MM/yyyy' }}</div>
                <div class="acciones">
                  <button type="button" class="boton" (click)="editar()">Editar perfil</button>
                </div>
              </div>
            } @else {
              <form class="ficha" [formGroup]="formulario" (ngSubmit)="guardar()" novalidate>
                <div class="dato">
                  <span>Nombres</span>
                  <input type="text" formControlName="nombre" maxlength="100"
                         (input)="soloLetras('nombre', $event)" (blur)="rechazo.set(null)" />
                  @if (aviso('nombre'); as m) { <small class="aviso">{{ m }}</small> }
                </div>
                <div class="dato">
                  <span>Apellidos</span>
                  <input type="text" formControlName="apellidos" maxlength="100"
                         (input)="soloLetras('apellidos', $event)" (blur)="rechazo.set(null)" />
                  @if (aviso('apellidos'); as m) { <small class="aviso">{{ m }}</small> }
                </div>
                <div class="dato">
                  <span>Correo</span>
                  <input type="email" formControlName="correo" maxlength="150" />
                  @if (aviso('correo'); as m) { <small class="aviso">{{ m }}</small> }
                </div>
                <div class="dato">
                  <span>Tipo de identificación</span>
                  <select formControlName="tipoIdentificacion">
                    <option value="">Seleccione</option>
                    <option value="CEDULA">Cédula</option>
                    <option value="RUC">RUC</option>
                  </select>
                  @if (aviso('tipoIdentificacion'); as m) { <small class="aviso">{{ m }}</small> }
                </div>
                <div class="dato">
                  <span>Número de identificación</span>
                  <input type="text" inputmode="numeric" formControlName="numeroIdentificacion"
                         [attr.maxlength]="maximoIdentificacion()"
                         (input)="soloNumeros('numeroIdentificacion', $event, maximoIdentificacion())"
                         (blur)="rechazo.set(null)" />
                  @if (formulario.controls.numeroIdentificacion.disabled) {
                    <small class="nota">La cédula o el RUC no se puede modificar.</small>
                  } @else if (aviso('numeroIdentificacion'); as m) {
                    <small class="aviso">{{ m }}</small>
                  }
                </div>
                <div class="dato">
                  <span>Teléfono (opcional)</span>
                  <input type="text" inputmode="numeric" formControlName="telefono" maxlength="10"
                         (input)="soloNumeros('telefono', $event, 10)" (blur)="rechazo.set(null)" />
                  @if (aviso('telefono'); as m) { <small class="aviso">{{ m }}</small> }
                </div>
                <div class="dato">
                  <span>Dirección</span>
                  <input type="text" formControlName="direccion" maxlength="200" />
                  @if (aviso('direccion'); as m) { <small class="aviso">{{ m }}</small> }
                </div>
                <div class="dato"><span>Rol</span>{{ p.rol }}</div>
                <div class="dato"><span>Registrado</span>{{ p.fechaRegistro | date: 'dd/MM/yyyy' }}</div>
                <div class="acciones">
                  <button type="submit" class="boton" [disabled]="guardando()">
                    {{ guardando() ? 'Guardando...' : 'Guardar cambios' }}
                  </button>
                  <button type="button" class="boton secundario" [disabled]="guardando()" (click)="cancelar()">
                    Cancelar
                  </button>
                </div>
              </form>
            }
          </div>
        }
      </div>
    </section>
  `,
  styles: `
    .perfil { display: flex; gap: 24px; align-items: flex-start; }
    .columna-foto { display: flex; flex-direction: column; gap: 10px; width: 160px; flex-shrink: 0; }
    .foto {
      width: 160px; height: 160px; object-fit: cover; border: 1px solid #dce5dd; border-radius: 0; background: #fff;
    }
    .sin-foto {
      display: flex; align-items: center; justify-content: center;
      font-size: 3.5rem; font-weight: 700; color: #5f6b62; background: #eef3ef;
    }
    .ficha {
      flex: 1; min-width: 0;
      display: grid; grid-template-columns: repeat(3, minmax(0, 1fr)); gap: 24px;
      padding: 28px 32px; background: #fff; border: 1px solid #dce5dd; border-radius: 0;
    }
    .dato { overflow-wrap: anywhere; }
    .dato span { display: block; margin-bottom: 6px; color: #5f6b62; font-size: .8rem; font-weight: 700; }
    .dato input, .dato select {
      width: 100%; box-sizing: border-box; padding: 8px 10px;
      border: 1px solid #c5d0c7; border-radius: 0; background: #fff; font: inherit;
    }
    .dato input:disabled, .dato select:disabled {
      background: #f3f6f4; color: #5f6b62; cursor: not-allowed;
    }
    .aviso { display: block; margin-top: 4px; color: #b3261e; font-size: .8rem; }
    .nota { display: block; margin-top: 4px; color: #5f6b62; font-size: .78rem; }
    .acciones { grid-column: 1 / -1; display: flex; gap: 12px; }
    .boton {
      padding: 9px 18px; border: 1px solid #2f6b45; border-radius: 0; background: #2f6b45;
      color: #fff; font: inherit; font-weight: 600; text-align: center; cursor: pointer;
    }
    .boton.secundario { background: #fff; color: #2f6b45; }
    .boton:disabled { opacity: .6; cursor: default; }
    .exito { margin: 0 0 16px; color: #2f6b45; font-weight: 600; }
    @media (max-width: 1100px) { .ficha { grid-template-columns: repeat(2, minmax(0, 1fr)); } }
    @media (max-width: 700px) {
      .perfil { flex-direction: column; }
      .ficha { grid-template-columns: 1fr; }
    }
  `,
})
export class Perfil {
  private readonly http = inject(HttpClient);
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(ServicioAuth);

  readonly perfil = signal<DatosPerfil | null>(null);
  readonly error = signal('');
  readonly mensajeExito = signal('');
  readonly editando = signal(false);
  readonly guardando = signal(false);

  /** Campo donde se acaba de rechazar un carácter no permitido (para avisar al instante). */
  readonly rechazo = signal<Campo | null>(null);

  /** Foto elegida en el formulario: null = sin cambios, '' = quitar, otro valor = foto nueva. */
  readonly fotoNueva = signal<string | null>(null);

  /** Foto que se muestra: la nueva si se eligió una, si no la guardada. */
  readonly vistaFoto = computed(() => {
    const nueva = this.fotoNueva();
    return nueva === null ? (this.perfil()?.fotoPerfil ?? null) : (nueva || null);
  });

  readonly formulario = this.fb.nonNullable.group({
    nombre: ['', [obligatorio, regla(/^(?=.{2,100}$)\p{L}+([ '\-]\p{L}+)*$/u)]],
    apellidos: ['', [obligatorio, regla(/^(?=.{2,100}$)\p{L}+([ '\-]\p{L}+)*$/u)]],
    tipoIdentificacion: ['', [obligatorio]],
    numeroIdentificacion: ['', [validarNumero]],
    direccion: ['', [obligatorio, regla(/^.{5,200}$/)]],
    telefono: ['', [regla(/^(09\d{8}|0[2-7]\d{7})$/)]],
    correo: ['', [obligatorio, regla(/^[^\s@]+@[^\s@]+\.[A-Za-z]{2,}$/)]],
  });

  constructor() {
    this.cargar();

    // Al cambiar el tipo de identificación se ajusta el número ya escrito.
    this.formulario.controls.tipoIdentificacion.valueChanges.subscribe(() => this.ajustarNumero());
  }

  /** Longitud del número de identificación: 10 para cédula, 13 para RUC. */
  maximoIdentificacion(): number {
    return this.formulario.controls.tipoIdentificacion.value === 'CEDULA' ? 10 : 13;
  }

  /** Recorta el número si ya no cabe en el nuevo tipo y vuelve a validarlo. */
  private ajustarNumero(): void {
    const numero = this.formulario.controls.numeroIdentificacion;
    numero.setValue(numero.value.slice(0, this.maximoIdentificacion()));

    if (numero.value) numero.markAsTouched();
  }

  /** Deja solo dígitos en el campo y avisa al instante si se intentó escribir otra cosa. */
  soloNumeros(campo: 'numeroIdentificacion' | 'telefono', evento: Event, maximo: number): void {
    const entrada = evento.target as HTMLInputElement;
    const original = entrada.value;
    const limpio = original.replace(/\D/g, '').slice(0, maximo);

    this.formulario.controls[campo].setValue(limpio);
    this.rechazo.set(/\D/.test(original) ? campo : null);
  }

  /** Deja solo letras, espacios, guion y apóstrofo, y avisa al instante si se intentó otra cosa. */
  soloLetras(campo: 'nombre' | 'apellidos', evento: Event): void {
    const entrada = evento.target as HTMLInputElement;
    const original = entrada.value;
    const limpio = original.replace(/[^\p{L} '\-]/gu, '');

    this.formulario.controls[campo].setValue(limpio);
    this.rechazo.set(limpio !== original ? campo : null);
  }

  /** Texto del aviso de un campo, o vacío si no hay que mostrarlo. */
  aviso(campo: Campo): string {
    // Carácter no permitido: se avisa en el momento, sin esperar a salir del campo.
    if (this.rechazo() === campo) {
      return campo === 'nombre' || campo === 'apellidos'
        ? 'No se permiten números ni símbolos: escriba solo letras.'
        : 'No se permiten letras ni símbolos: escriba solo números.';
    }

    const control = this.formulario.controls[campo];

    if (control.disabled || !control.touched || control.valid) return '';

    switch (campo) {
      case 'nombre':
        return 'Escriba nombres válidos (solo letras, mínimo 2).';
      case 'apellidos':
        return 'Escriba apellidos válidos (solo letras, mínimo 2).';
      case 'tipoIdentificacion':
        return 'Seleccione cédula o RUC.';
      case 'numeroIdentificacion': {
        const errores = control.errors;
        const cedula = this.formulario.controls.tipoIdentificacion.value === 'CEDULA';

        if (errores?.['sinTipo']) return 'Primero elija el tipo de identificación.';
        if (errores?.['requerido']) return 'Escriba el número de identificación.';
        if (errores?.['longitud']) {
          return cedula ? 'La cédula debe tener 10 dígitos.' : 'El RUC debe tener 13 dígitos.';
        }
        return cedula ? 'El número de cédula no es válido.' : 'El número de RUC no es válido.';
      }
      case 'direccion':
        return 'Escriba la dirección (entre 5 y 200 caracteres).';
      case 'telefono':
        return 'Celular: 09 y 8 dígitos más. Fijo: 02 a 07 y 7 dígitos más.';
      case 'correo':
        return 'Escriba un correo válido.';
    }
  }

  /** Pide el perfil a la API y deja la foto actualizada en el menú lateral. */
  private cargar(): void {
    this.http.get<DatosPerfil>(`${URL_API}/auth/perfil`).subscribe({
      next: (p) => {
        this.perfil.set({
          ...p,
          fechaRegistro: p.fechaRegistro.endsWith('Z') ? p.fechaRegistro : `${p.fechaRegistro}Z`,
        });
        this.auth.establecerFoto(p.fotoPerfil ?? null);
      },
      error: () => this.error.set('No se pudo cargar su perfil.'),
    });
  }

  /** Pasa a modo edición con los datos actuales en el formulario. */
  editar(): void {
    const p = this.perfil();
    if (!p) return;

    const numero = p.numeroIdentificacion?.trim() ?? '';
    const tipo = p.tipoIdentificacion?.trim()
      || (numero.length === 13 ? 'RUC' : numero.length === 10 ? 'CEDULA' : '');

    this.formulario.reset({
      nombre: p.nombre,
      apellidos: p.apellidos ?? '',
      tipoIdentificacion: tipo,
      numeroIdentificacion: numero,
      direccion: p.direccion ?? '',
      telefono: p.telefono ?? '',
      correo: p.correo,
    }, { emitEvent: false });

    // Si la cuenta ya tiene cédula o RUC registrado, no puede editarse desde el perfil.
    if (numero) {
      this.formulario.controls.numeroIdentificacion.disable({ emitEvent: false });
      if (tipo) {
        this.formulario.controls.tipoIdentificacion.disable({ emitEvent: false });
      } else {
        this.formulario.controls.tipoIdentificacion.enable({ emitEvent: false });
      }
    } else {
      this.formulario.controls.tipoIdentificacion.enable({ emitEvent: false });
      this.formulario.controls.numeroIdentificacion.enable({ emitEvent: false });
    }

    this.fotoNueva.set(null);
    this.rechazo.set(null);
    this.error.set('');
    this.mensajeExito.set('');
    this.editando.set(true);
  }

  /** Sale del modo edición sin guardar. */
  cancelar(): void {
    this.fotoNueva.set(null);
    this.rechazo.set(null);
    this.error.set('');
    this.editando.set(false);
  }

  /** Lee la imagen elegida y la reduce para que no supere el límite de la API. */
  elegirFoto(evento: Event): void {
    const entrada = evento.target as HTMLInputElement;
    const archivo = entrada.files?.[0];
    if (!archivo) return;

    this.error.set('');

    if (!archivo.type.startsWith('image/')) {
      this.error.set('El archivo seleccionado no es una imagen.');
      entrada.value = '';
      return;
    }

    const lector = new FileReader();
    lector.onload = () => {
      const imagen = new Image();
      imagen.onload = () => {
        const escala = Math.min(1, LADO_MAXIMO_FOTO / Math.max(imagen.width, imagen.height));
        const lienzo = document.createElement('canvas');
        lienzo.width = Math.round(imagen.width * escala);
        lienzo.height = Math.round(imagen.height * escala);

        const contexto = lienzo.getContext('2d');
        if (!contexto) return;

        // Fondo blanco para que las imágenes con transparencia no queden negras en JPEG.
        contexto.fillStyle = '#fff';
        contexto.fillRect(0, 0, lienzo.width, lienzo.height);
        contexto.drawImage(imagen, 0, 0, lienzo.width, lienzo.height);

        this.fotoNueva.set(lienzo.toDataURL('image/jpeg', 0.85));
      };
      imagen.onerror = () => this.error.set('El archivo seleccionado no es una imagen válida.');
      imagen.src = lector.result as string;
    };
    lector.readAsDataURL(archivo);
    entrada.value = '';
  }

  /** Marca la foto para quitarla al guardar. */
  quitarFoto(): void {
    this.fotoNueva.set('');
  }

  /** Envía los cambios a la API y vuelve a cargar el perfil. */
  guardar(): void {
    if (this.formulario.invalid) {
      this.formulario.markAllAsTouched();
      return;
    }

    this.guardando.set(true);
    this.error.set('');

    const cuerpo = { ...this.formulario.getRawValue(), fotoPerfil: this.fotoNueva() };

    this.http.put(`${URL_API}/auth/perfil`, cuerpo).subscribe({
      next: () => {
        this.guardando.set(false);
        this.editando.set(false);
        this.fotoNueva.set(null);
        this.mensajeExito.set('Sus datos se guardaron correctamente.');
        // Al recargar el perfil, el menú lateral recibe la foto actualizada.
        this.cargar();
      },
      error: (e) => {
        this.guardando.set(false);
        this.error.set(
          typeof e.error === 'string' && e.error ? e.error : 'No se pudieron guardar los cambios.',
        );
      },
    });
  }
}
