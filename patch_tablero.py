import re

with open('client/chess-client/src/styles/components/tablero.css', 'r') as f:
    css = f.read()

# Fix last move indicator to be a circle (inset 10%, 2px solid)
css = re.sub(
    r'\.s\.last::after \{[^\}]+\}',
    '.s.last::after {\n  content: "";\n  position: absolute;\n  inset: 10%;\n  border: 2px solid var(--t1);\n  border-radius: 50%;\n  pointer-events: none;\n}',
    css
)

# Fix coordinates contrast and font size
css = re.sub(
    r'\.s \.co \{[^\}]+\}',
    '.s .co {\n  position: absolute;\n  font: 700 10px var(--nd-font-mono);\n  color: var(--t3);\n  pointer-events: none;\n}',
    css
)

# Fix pieces .dt and .ln
css = re.sub(
    r'\.pc \.ln \{[^\}]+\}',
    '.pc .ln {\n  fill: none;\n}\n.pc.w .ln {\n  stroke: #000;\n}\n.pc.b .ln {\n  stroke: #fff;\n}',
    css
)

with open('client/chess-client/src/styles/components/tablero.css', 'w') as f:
    f.write(css)

