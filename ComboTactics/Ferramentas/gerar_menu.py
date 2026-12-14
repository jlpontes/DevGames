"""Gera o fundo da tela inicial em pixel art: logo, os 9 personagens e uma arena ao entardecer.

Rodar a partir da pasta ComboTactics:

    python Ferramentas/gerar_menu.py

Saida em Assets/Sprites/Menu/menu.png (640x360). Substitui a ilustracao pintada
antiga, que destoava dos personagens: agora o menu usa os proprios sprites do
jogo, a fonte Pixelify Sans e a paleta de bronze do kit de UI.

A faixa de baixo (54 texels, 15% da tela) fica livre para os botoes.
O fundo vem de arte/gemini/menu_640.png quando existe (ver converter_gemini.py).
"""

import math
import os
import random
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFont

sys.path.insert(0, os.path.dirname(__file__))
from gerar_arenas import CONTORNO, rochedo, textura_chao  # noqa: E402
from pixel import (ALTURA, LARGURA, bandeira, contorno_de, cor, degrade, deslocar, mascara_elipse,  # noqa: E402
                   mascara_poligono, mascara_vazia, misturar, pintar, pixel, serra, tela)

SAIDA = os.environ.get("SAIDA_MENU", os.path.join("Assets", "Sprites", "Menu", "menu.png"))
FONTE = os.path.join("Assets", "UI", "Fontes", "PixelifySans.ttf")
SHEETS = os.path.join("Assets", "Sprites", "Personagens")
ICONES = os.path.join("Assets", "UI", "Sprites", "Icones")
CHAO = 214
Y_FUNDO = 272   # pes da fila de tras
Y_FRENTE = 302  # pes da fila da frente

# ordem na fila: os do fundo primeiro
FUNDO = [("TanqueAgua", 150, False), ("MagoPlanta", 236, False), ("MagoAgua", 404, True), ("TanquePlanta", 490, True)]
FRENTE = [("GuerreiroPlanta", 70, False), ("TanqueFogo", 168, False), ("MagoFogo", 320, False),
          ("GuerreiroAgua", 470, True), ("GuerreiroFogo", 570, True)]


def fundo():
    rng = random.Random(5)
    img = tela()
    degrade(img, 0, CHAO, ["#1a1028", "#2c1838", "#4a2440", "#7a3440", "#b45a3a", "#e08a44"])
    for _ in range(80):
        x, y = rng.randint(0, LARGURA - 1), rng.randint(0, 70)
        pixel(img, x, y, rng.choice(("#5a4a6a", "#8a7a9a", "#c4b4c4")))

    longe = mascara_poligono(serra(0, LARGURA, CHAO - 26, 22, 14, 6))
    pintar(img, longe, "#5a2a40", "#7a3a44", None, None)

    # muralha da arena com torres e arcos
    muro = mascara_poligono([(0, CHAO), (0, 168), (LARGURA, 168), (LARGURA, CHAO)])
    for x0, larg, topo in ((0, 44, 132), (150, 30, 150), (460, 30, 150), (596, 44, 132)):
        muro |= mascara_poligono([(x0, 170), (x0, topo), (x0 + larg, topo), (x0 + larg, 170)])
        for x in range(x0, x0 + larg, 8):
            muro |= mascara_poligono([(x, topo), (x, topo - 6), (x + 4, topo - 6), (x + 4, topo)])
    for x in range(0, LARGURA, 10):
        muro |= mascara_poligono([(x, 168), (x, 162), (x + 5, 162), (x + 5, 168)])
    pintar(img, muro, "#3a2430", "#5a3a3e", "#28181f", CONTORNO, textura="#30202a", semente=3, densidade=0.08)
    # fiadas de pedra e arcos escuros
    for y in range(174, CHAO, 7):
        for x in range(0, LARGURA):
            if muro[y, x] and img[y, x].sum() < 400:
                img[y, x] = misturar(img[y, x], "#1a0e16", 0.5)
    for x in range(20, LARGURA, 50):
        arco = mascara_elipse(x, 192, 10, 14) & (np.arange(ALTURA)[:, None] < CHAO)
        img[arco] = cor("#140a12")
        img[arco & ~deslocar(arco, 0, 1)] = cor("#0a0508")
    # tochas
    for x in (66, 186, 452, 572):
        for dy in range(8):
            pixel(img, x, 180 + dy, "#4a3020")
        for dx, dy, c in ((0, -1, "#f8c060"), (-1, -2, "#ee8424"), (1, -2, "#ee8424"), (0, -3, "#f8c060"),
                          (0, -4, "#c2401c"), (0, -2, "#ffffff")):
            pixel(img, x + dx, 180 + dy, c)

    # areia da arena
    degrade(img, CHAO, ALTURA, ["#8a6444", "#7a5838", "#6a4c32", "#5a402a"])
    img[CHAO] = cor(CONTORNO)
    img[CHAO + 1] = cor("#a87a50")
    textura_chao(img, rng, CHAO, "#9a7452", "#5a3e28", 120)
    rochedo(img, 4, 318, 80, 30, "#5a4a44", "#8a7666", "#34282a", 9)
    rochedo(img, 636, 318, 80, 30, "#5a4a44", "#8a7666", "#34282a", 10)
    bandeira(img, 118, 96, CHAO + 8, "#7a1c18", "#4a0e10", "#e8c870")
    bandeira(img, 520, 96, CHAO + 8, "#24508a", "#14305a", "#e8c870", olhando_esquerda=True)
    return img


