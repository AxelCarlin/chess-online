import re

with open('client/chess-client/src/features/historial/ReplayView.vue', 'r') as f:
    content = f.read()

# Fix layout CSS
content = re.sub(
    r'\.replay-layout \{[^\}]+\}',
    '.replay-layout {\n  display: flex;\n  flex-wrap: wrap;\n  gap: var(--nd-space-5);\n  justify-content: center;\n  align-items: stretch;\n}',
    content
)
content = re.sub(
    r'\.replay-tablero-col \{[^\}]+\}',
    '.replay-tablero-col {\n  flex: 0 0 auto;\n  display: flex;\n  flex-direction: column;\n  gap: var(--nd-space-4);\n  width: min(90vw, 560px);\n}',
    content
)
content = re.sub(
    r'\.replay-panel-col \{[^\}]+\}',
    '.replay-panel-col {\n  flex: 1 1 340px;\n  max-width: 500px;\n  display: flex;\n  flex-direction: column;\n  gap: var(--nd-space-4);\n}',
    content
)

# Fix title margin and style
content = re.sub(
    r'\.replay-cab \{',
    '.replay-cab {\n  margin-bottom: var(--nd-space-4);',
    content
)

# Fix overall spacing
content = re.sub(
    r'\.replay-view \{[^\}]+\}',
    '.replay-view {\n  display: flex;\n  flex-direction: column;\n  gap: var(--nd-space-5);\n  max-width: 1040px;\n  margin: 0 auto;\n  padding: var(--nd-space-5);\n}',
    content
)

with open('client/chess-client/src/features/historial/ReplayView.vue', 'w') as f:
    f.write(content)

