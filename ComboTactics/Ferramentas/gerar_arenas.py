"""Gera os fundos das 4 arenas em pixel art, no estilo dos personagens.

As arenas em uso hoje vem do Gemini (ver converter_gemini.py); este gerador fica
como alternativa e para testar a composicao.

Rodar a partir da pasta ComboTactics:

    python Ferramentas/gerar_arenas.py

Saida em Assets/Sprites/Arenas (640x360, um texel por pixel, mesma densidade dos
personagens na Pixel Perfect Camera). As arenas antigas eram chapadas; estas
usam o mesmo vocabulario das sheets: contorno escuro, luz de cima, sombra
embaixo e textura salpicada.

Composicao (combina com ControladorBatalha e a cena Batalha):
- os lutadores pisam em y=290, x=104 (Jogador 1) e x=536 (Jogador 2);
- a faixa de cima (y < 72) fica sob os paineis dos jogadores;
- o centro de cima (x 230..410, y < 70) fica sob o texto da rodada: nada claro ali;
- sol e lua ficam no meio, abaixo do texto, entre os dois lutadores.
"""

import math
import os
import random
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(__file__))
from pixel import (ALTURA, LARGURA, bandeira, contorno_de, cor, degrade, deslocar, mancha_chao,  # noqa: E402
                   mascara_elipse, mascara_poligono, mascara_vazia, misturar, pedra, pintar, pixel, salvar,
                   serra, tela, tufo)

SAIDA = os.path.join("Assets", "Sprites", "Arenas")
HORIZONTE = 196
PES = 290
X_JOGADORES = (104, 536)
CONTORNO = "#0d0b10"


def chao_em_perspectiva(img, y0, cores, semente, linhas_cor=None, faixas=None):
    """Chao com degrade e faixas horizontais que se afastam para baixo (perspectiva)."""
    degrade(img, y0, ALTURA, cores)
    if linhas_cor:
        y = y0 + 3
        passo = 3
        while y < ALTURA:
            img[y, :] = misturar(img[y, 0], cor(linhas_cor), 0.35)
            passo += 1
            y += passo


def textura_chao(img, rng, y0, clara, escura, n=90):
    """Manchas de duas cores em xadrez (dither 50%) para o chao nao ficar chapado."""
    for _ in range(n):
        y = rng.randint(y0 + 2, ALTURA - 1)
        x = rng.randint(0, LARGURA - 1)
        escala = 0.5 + (y - y0) / (ALTURA - y0) * 1.5
        rx, ry = int(rng.randint(6, 18) * escala), int(rng.randint(2, 4) * escala)
        m = mascara_elipse(x, y, rx, ry)
        m &= np.arange(ALTURA)[:, None] > y0 + 1
        yy, xx = np.nonzero(m)
        xadrez = (yy + xx) % 2 == 0
        c = cor(clara if rng.random() < 0.5 else escura)
        img[yy[xadrez], xx[xadrez]] = c