def personagem(nome, espelhar):
    sheet = Image.open(os.path.join(SHEETS, nome + "_sheet.png")).convert("RGBA")
    quadro = sheet.crop((0, 0, 128, 128))
    return quadro.transpose(Image.FLIP_LEFT_RIGHT) if espelhar else quadro


def sombra(img, cx, cy, rx):
    m = mascara_elipse(cx, cy, rx, 3)
    ys, xs = np.nonzero(m)
    for i in range(len(ys)):
        img[ys[i], xs[i]] = misturar(img[ys[i], xs[i]], "#1a0e10", 0.45)


def escurecer(quadro, fator, tom):
    a = np.array(quadro).astype(float)
    t = np.array([int(tom[i:i + 2], 16) for i in (1, 3, 5)], dtype=float)
    a[..., :3] = a[..., :3] * (1 - fator) + t * fator
    return Image.fromarray(a.astype(np.uint8), "RGBA")


def logo(base):
    """COMBO / TACTICS em Pixelify Sans, sem anti-aliasing, com degrade de bronze e contorno."""
    w, h = LARGURA, 150
    camada = Image.new("L", (w, h), 0)
    d = ImageDraw.Draw(camada)
    d.fontmode = "1"
    grande = ImageFont.truetype(FONTE, 80)
    pequena = ImageFont.truetype(FONTE, 34)
    for texto, fonte, y in (("COMBO", grande, 4), ("TACTICS", pequena, 84)):
        caixa = d.textbbox((0, 0), texto, font=fonte)
        x = (w - (caixa[2] - caixa[0])) // 2 - caixa[0]
        d.text((x, y - caixa[1]), texto, font=fonte, fill=255)
    m = np.array(camada) > 127

    # degrade vertical por linha de cada palavra: ouro em cima, bronze embaixo
    cores = [cor(c) for c in ("#f6e6a8", "#e8c870", "#d4a640", "#966c24", "#603c24")]
    out = np.zeros((h, w, 4), dtype=np.uint8)
    linhas = np.nonzero(m.any(axis=1))[0]
    blocos = []
    inicio = linhas[0]
    for a, b in zip(linhas, linhas[1:]):
        if b != a + 1:
            blocos.append((inicio, a))
            inicio = b
    blocos.append((inicio, linhas[-1]))
    for y0, y1 in blocos:
        for y in range(y0, y1 + 1):
            p = (y - y0) / max(1, y1 - y0) * (len(cores) - 1)
            i = min(int(p), len(cores) - 2)
            f = p - i
            for x in np.nonzero(m[y])[0]:
                c = cores[i + 1] if f > ((x + y) % 2) * 0.5 + 0.25 else cores[i]
                out[y, x, :3] = c
                out[y, x, 3] = 255
    # brilho de 1 texel em cima de cada traco
    topo = m & ~np.roll(m, 1, axis=0)
    out[topo, :3] = cor("#fff8dc")
    # contorno grosso (2 texels) e sombra projetada
    c1 = np.zeros_like(m)
    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, -1), (1, -1), (-1, 1)):
        c1 |= np.roll(np.roll(m, dy, axis=0), dx, axis=1)
    c1 &= ~m
    c2 = np.zeros_like(m)
    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        c2 |= np.roll(np.roll(m | c1, dy, axis=0), dx, axis=1)
    c2 &= ~(m | c1)
    sombra_proj = np.roll(np.roll(m | c1 | c2, 3, axis=0), 2, axis=1) & ~(m | c1 | c2)
    out[sombra_proj] = (13, 11, 16, 150)
    out[c2] = (60, 32, 20, 255)
    out[c1] = (13, 11, 16, 255)

    im = Image.fromarray(out, "RGBA")
    base.alpha_composite(im, (0, 2))
    # os tres elementos lado a lado, embaixo de TACTICS
    y_icone = blocos[-1][1] + 2 + 8
    for i, nome in enumerate(("Fogo", "Planta", "Agua")):
        icone = Image.open(os.path.join(ICONES, "Icone_" + nome + ".png")).convert("RGBA").resize((32, 32), 0)
        base.alpha_composite(icone, (LARGURA // 2 - 56 + i * 40, y_icone))
    return base


FUNDO_GEMINI = os.path.join("..", "arte", "gemini", "menu_640.png")


def main():
    # o fundo vem do Gemini (convertido por converter_gemini.py); sem ele, desenha o fundo por codigo
    if os.path.exists(FUNDO_GEMINI):
        img = np.array(Image.open(FUNDO_GEMINI).convert("RGB"))
    else:
        img = fundo()
    for nome, x, esp in FUNDO:
        sombra(img, x, Y_FUNDO, 26)
    for nome, x, esp in FRENTE:
        sombra(img, x, Y_FRENTE, 30)
    base = Image.fromarray(img, "RGB").convert("RGBA")
    # fila de tras, um pouco apagada pela distancia
    for nome, x, esp in FUNDO:
        q = escurecer(personagem(nome, esp), 0.28, "#3a2030")
        base.alpha_composite(q, (x - 64, Y_FUNDO - 120))
    for nome, x, esp in FRENTE:
        base.alpha_composite(personagem(nome, esp), (x - 64, Y_FRENTE - 120))
    base = logo(base)
    base.convert("RGB").save(SAIDA)
    print("ok", SAIDA)


if __name__ == "__main__":
    main()
