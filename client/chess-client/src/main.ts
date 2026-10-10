import { createApp } from 'vue'
import { createPinia } from 'pinia'
import './styles/index.css'
import App from './App.vue'
import { router } from './app/router'
import { useTemaStore } from './shared/stores/tema'
import { useSesionStore } from './shared/stores/sesion'

const app = createApp(App)

app.use(createPinia())

// El tema se aplica antes del montaje para que el primer pintado ya sea el
// correcto (evita el destello claro→oscuro).
useTemaStore().aplicar()

// Restaura la sesión antes de montar: si el token ya no vale, el 401 limpia
// el estado y el guard manda a /login sin mostrar contenido protegido.
const sesion = useSesionStore()
if (sesion.token) await sesion.cargarPerfil()

app.use(router)
app.mount('#app')
