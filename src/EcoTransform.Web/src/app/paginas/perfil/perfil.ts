import { Component, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { URL_API } from '../../core/servicio-auth';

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
}

/** Pantalla de consulta del perfil del usuario que inició sesión. */
@Component({
  selector: 'app-perfil',
  imports: [DatePipe],
  template: `
    <section class="pagina">
      <header class="encabezado">
        <h1>Mi perfil</h1>
      </header>

      <div class="cuerpo">
        @if (error()) {
          <p class="error">{{ error() }}</p>
        }

        @if (perfil(); as p) {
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
          </div>
        }
      </div>
    </section>
  `,
  styles: `
    .ficha {
      display: grid; grid-template-columns: repeat(3, minmax(0, 1fr)); gap: 24px;
      padding: 28px 32px; background: #fff; border: 1px solid #dce5dd; border-radius: 0;
    }
    .dato { overflow-wrap: anywhere; }
    .dato span { display: block; margin-bottom: 6px; color: #5f6b62; font-size: .8rem; font-weight: 700; }
    @media (max-width: 1100px) { .ficha { grid-template-columns: repeat(2, minmax(0, 1fr)); } }
    @media (max-width: 700px) { .ficha { grid-template-columns: 1fr; } }
  `,
})
export class Perfil {
  private readonly http = inject(HttpClient);

  readonly perfil = signal<DatosPerfil | null>(null);
  readonly error = signal('');

  constructor() {
    this.http.get<DatosPerfil>(`${URL_API}/auth/perfil`).subscribe({
      next: (p) => this.perfil.set({
        ...p,
        fechaRegistro: p.fechaRegistro.endsWith('Z') ? p.fechaRegistro : `${p.fechaRegistro}Z`,
      }),
      error: () => this.error.set('No se pudo cargar su perfil.'),
    });
  }
}