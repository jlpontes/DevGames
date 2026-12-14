# Escopo do Combo Tactics até a entrega

O jogo já tem 9 personagens (5 animações cada), itens, loja, progressão, 4 arenas com efeito e a defesa por tempo. É mais do que o tempo da disciplina consegue polir, e cada parte recebeu só um pouco de acabamento. A proposta é **congelar o escopo** e gastar o tempo restante só em acabamento do que já existe.

## O que fica congelado (nada novo entra)

- **Modo História:** fora desta versão. O botão saiu do menu (não aparece mais "Em breve").
- **Personagens, itens e arenas:** nenhum novo. Os 9 personagens e as 4 arenas ficam como estão.
- **Regras de batalha:** só correção de bug e ajuste de número. Nada de mecânica nova.

## Onde gastar o tempo (em ordem)

1. **A luta 1 contra 1.** É o que o professor e quem testa veem primeiro. Ver no navegador uma partida inteira e anotar todo momento sem resposta visual (golpe sem impacto, texto sobreposto, espera sem motivo).
2. **Coerência visual.** Todo fundo novo segue as arenas atuais (gerador em `ComboTactics/Ferramentas/gerar_arenas.py`): pixel art em 640x360, contorno escuro de 1 texel, luz de cima. Nada de ilustração pintada ou vetor chapado.
3. **Versão web.** Testar em 1366x768, 1024x768 e no celular deitado antes de cada entrega. O build publicado é o que conta.
4. **Seleção e Loja.** Só ajuste visual, sem tela nova.

## Se faltar tempo, o que cortar primeiro

| Corte | Ganho | Custo |
| --- | --- | --- |
| Tirar a Loja e a evolução de atributos do menu (os itens viram um kit fixo por partida) | Uma tela e um sistema a menos para polir e testar | Perde a progressão entre partidas |
| Trocar de arena só no início (sem mudar nas rodadas 4, 7 e 10) | Menos texto e menos casos de balanceamento | A partida fica mais previsível |

A defesa por tempo **não** deve ser cortada: é ela que dá ritmo ao turno e diferencia o jogo.
