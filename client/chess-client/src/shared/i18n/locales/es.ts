// Diccionario español. Es la fuente de verdad de las claves: `ClaveI18n`
// se deriva de este objeto y `en.ts` está tipado contra él, así que una
// clave nueva sin traducción rompe el typecheck.
export const es = {
  'app.nombre': 'ajedrez',
  'app.tagline': 'Partidas en línea en tiempo real',

  'nav.sala': 'sala',
  'nav.partida': 'partida',
  'nav.historial': 'historial',
  'nav.perfil': 'perfil',
  'nav.ranking': 'ranking',
  'nav.entrar': 'entrar',
  'nav.cuenta': 'cuenta',

  'ui.idioma': 'IDIOMA',
  'ui.modo': 'MODO',
  'ui.modo.claro': 'claro',
  'ui.modo.oscuro': 'oscuro',
  'ui.cargando': 'CARGANDO',
  'ui.error': 'ERROR',
  'ui.reintentar': 'Reintentar',
  'ui.enConstruccion': 'EN CONSTRUCCIÓN',

  'sala.etiqueta': 'SALA',
  'sala.titulo': 'sala',
  'sala.descripcion': 'Busca una partida o reta a un jugador.',
  'sala.pronto': 'El emparejamiento llega en el hito H2.',
  'sala.bienvenida': 'hola, {nombre}',

  'auth.etiqueta': 'CUENTA',
  'auth.titulo': 'entrar',
  'auth.tabs.entrar': 'Entrar',
  'auth.tabs.registro': 'Crear cuenta',
  'auth.nombre': 'Nombre (2–100)',
  'auth.correo': 'Correo',
  'auth.contrasena': 'Contraseña (8–128)',
  'auth.entrar': 'Entrar',
  'auth.registrar': 'Crear cuenta',
  'auth.error.generico': 'No se pudo completar la operación.',

  'cuenta.etiqueta': 'CUENTA',
  'cuenta.titulo': 'cuenta',
  'cuenta.sesion': 'SESIÓN',
  'cuenta.cambiar': 'CAMBIAR CONTRASEÑA',
  'cuenta.actual': 'Contraseña actual',
  'cuenta.nueva': 'Contraseña nueva (8–128)',
  'cuenta.guardar': 'Actualizar contraseña',
  'cuenta.confirmar': 'Repite la contraseña',
  'cuenta.noCoinciden': 'Las contraseñas no coinciden.',
  'cuenta.okCambio': 'Contraseña actualizada en este dispositivo.',
  'cuenta.sesiones': 'SESIONES',
  'cuenta.cerrarSesion': 'Cerrar sesión',
  'cuenta.cerrarTodo': 'Cerrar todas las sesiones',
  'cuenta.cerrarTodoAviso': 'Cierra la sesión en todos los dispositivos.',
} as const

export type ClaveI18n = keyof typeof es
