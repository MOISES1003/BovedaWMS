/** Base de la API. En desarrollo coincide con el perfil `http` de la Api (5016). */
export const apiBaseUrl: string =
  import.meta.env.VITE_API_URL ?? 'http://localhost:5016'
