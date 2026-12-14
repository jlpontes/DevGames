"""Converte as artes geradas no Gemini (arte/gemini/*.jpg, 2720x1530) para a grade do jogo.

Rodar a partir da pasta ComboTactics:

    python Ferramentas/converter_gemini.py

Cada imagem e reduzida para 640x360 (um texel por pixel, a mesma densidade dos
personagens na Pixel Perfect Camera) e quantizada numa paleta curta, sem dither,
para tirar o borrado do JPEG e deixar os pixels duros como nas sheets.

Saida:
- Assets/Sprites/Arenas/{Vulcao,Mar,floresta,Lua}.png
- Assets/Sprites/Menu/menu.png (o fundo; gerar_menu.py poe os personagens e o logo por cima)
"""

import os
import sys

from PIL import Image, ImageFilter

FONTES = os.path.join("..", "arte", "gemini")
ARENAS = os.path.join("Assets", "Sprites", "Arenas")
LARGURA, ALTURA = 640, 360
CORES = 48

SAIDAS = {
    "vulcao.jpg": os.path.join(ARENAS, "Vulcao.png"),
    "mar.jpg": os.path.join(ARENAS, "Mar.png"),
    "floresta.jpg": os.path.join(ARENAS, "floresta.png"),
    "lua.jpg": os.path.join(ARENAS, "Lua.png"),
}


def converter(caminho, cores=CORES):
    im = Image.open(caminho).convert("RGB")
    # tira o ruido do JPEG antes de reduzir, para nao virar sujeira de pixel
    im = im.filter(ImageFilter.MedianFilter(3))
    im = im.resize((LARGURA, ALTURA), Image.BOX)
    return im.quantize(colors=cores, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE).convert("RGB")


def main():
    for fonte, saida in SAIDAS.items():
        converter(os.path.join(FONTES, fonte)).save(saida)
        print("ok", saida)
    destino_menu = os.environ.get("SAIDA_FUNDO_MENU", os.path.join("..", "arte", "gemini", "menu_640.png"))
    converter(os.path.join(FONTES, "menu.jpg")).save(destino_menu)
    print("ok", destino_menu)


if __name__ == "__main__":
    sys.exit(main())
