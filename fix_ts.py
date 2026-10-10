import re

with open('client/chess-client/src/features/historial/ReplayView.vue', 'r') as f:
    content = f.read()

# Restore nombreColor and textoResultado usage in template
content = content.replace("{{ replay.colorDelUsuario === 'White' ? t('partida.blancas') : t('partida.negras') }}", "{{ nombreColor(replay.colorDelUsuario === 'White' ? 'w' : 'b', t) }}")
content = content.replace("{{ replay.estado === 'Finished' ? t('historial.completada') : replay.estado }}", "{{ textoResultado.length ? textoResultado.join(' · ') : replay.estado }}")

with open('client/chess-client/src/features/historial/ReplayView.vue', 'w') as f:
    f.write(content)

