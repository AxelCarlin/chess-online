import { beforeEach, describe, expect, it } from 'vitest'
import { mount } from '@vue/test-utils'
import App from './App.vue'
import { createPinia, setActivePinia } from 'pinia'
import { useSesionStore } from '@/shared/stores/sesion'
import { useI18n } from '@/shared/i18n'

describe('App.vue', () => {
  beforeEach(() => {
    setActivePinia(createPinia())
    useI18n().setLocale('es')
  })

  it('no muestra el shell cuando no hay sesión activa', () => {
    const wrapper = mount(App, {
      global: {
        stubs: {
          RouterView: { template: '<div class="login-stub">Login</div>' },
          RouterLink: true,
        },
      },
    })

    expect(wrapper.find('.app-shell').exists()).toBe(false)
    expect(wrapper.find('.login-stub').exists()).toBe(true)
  })

  it('muestra el shell con navegación completa en sesión activa y conmuta el cajón móvil', async () => {
    const sesion = useSesionStore()
    sesion.token = 'fake-token'
    sesion.usuario = { id: 1, nombre: 'Test', correo: 'test@example.com' }

    const wrapper = mount(App, {
      global: {
        stubs: {
          RouterView: { template: '<div class="content-stub">Contenido</div>' },
          RouterLink: { template: '<a><slot /></a>' },
          IdiomaToggle: { template: '<div />' },
          TemaToggle: { template: '<div />' },
        },
      },
    })

    expect(wrapper.find('.app-shell').exists()).toBe(true)
    expect(wrapper.find('.sb').exists()).toBe(true)

    // Botón de menú para móvil
    const botonMenu = wrapper.find('.app-topbar .btn-icon')
    expect(botonMenu.exists()).toBe(true)
    expect(botonMenu.attributes('aria-expanded')).toBe('false')

    // Al hacer click, abre el drawer
    await botonMenu.trigger('click')
    expect(botonMenu.attributes('aria-expanded')).toBe('true')
    expect(wrapper.find('.sb--drawer').exists()).toBe(true)
    expect(wrapper.find('.scrim').exists()).toBe(true)

    // Al hacer click en scrim, se cierra
    await wrapper.find('.scrim').trigger('click')
    expect(wrapper.find('.sb--drawer').exists()).toBe(false)
  })
})
