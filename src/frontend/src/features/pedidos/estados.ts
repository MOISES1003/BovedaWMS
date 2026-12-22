/** Estados del pedido en el orden del ciclo de vida (docs/business). */
export const ESTADOS_PEDIDO = [
  'Registrado',
  'Validado',
  'En preparación',
  'Preparado',
  'Asignado a transportista',
  'Recogido',
  'En ruta',
  'Entregado',
  'Cancelado',
  'Devuelto',
] as const
