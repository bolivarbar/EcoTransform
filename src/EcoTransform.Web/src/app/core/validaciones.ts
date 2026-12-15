/** Mismas reglas que Services/Validaciones.cs, para avisar mientras se llena el formulario. */

/** Comprueba la provincia y el dígito verificador (módulo 10) de una cédula. */
function esCedulaValida(cedula: string): boolean {
  if (!/^\d{10}$/.test(cedula) || !esProvinciaValida(cedula)) {
    return false;
  }

  let suma = 0;

  for (let i = 0; i < 9; i++) {
    const valor = Number(cedula[i]) * (i % 2 === 0 ? 2 : 1);
    suma += valor > 9 ? valor - 9 : valor;
  }

  return (10 - (suma % 10)) % 10 === Number(cedula[9]);
}

/** RUC de persona natural, entidad pública (6) o sociedad privada (9). */
function esRucValido(ruc: string): boolean {
  if (!/^\d{13}$/.test(ruc) || !esProvinciaValida(ruc)) {
    return false;
  }

  if (esCedulaValida(ruc.slice(0, 10))) {
    return ruc.slice(10) !== '000';
  }

  if (ruc[2] === '6') {
    return ruc.slice(9) !== '0000';
  }

  return ruc[2] === '9' && ruc.slice(10) !== '000';
}

/** Los dos primeros dígitos son la provincia: 01 a 24, o 30. */
function esProvinciaValida(numero: string): boolean {
  const provincia = Number(numero.slice(0, 2));
  return (provincia >= 1 && provincia <= 24) || provincia === 30;
}

/** Devuelve el aviso del campo, o un texto vacío si está correcto. */
export function errorCampo(campo: string, valor: string, tipo = 'CEDULA'): string {
  const texto = valor.trim();

  // El teléfono es el único campo opcional.
  if (campo === 'telefono') {
    return !texto || /^(09\d{8}|0[2-7]\d{7})$/.test(texto)
      ? ''
      : 'Escriba un celular (09…, 10 dígitos) o un fijo (02 a 07…, 9 dígitos).';
  }

  if (!texto) {
    return 'Este campo es obligatorio.';
  }

  switch (campo) {
    case 'nombre':
    case 'apellidos':
      return texto.length >= 2 && /^\p{L}+([ '\-]\p{L}+)*$/u.test(texto)
        ? '' : 'Solo letras, mínimo 2.';

    case 'numeroIdentificacion':
      if (!/^\d+$/.test(texto)) return 'Solo se permiten números.';

      if (tipo === 'RUC') {
        if (texto.length !== 13) return 'El RUC debe tener 13 dígitos.';
        return esRucValido(texto) ? '' : 'El número de RUC no es válido.';
      }

      if (texto.length !== 10) return 'La cédula debe tener 10 dígitos.';
      return esCedulaValida(texto) ? '' : 'El número de cédula no es válido.';

    case 'direccion':
      return texto.length >= 5 ? '' : 'Mínimo 5 caracteres.';

    case 'correo':
      return /^[\w%+-]+(\.[\w%+-]+)*@([A-Za-z0-9]([A-Za-z0-9-]*[A-Za-z0-9])?\.)+[A-Za-z]{2,}$/.test(texto)
        ? '' : 'Correo no válido. Ejemplo: nombre@dominio.com';

    default:
      return '';
  }
}