def rochedo(img, x, y, largura, altura, base, luz, sombra, semente, detalhe=None):
    """Pedra grande de primeiro plano, cortada pela borda da tela."""
    rng = random.Random(semente)
    pts = [(x - largura // 2, y + altura)]
    n = 7
    for i in range(n + 1):
        t = i / n
        px = x - largura // 2 + int(largura * t)
        py = y + int(altura * (1 - math.sin(t * math.pi)) * 0.8) - rng.randint(0, altura // 4)
        pts.append((px, py))
    pts.append((x + largura // 2, y + altura))
    m = mascara_poligono(pts)
    pintar(img, m, base, luz, sombra, CONTORNO, textura=detalhe or sombra, semente=semente, densidade=0.06,
           luz_larga=2)
    # face de sombra do lado direito
    lado = m & mascara_poligono([(x + largura // 6, y - altura), (x + largura, y - altura),
                                 (x + largura, y + altura * 2), (x + largura // 6, y + altura * 2)])
    yy, xx = np.nonzero(lado & ~contorno_de(~m))
    xadrez = (yy + xx) % 2 == 0
    img[yy[xadrez], xx[xadrez]] = cor(sombra)
    return m


def pedras_espalhadas(img, rng, n, y0, y1, paleta, evitar=()):
    base, luz, sombra = paleta
    for i in range(n):
        y = rng.randint(y0, y1)
        x = rng.randint(4, LARGURA - 5)
        if any(abs(x - ex) < er and abs(y - ey) < 16 for ex, ey, er in evitar):
            continue
        escala = 0.4 + (y - y0) / max(1, (y1 - y0)) * 1.2
        rx = max(2, int((2 + rng.random() * 4) * escala))
        ry = max(1, int(rx * 0.6))
        pedra(img, x, y, rx, ry, base, luz, sombra, CONTORNO, semente=rng.randint(0, 9999))


def bandeiras(img, pano, pano_escuro, simbolo):
    bandeira(img, 22, 118, HORIZONTE + 14, pano, pano_escuro, simbolo)
    bandeira(img, LARGURA - 24, 118, HORIZONTE + 14, pano, pano_escuro, simbolo, olhando_esquerda=True)


def manchas(img, anel, dentro, luz):
    for x in X_JOGADORES:
        mancha_chao(img, x, PES, 66, 13, anel, dentro, luz, CONTORNO)


def nuvem(img, cx, cy, largura, base, luz, sombra, semente):
    rng = random.Random(semente)
    m = mascara_elipse(cx, cy, largura // 2, 4)
    x = cx - largura // 2 + 6
    while x < cx + largura // 2 - 4:
        meio = 1 - abs(x - cx) / (largura / 2 + 1)
        r = int(4 + 10 * meio + rng.randint(0, 3))
        m |= mascara_elipse(x, cy - r * 0.5, r, r * 0.8)
        x += rng.randint(6, 10)
    m &= ~(np.arange(ALTURA)[:, None] > cy + 3)
    pintar(img, m, base, luz, sombra, None)
    img[m & ~deslocar(m, 0, -2)] = cor(sombra)
    img[contorno_de(m) & (np.arange(ALTURA)[:, None] > cy - 2)] = misturar(sombra, "#000000", 0.2)


# ---------------------------------------------------------------- Vulcao

def vulcao():
    rng = random.Random(11)
    img = tela()
    degrade(img, 0, HORIZONTE, ["#1a0e18", "#2c1220", "#4a1a22", "#7a2a22", "#b44a24", "#d8742c"])

    # estrelas e brasas no alto
    for _ in range(70):
        x, y = rng.randint(0, LARGURA - 1), rng.randint(0, 90)
        pixel(img, x, y, "#6e3a3a" if rng.random() < 0.7 else "#c88a5a")

    # serra distante e serra media, com contorno e luz de brasa no cume
    far = mascara_poligono(serra(0, LARGURA, HORIZONTE - 22, 26, 16, 3))
    pintar(img, far, "#5a2226", "#7a3226", None, None)
    mid = mascara_poligono(serra(0, LARGURA, HORIZONTE - 6, 22, 12, 8, 0.3))
    pintar(img, mid, "#3a1820", "#6a2a22", "#2a1018", CONTORNO)

    # vulcao no centro
    cone = mascara_poligono([(196, HORIZONTE + 4), (296, 112), (344, 112), (446, HORIZONTE + 4)])
    pintar(img, cone, "#3c1e20", "#5e2c26", "#26121a", CONTORNO, textura="#4a2624", semente=4, densidade=0.08)
    # face iluminada do lado esquerdo
    face = cone & mascara_poligono([(196, HORIZONTE + 4), (296, 112), (312, 112), (270, HORIZONTE + 4)])
    img[face & ~contorno_de(~cone)] = misturar("#3c1e20", "#8a3a26", 0.45)
    # cratera e rios de lava
    cratera = mascara_elipse(320, 113, 24, 4)
    img[cratera] = cor("#f8c060")
    img[cratera & ~deslocar(cratera, 0, -1)] = cor("#ee8424")
    for x0, x1 in ((304, 262), (318, 310), (330, 352), (338, 392)):
        x = float(x0)
        for y in range(116, HORIZONTE + 2):
            t = (y - 116) / (HORIZONTE - 116)
            xx = int(x0 + (x1 - x0) * t + math.sin(y * 0.35 + x0) * 1.5)
            pixel(img, xx, y, "#ee8424")
            pixel(img, xx + 1, y, "#c2401c")
            if y % 5 == 0:
                pixel(img, xx - 1, y, "#7a1c18")

    # fumaca subindo para a direita, longe do texto da rodada
    for i, (cx, cy, r) in enumerate([(326, 100, 10), (336, 90, 12), (350, 82, 13), (366, 76, 14),
                                     (384, 72, 13), (402, 70, 12), (420, 70, 10)]):
        m = mascara_elipse(cx, cy, r, r * 0.8)
        pintar(img, m, "#4a3438", "#6e5458", "#2e2026", None)
        img[contorno_de(m) & ~deslocar(m, 0, -2)] = cor("#22161c")

    # chao de basalto
    chao_em_perspectiva(img, HORIZONTE, ["#4a2a26", "#3e2422", "#34201e", "#2a1a1a"], 5, "#1a0e10")
    img[HORIZONTE] = cor(CONTORNO)
    img[HORIZONTE + 1] = cor("#6a3628")
    textura_chao(img, rng, HORIZONTE, "#5a3428", "#24141a", 110)

    # rachaduras de lava no chao
    for _ in range(16):
        x = rng.randint(10, LARGURA - 10)
        y = rng.randint(HORIZONTE + 8, ALTURA - 4)
        if any(abs(x - j) < 80 and abs(y - PES) < 20 for j in X_JOGADORES):
            continue
        comp = rng.randint(6, 18) + (y - HORIZONTE) // 8
        dx = rng.choice((-1, 1))
        for k in range(comp):
            xx = x + k * dx
            yy = y + (k // 3) * rng.choice((0, 0, 1, -1))
            pixel(img, xx, yy - 1, "#7a1c18")
            pixel(img, xx, yy, "#ee8424" if k % 6 else "#f8c060")
            pixel(img, xx, yy + 1, "#c2401c")

    pedras_espalhadas(img, rng, 46, HORIZONTE + 6, ALTURA - 2, ("#3a2628", "#5a3a36", "#241418"),
                      evitar=[(x, PES, 76) for x in X_JOGADORES])
    manchas(img, "#4a2e2a", "#2a1a1a", "#7a4a36")

    rochedo(img, 20, 318, 110, 40, "#3a2226", "#6a3a30", "#22121a", 71)
    rochedo(img, 622, 322, 90, 34, "#3a2226", "#6a3a30", "#22121a", 72)
    for x, y in ((40, 334), (606, 340)):
        for k in range(10):
            pixel(img, x + k, y + (k // 4), "#ee8424")

    # brasas no ar
    for _ in range(40):
        x, y = rng.randint(0, LARGURA - 1), rng.randint(80, ALTURA - 20)
        pixel(img, x, y, "#f8c060" if rng.random() < 0.3 else "#ee8424")

    bandeiras(img, "#7a1c18", "#4a0e10", "#e8c870")
    return img


# ---------------------------------------------------------------- Mar

def mar():
    rng = random.Random(21)
    img = tela()
    degrade(img, 0, 150, ["#2a5a9a", "#3a74b4", "#5a96cc", "#86b8de", "#b4d6ea"])

    for cx, cy, w in ((90, 96, 70), (560, 92, 60), (430, 120, 46), (200, 126, 38)):
        nuvem(img, cx, cy, w, "#f4f6f4", "#ffffff", "#b8c8dc", cx)

    # ilha com fortaleza no horizonte
    ilha = mascara_poligono([(248, 152), (290, 134), (352, 132), (396, 152)])
    pintar(img, ilha, "#5a7894", "#7a98b0", "#46607a", None)
    for x0, x1, topo in ((300, 314, 104), (318, 328, 116), (332, 344, 110)):
        torre = mascara_poligono([(x0, 140), (x0, topo), (x1, topo), (x1, 140)])
        pintar(img, torre, "#5a7894", "#86a4ba", "#46607a", None)
        for x in range(x0, x1, 3):
            pixel(img, x, topo - 1, "#5a7894")
            pixel(img, x + 1, topo - 1, "#5a7894")
        pixel(img, (x0 + x1) // 2, topo + 8, "#f8c060")

    # mar com faixas de ondas e espuma
    degrade(img, 150, 186, ["#2a6a9a", "#246090", "#1e5684", "#2a6e98"])
    for y in range(152, 186, 3):
        off = (y * 7) % 13
        for x in range(off, LARGURA, 13 + (y % 5)):
            comp = 3 + (y - 150) // 8
            for k in range(comp):
                pixel(img, x + k, y, "#86c4e4")
            pixel(img, x + comp, y + 1, "#1a4a74")
    # arrebentacao
    for x in range(0, LARGURA):
        yy = 186 + int(2 * math.sin(x * 0.09)) + int(1.5 * math.sin(x * 0.23))
        for k in range(3):
            pixel(img, x, yy + k, "#f4f6f4" if k < 2 else "#b4d6ea")
        pixel(img, x, yy - 1, "#5aa4d0")

    # areia molhada e areia seca
    chao_em_perspectiva(img, 190, ["#b89a6a", "#d4b47a", "#dcbe86", "#d2b27a", "#c4a06a"], 3)
    for x in range(LARGURA):
        yy = 190 + int(2 * math.sin(x * 0.09)) + 3
        for y in range(189, yy + 8):
            if y < ALTURA and img[y, x].sum() > 300:
                img[y, x] = misturar(img[y, x], "#8a7050", 0.35)
    textura_chao(img, rng, 200, "#e4c898", "#c09c68", 120)
    # ondulacoes da areia
    for _ in range(120):
        x = rng.randint(0, LARGURA - 8)
        y = rng.randint(206, ALTURA - 2)
        comp = 3 + (y - 200) // 25
        for k in range(comp):
            pixel(img, x + k, y, "#b89462")
            pixel(img, x + k, y - 1, "#ead2a0")
    # conchas, estrelas-do-mar e pedras
    for _ in range(14):
        x, y = rng.randint(10, LARGURA - 10), rng.randint(210, ALTURA - 6)
        if any(abs(x - j) < 74 and abs(y - PES) < 18 for j in X_JOGADORES):
            continue
        if rng.random() < 0.5:
            for dx, dy in ((0, 0), (1, 0), (-1, 0), (0, -1), (0, 1), (1, 1), (-1, 1)):
                pixel(img, x + dx, y + dy, "#e88a6a")
            pixel(img, x, y, "#f4c0a0")
            for dx, dy in ((2, 0), (-2, 0), (0, -2), (2, 2), (-2, 2)):
                pixel(img, x + dx, y + dy, "#a04a3a")
        else:
            m = mascara_elipse(x, y, 3, 2)
            pintar(img, m, "#f4eadc", "#ffffff", "#c4a88a", "#6a4a3a")
    pedras_espalhadas(img, rng, 18, 214, ALTURA - 4, ("#8a8478", "#b0a894", "#5e5a52"),
                      evitar=[(x, PES, 80) for x in X_JOGADORES])
    manchas(img, "#b4925e", "#c8a872", "#ecd4a4")

    rochedo(img, 6, 300, 70, 40, "#6a6a66", "#9a9688", "#3e3e40", 81)
    for x in range(-20, 30):
        pixel(img, x, 300 + 8 + int(2 * math.sin(x * 0.5)), "#3a6a3a")
    rochedo(img, 640, 296, 80, 44, "#6a6a66", "#9a9688", "#3e3e40", 82)
    # tronco trazido pelo mar, no canto de baixo
    tronco = mascara_poligono([(14, 344), (92, 332), (96, 340), (18, 352)])
    pintar(img, tronco, "#8a6a4a", "#b08c62", "#5a4230", CONTORNO)
    tronco2 = mascara_poligono([(560, 350), (630, 340), (634, 348), (566, 358)])
    pintar(img, tronco2, "#7a5c40", "#a8845a", "#4e3a2a", CONTORNO)

    bandeiras(img, "#24508a", "#14305a", "#e8c870")
    return img


# ---------------------------------------------------------------- Floresta

def pinheiro(img, x, base, altura, cores, contorno, luz):
    escuro, medio, claro = cores
    m = mascara_vazia()
    andares = max(3, altura // 9)
    for i in range(andares):
        topo = base - altura + i * altura // (andares + 1)
        larg = 4 + (i + 1) * altura // (andares * 2)
        m |= mascara_poligono([(x, topo), (x + larg, topo + altura // andares + 4),
                               (x - larg, topo + altura // andares + 4)])
    m &= ~(np.arange(ALTURA)[:, None] > base)
    pintar(img, m, medio, claro if luz else None, escuro, contorno)
    return m


def floresta():
    rng = random.Random(31)
    img = tela()
    degrade(img, 0, HORIZONTE, ["#3a7aa4", "#5a98b8", "#86b8c4", "#b4d2c4", "#e4e4b4"])

    # sol baixo, entre os lutadores, longe do texto da rodada
    sol = mascara_elipse(320, 104, 15, 15)
    halo = mascara_elipse(320, 104, 21, 21) & ~sol
    img[halo] = misturar(img[halo][0] if halo.any() else cor("#e4e4b4"), "#fff4c4", 0.5)
    pintar(img, sol, "#fff4c4", "#ffffff", "#f4dc8a", None)

    for cx, cy, w in ((120, 96, 54), (520, 100, 60)):
        nuvem(img, cx, cy, w, "#f4f4e8", "#ffffff", "#c4d4cc", cx)

    # tres planos de pinheiros (a faixa embaixo de cada plano tem a cor dele, sem ceu vazando)
    img[HORIZONTE - 22:HORIZONTE] = cor("#6a9a94")
    for x in range(-6, LARGURA + 10, 9):
        pinheiro(img, x + rng.randint(-2, 2), HORIZONTE - 18, rng.randint(26, 40),
                 ("#5a8a8a", "#6a9a94", "#7aaa9c"), None, False)
    for x in range(-4, LARGURA + 10, 13):
        pinheiro(img, x + rng.randint(-3, 3), HORIZONTE - 6, rng.randint(34, 52),
                 ("#2e5a44", "#3a6a4c", "#4e8456"), "#1a3428", True)
    for x in range(-10, LARGURA + 20, 22):
        if 150 < x < 490:
            continue  # clareira: o meio fica aberto
        pinheiro(img, x + rng.randint(-4, 4), HORIZONTE + 6, rng.randint(52, 72),
                 ("#1e3e2e", "#2a5038", "#3f7838"), CONTORNO, True)

    # gramado e clareira de terra batida
    chao_em_perspectiva(img, HORIZONTE, ["#4e8a3c", "#467e36", "#3f7838", "#386c32"], 2)
    img[HORIZONTE] = cor("#244a2e")
    clareira = mascara_elipse(320, 284, 312, 62)
    pintar(img, clareira, "#9a7a52", "#b8966a", "#7a5c3e", "#5a4230",
           textura="#86684a", semente=9, densidade=0.05)
    # borda de grama sobre a terra
    borda = contorno_de(clareira)
    ys, xs = np.nonzero(borda)
    for i in range(0, len(ys), 2):
        pixel(img, xs[i], ys[i] - 1, "#5a9a44")
    for _ in range(260):
        x, y = rng.randint(0, LARGURA - 1), rng.randint(HORIZONTE + 4, ALTURA - 1)
        if clareira[y, x]:
            continue
        tufo(img, x, y, "#7aaa44", "#3f7838", "#244a2e", 3 + (y - HORIZONTE) // 40, rng)
    # flores
    for _ in range(40):
        x, y = rng.randint(0, LARGURA - 1), rng.randint(HORIZONTE + 6, ALTURA - 1)
        if clareira[y, x]:
            continue
        c = rng.choice(("#e8c870", "#f4f4e8", "#c46a8a", "#8a6ac4"))
        pixel(img, x, y, c)
        pixel(img, x, y + 1, "#244a2e")
    for x in range(-20, LARGURA + 20, 6):
        pass
    for x, y, larg in ((10, 330, 90), (630, 326, 100)):
        arbusto = mascara_vazia()
        for k in range(6):
            arbusto |= mascara_elipse(x - larg // 2 + k * larg // 5, y - (k % 2) * 6, larg // 5, 16)
        pintar(img, arbusto, "#2a5038", "#4e8456", "#1e3e2e", CONTORNO, textura="#3f7838", semente=x, densidade=0.2)
        for k in range(5):
            pixel(img, x - larg // 3 + k * 13, y - 8 + (k % 2) * 5, "#c46a8a")
    pedras_espalhadas(img, rng, 18, HORIZONTE + 30, ALTURA - 4, ("#7a746a", "#9e968a", "#545048"),
                      evitar=[(x, PES, 80) for x in X_JOGADORES])
    manchas(img, "#7a5c3e", "#a88660", "#c8a87a")

    # vagalumes
    for _ in range(18):
        x, y = rng.randint(0, LARGURA - 1), rng.randint(150, 260)
        pixel(img, x, y, "#e8f0a0")

    bandeiras(img, "#8a1c1c", "#5a1010", "#e8c870")
    return img


# ---------------------------------------------------------------- Lua

def lua():
    rng = random.Random(41)
    img = tela()
    degrade(img, 0, HORIZONTE, ["#0a0c1e", "#10142c", "#161c3a", "#1e2648", "#2a3258"])

    for _ in range(150):
        x, y = rng.randint(0, LARGURA - 1), rng.randint(0, HORIZONTE - 40)
        c = rng.choice(("#5a628a", "#8a92b4", "#c4cadc"))
        pixel(img, x, y, c)
    for _ in range(10):
        x, y = rng.randint(10, LARGURA - 10), rng.randint(76, 150)
        for dx, dy in ((0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)):
            pixel(img, x + dx, y + dy, "#c4cadc" if (dx, dy) != (0, 0) else "#ffffff")

    # lua cheia entre os lutadores
    halo = mascara_elipse(320, 106, 24, 24)
    img[halo] = misturar("#1e2648", "#4a5478", 0.5)
    m = mascara_elipse(320, 106, 17, 17)
    pintar(img, m, "#e4e2cc", "#f8f6e4", "#b4b29c", None)
    for cx, cy, r in ((313, 100, 4), (326, 112, 3), (324, 98, 2), (314, 113, 2)):
        cr = mascara_elipse(cx, cy, r, r) & m
        img[cr] = cor("#c8c6ae")
        img[cr & ~deslocar(cr, 0, 1)] = cor("#a8a690")

    # morros e castelo em silhueta
    morro = mascara_poligono(serra(0, LARGURA, HORIZONTE - 10, 14, 14, 2))
    pintar(img, morro, "#14182c", "#222844", None, None)
    castelo = mascara_vazia()
    castelo |= mascara_poligono([(40, HORIZONTE), (40, 150), (236, 150), (236, HORIZONTE)])
    for x0, topo in ((48, 116), (120, 128), (200, 112)):
        castelo |= mascara_poligono([(x0, 152), (x0, topo), (x0 + 26, topo), (x0 + 26, 152)])
        for x in range(x0, x0 + 26, 6):
            castelo |= mascara_poligono([(x, topo), (x, topo - 5), (x + 3, topo - 5), (x + 3, topo)])
    for x in range(40, 236, 8):
        castelo |= mascara_poligono([(x, 150), (x, 145), (x + 4, 145), (x + 4, 150)])
    casa = mascara_poligono([(470, HORIZONTE), (470, 150), (520, 150), (520, HORIZONTE)])
    casa |= mascara_poligono([(464, 151), (495, 122), (526, 151)])
    castelo |= casa
    pintar(img, castelo, "#181c34", "#2a3050", "#10122a", "#06070e")
    for x, y in ((58, 128), (68, 128), (132, 140), (210, 124), (220, 124), (160, 166), (90, 170), (486, 160),
                 (502, 160)):
        for dy in range(4):
            pixel(img, x, y + dy, "#f8c060")
            pixel(img, x + 1, y + dy, "#ee8424" if dy > 1 else "#f8c060")

    # calcamento em perspectiva
    degrade(img, HORIZONTE, ALTURA, ["#2a3050", "#323a5e", "#3a426a", "#343c62"])
    img[HORIZONTE] = cor("#06070e")
    y = HORIZONTE + 2
    altura = 4
    linha = 0
    while y < ALTURA:
        larg = 10 + linha * 3
        off = (linha % 2) * larg // 2
        for x in range(-off, LARGURA, larg):
            for yy in range(y, min(ALTURA, y + altura)):
                pixel(img, x, yy, "#1a1e36")
            for xx in range(x + 1, x + larg - 1):
                pixel(img, xx, y, "#4e5884")
                if y + altura - 1 < ALTURA:
                    pixel(img, xx, y + altura - 1, "#262c4a")
        for xx in range(LARGURA):
            pixel(img, xx, y + altura, "#1a1e36")
        y += altura + 1
        altura += 1
        linha += 1
    # pedras soltas mais claras e musgo
    for _ in range(200):
        x, yy = rng.randint(0, LARGURA - 1), rng.randint(HORIZONTE + 2, ALTURA - 1)
        if img[yy, x].sum() > 200:
            img[yy, x] = misturar(img[yy, x], "#5a648e", 0.5)
    # poca refletindo a lua
    poca = mascara_elipse(320, 236, 34, 6)
    img[poca] = cor("#1e2848")
    img[mascara_elipse(320, 236, 8, 2)] = cor("#c8c6ae")
    img[contorno_de(poca)] = cor("#10142a")
    manchas(img, "#4a5478", "#262c4a", "#7a84ac")
    for x0 in (4, 568):
        for i in range(2):
            cx = x0 + i * 34 + 16
            barril = mascara_poligono([(cx - 14, 360), (cx - 16, 336), (cx - 12, 318), (cx + 12, 318),
                                       (cx + 16, 336), (cx + 14, 360)])
            pintar(img, barril, "#4a3428", "#6e5038", "#2e2018", CONTORNO)
            for y in (324, 346):
                for x in range(cx - 15, cx + 16):
                    if barril[y, x]:
                        pixel(img, x, y, "#3a3c48")
                        pixel(img, x, y + 1, "#686e84")
    # tocha na parede da casa
    for dy in range(10):
        pixel(img, 466, 170 + dy, "#4a3020")
    for dx, dy, c in ((0, -1, "#f8c060"), (-1, -2, "#ee8424"), (1, -2, "#ee8424"), (0, -3, "#f8c060"),
                      (0, -4, "#c2401c")):
        pixel(img, 466 + dx, 170 + dy, c)

    bandeiras(img, "#5a2a7a", "#381a50", "#e8c870")
    return img


def main():
    os.makedirs(SAIDA, exist_ok=True)
    for nome, funcao in (("Vulcao", vulcao), ("Mar", mar), ("floresta", floresta), ("Lua", lua)):
        salvar(funcao(), os.path.join(SAIDA, nome + ".png"))
        print("ok", nome)


if __name__ == "__main__":
    main()
