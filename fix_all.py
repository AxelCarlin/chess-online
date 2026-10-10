import re

with open('client/chess-client/src/features/perfil/PerfilView.vue', 'r') as f:
    content = f.read()

# Fix formatearFecha (just replace its usages and definition)
content = re.sub(r'function formatearFecha\(iso: string \| null\): string \{.*?\n\}\n', '', content, flags=re.DOTALL)

with open('client/chess-client/src/features/perfil/PerfilView.vue', 'w') as f:
    f.write(content)

