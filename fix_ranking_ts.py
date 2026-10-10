import re

with open('client/chess-client/src/features/ranking/RankingView.vue', 'r') as f:
    content = f.read()

content = re.sub(r'const posicionActualPropia = computed\(\(\) => \{[^\}]+\}\)', '', content, flags=re.DOTALL)

with open('client/chess-client/src/features/ranking/RankingView.vue', 'w') as f:
    f.write(content)

