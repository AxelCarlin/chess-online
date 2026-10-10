import re

with open('client/chess-client/src/features/ranking/RankingView.vue', 'r') as f:
    content = f.read()

seg_button = """    <div class="ranking-categorias">
      <div class="seg" role="radiogroup">
        <button
          class="seg-btn"
          :class="{ 'seg-btn--on': categoria === 'elo' }"
          type="button"
          @click="categoria = 'elo'"
          role="radio"
          :aria-checked="categoria === 'elo'"
        >
          ELO
        </button>
      </div>
    </div>"""

label_only = """    <div class="ranking-filtros mono text-t3 text-sm" style="margin-bottom: var(--nd-space-2);">
      {{ t('ranking.orden') }}: <span class="font-bold text-t1">ELO</span>
    </div>"""

content = content.replace(seg_button, label_only)
content = content.replace("class=\"mono text-t2\"", "class=\"mono text-t3\"") # Update row name color to be muted grey

with open('client/chess-client/src/features/ranking/RankingView.vue', 'w') as f:
    f.write(content)

