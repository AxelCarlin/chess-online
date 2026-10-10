import re

with open('client/chess-client/src/features/historial/ReplayView.vue', 'r') as f:
    content = f.read()

content = content.replace("{{ nombreColor(replay.colorDelUsuario === 'White' ? 'w' : 'b', t) }}", "{{ replay.colorDelUsuario === 'White' ? t('partida.blancas') : t('partida.negras') }}")
content = content.replace("{{ textoResultado.length ? textoResultado.join(' · ') : replay.estado }}", "{{ replay.estado === 'Finished' ? t('historial.completada') : replay.estado }}")
# Ensure the button doesn't have both btn--fantasma and routerlink underline if it has it
# The class is "btn btn--sm btn--fantasma mono" or "btn btn--fantasma"
content = re.sub(r'class="btn btn--sm btn--fantasma mono"', 'class="btn mono" style="text-decoration: none;"', content)
content = re.sub(r'class="btn btn--fantasma"', 'class="btn btn--fantasma" style="text-decoration: none;"', content)

with open('client/chess-client/src/features/historial/ReplayView.vue', 'w') as f:
    f.write(content)

