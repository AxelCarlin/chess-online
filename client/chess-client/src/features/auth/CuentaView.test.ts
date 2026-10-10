import { beforeEach, describe, expect, it, vi } from 'vitest'
import { mount } from '@vue/test-utils'
import { createPinia, setActivePinia } from 'pinia'
import CuentaView from './CuentaView.vue'
import { useSesionStore } from '@/shared/stores/sesion'
import { useI18n } from '@/shared/i18n'

const mockReplace = vi.fn()
vi.mock('vue-router', () => ({
  useRouter: () => ({
    replace: mockReplace,
  }),
}))

describe('CuentaView', () => {
  beforeEach(() => {
    setActivePinia(createPinia())
    vi.clearAllMocks()
    useI18n().setLocale('es')

    const sesion = useSesionStore()
    sesion.$patch({
      usuario: {
        id: 16601,
        nombre: 'AXEL CARLIN',
        correo: 'axel.c4rlin@gmail.com',
      },
      token: 'jwt-falso',
    })
  })

  it('renderiza la sección de identidad con monograma, nombre y correo', () => {
    const wrapper = mount(CuentaView)
    expect(wrapper.text()).toContain('AX')
    expect(wrapper.text()).toContain('AXEL CARLIN')
    expect(wrapper.text()).toContain('axel.c4rlin@gmail.com')
  })

  it('deshabilita el botón de actualizar contraseña si el formulario es inválido', async () => {
    const wrapper = mount(CuentaView)
    const btnSubmit = wrapper.find('button[type="submit"]')
    expect(btnSubmit.attributes('disabled')).toBeDefined()
  })

  it('habilita el botón de actualizar cuando las contraseñas cumplen todas las reglas', async () => {
    const wrapper = mount(CuentaView)
    const inputs = wrapper.findAll('input')

    await inputs[0].setValue('password123')
    await inputs[1].setValue('nuevaPass123')
    await inputs[2].setValue('nuevaPass123')

    const btnSubmit = wrapper.find('button[type="submit"]')
    expect(btnSubmit.attributes('disabled')).toBeUndefined()
  })

  it('llama a cambiarContrasena al enviar el formulario válido', async () => {
    const sesion = useSesionStore()
    vi.spyOn(sesion, 'cambiarContrasena').mockResolvedValueOnce()

    const wrapper = mount(CuentaView)
    const inputs = wrapper.findAll('input')

    await inputs[0].setValue('password123')
    await inputs[1].setValue('nuevaPass123')
    await inputs[2].setValue('nuevaPass123')

    await wrapper.find('form').trigger('submit')

    expect(sesion.cambiarContrasena).toHaveBeenCalledWith('password123', 'nuevaPass123')
  })

  it('muestra confirmación antes de cerrar sesión en todos los dispositivos', async () => {
    const sesion = useSesionStore()
    vi.spyOn(sesion, 'salirDeTodo').mockResolvedValueOnce()

    const wrapper = mount(CuentaView)
    
    // Al inicio no se ve el botón de confirmar
    expect(wrapper.text()).toContain('Cerrar en todos')
    
    // Hace clic en "Cerrar en todos" -> muestra "Cancelar" y "Confirmar"
    const btnCerrarTodos = wrapper.findAll('button').find((b) => b.text().includes('Cerrar en todos'))
    await btnCerrarTodos?.trigger('click')

    expect(wrapper.text()).toContain('Cancelar')
    expect(wrapper.text()).toContain('Confirmar')

    // Hace clic en "Confirmar"
    const btnConfirmar = wrapper.findAll('button').find((b) => b.text().includes('Confirmar'))
    await btnConfirmar?.trigger('click')

    expect(sesion.salirDeTodo).toHaveBeenCalled()
    expect(mockReplace).toHaveBeenCalledWith({ name: 'login' })
  })
})
