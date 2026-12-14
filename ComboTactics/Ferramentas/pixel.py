"""Funcoes de desenho em pixel art usadas pelos geradores de arenas e do menu.

Tudo trabalha num array numpy (altura, largura, 3) em uint8, um texel por pixel.
O estilo segue as sheets dos personagens: contorno escuro de 1 texel, luz vindo
de cima a esquerda (borda clara em cima, sombra embaixo) e dither ordenado nos
degrades, sem anti-aliasing.
"""

import math
import random

import numpy as np
from PIL import Image, ImageDraw

LARGURA = 640
ALTURA = 360

BAYER4 = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]) / 16.0


def cor(h):
    h = h.lstrip("#")
    return np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)], dtype=np.uint8)


def misturar(a, b, t):
    a = cor(a) if isinstance(a, str) else a
    b = cor(b) if isinstance(b, str) else b
    return (a.astype(float) * (1 - t) + b.astype(float) * t).astype(np.uint8)


def tela(fundo="#000000"):
    img = np.zeros((ALTURA, LARGURA, 3), dtype=np.uint8)
    img[:] = cor(fundo)
    return img


def salvar(img, caminho):
    Image.fromarray(img, "RGB").save(caminho)


def degrade(img, y0, y1, cores, x0=0, x1=None):
    """Degrade vertical em faixas, com dither ordenado entre as cores vizinhas."""
    x1 = LARGURA if x1 is None else x1
    cores = [cor(c) for c in cores]
    n = len(cores) - 1
    for y in range(y0, y1):
        p = (y - y0) / max(1, (y1 - y0 - 1)) * n
        i = min(int(p), n - 1)
        f = p - i
        linha = BAYER4[y % 4]
        for x in range(x0, x1):
            img[y, x] = cores[i + 1] if f > linha[x % 4] else cores[i]


def mascara_poligono(pontos):
    m = Image.new("1", (LARGURA, ALTURA), 0)
    ImageDraw.Draw(m).polygon(pontos, fill=1)
    return np.array(m, dtype=bool)


def mascara_elipse(cx, cy, rx, ry):
    yy, xx = np.mgrid[0:ALTURA, 0:LARGURA]
    return ((xx - cx) / max(rx, 0.5)) ** 2 + ((yy - cy) / max(ry, 0.5)) ** 2 <= 1.0


def mascara_vazia():
    return np.zeros((ALTURA, LARGURA), dtype=bool)


def deslocar(m, dx, dy):
    r = np.zeros_like(m)
    h, w = m.shape
    ys = slice(max(dy, 0), h + min(dy, 0))
    yd = slice(max(-dy, 0), h + min(-dy, 0))
    xs = slice(max(dx, 0), w + min(dx, 0))
    xd = slice(max(-dx, 0), w + min(-dx, 0))
    r[ys, xs] = m[yd, xd]
    return r


def pintar(img, m, base, luz=None, sombra=None, contorno=None, textura=None, semente=0, densidade=0.0,
           luz_larga=1, sombra_larga=1):
    """Preenche a mascara com a cor base, borda de luz em cima/esquerda, sombra embaixo/direita
    e contorno de 1 texel por fora. 'textura' e uma cor salpicada por dentro."""
    img[m] = cor(base)
    if sombra is not None:
        s = m.copy()
        for k in range(1, sombra_larga + 1):
            s &= deslocar(m, 0, -k) | ~m
        borda_baixo = m & ~deslocar(m, 0, -sombra_larga)
        borda_dir = m & ~deslocar(m, -1, 0)
        img[borda_baixo | borda_dir] = cor(sombra)
    if luz is not None:
        borda_cima = m & ~deslocar(m, 0, luz_larga)
        borda_esq = m & ~deslocar(m, 1, 0)
        img[(borda_cima | borda_esq) & m] = cor(luz)
    if textura is not None and densidade > 0:
        rng = random.Random(semente)
        ys, xs = np.nonzero(m & deslocar(m, 0, 2) & deslocar(m, 0, -2) & deslocar(m, 2, 0) & deslocar(m, -2, 0))
        for i in range(len(ys)):
            if rng.random() < densidade:
                img[ys[i], xs[i]] = cor(textura)
    if contorno is not None:
        fora = (deslocar(m, 1, 0) | deslocar(m, -1, 0) | deslocar(m, 0, 1) | deslocar(m, 0, -1)) & ~m
        img[fora] = cor(contorno)


def contorno_de(m):
    return (deslocar(m, 1, 0) | deslocar(m, -1, 0) | deslocar(m, 0, 1) | deslocar(m, 0, -1)) & ~m


def serra(x0, x1, base_y, amplitude, passo, semente, suave=0.5):
    """Silhueta de morros/serra: lista de pontos fechada embaixo em base_y+ALTURA."""
    rng = random.Random(semente)
    pts = []
    y = base_y - amplitude * rng.random()
    for x in range(x0, x1 + passo, passo):
        alvo = base_y - amplitude * rng.random()
        y = y * suave + alvo * (1 - suave)
        pts.append((x, int(y)))
    pts += [(x1, ALTURA), (x0, ALTURA)]
    return pts


def pedra(img, cx, cy, rx, ry, base, luz, sombra, contorno, semente=0):
    """Pedrinha arredondada com luz em cima, sombra embaixo e contorno."""
    rng = random.Random(semente)
    pts = []
    n = 9
    for i in range(n):
        a = 2 * math.pi * i / n
        r = 0.8 + 0.35 * rng.random()
        pts.append((cx + math.cos(a) * rx * r, cy + math.sin(a) * ry * r))
    m = mascara_poligono(pts)
    pintar(img, m, base, luz, sombra, contorno)
    return m


def pixel(img, x, y, c):
    if 0 <= x < LARGURA and 0 <= y < ALTURA:
        img[int(y), int(x)] = cor(c) if isinstance(c, str) else c


def estrela(img, x, y, c, grande=False):
    pixel(img, x, y, c)
    if grande:
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            pixel(img, x + dx, y + dy, misturar(img[y, x], c, 0.5) if False else c)


def mancha_chao(img, cx, cy, rx, ry, cor_anel, cor_dentro, cor_luz, contorno):
    """Marca no chao onde cada lutador pisa (as rodas de luta das arenas antigas, com mais detalhe)."""
    externo = mascara_elipse(cx, cy, rx, ry)
    interno = mascara_elipse(cx, cy, rx - 6, ry - 2)
    anel = externo & ~interno
    img[anel] = cor(cor_anel)
    img[interno] = cor(cor_dentro)
    # pedras do anel, alternadas
    yy, xx = np.nonzero(anel)
    ang = np.arctan2((yy - cy) / ry, (xx - cx) / rx)
    junta = (np.floor((ang + math.pi) / (2 * math.pi) * 22).astype(int) % 2) == 0
    img[yy[junta], xx[junta]] = misturar(cor_anel, contorno, 0.25)
    borda = contorno_de(externo)
    img[borda] = cor(contorno)
    luz = externo & ~deslocar(externo, 0, 1)
    img[luz] = cor(cor_luz)
    sombra_interna = interno & ~deslocar(interno, 0, 2)
    img[sombra_interna] = misturar(cor_dentro, contorno, 0.35)


def bandeira(img, x, y_topo, y_base, cor_pano, cor_pano_escuro, cor_simbolo, olhando_esquerda=False):
    """Mastro com flamula, no mesmo desenho do kit de UI."""
    madeira = "#4a3020"
    madeira_luz = "#7a5434"
    for yy in range(y_topo, y_base):
        pixel(img, x, yy, madeira)
        pixel(img, x + 1, yy, madeira_luz)
        pixel(img, x - 1, yy, "#0d0b10")
        pixel(img, x + 2, yy, "#0d0b10")
    pixel(img, x, y_topo - 1, "#d4a640")
    pixel(img, x + 1, y_topo - 1, "#e8c870")
    d = -1 if olhando_esquerda else 1
    x0 = x + (2 if d > 0 else -1)
    largura = 12
    for i in range(largura):
        altura = 22 - abs(i - largura // 2) // 3 + (2 if i % 4 < 2 else 0)
        for j in range(altura):
            xx = x0 + d * i
            yy = y_topo + 1 + j
            c = cor_pano if i < largura - 3 else cor_pano_escuro
            if j == altura - 1 or (d * i == 0 and False):
                c = cor_pano_escuro
            pixel(img, xx, yy, c)
        pixel(img, x0 + d * i, y_topo + altura + 1, "#0d0b10")
        pixel(img, x0 + d * i, y_topo, "#0d0b10")
    pixel(img, x0 + d * largura, y_topo + 6, "#0d0b10")
    for j in range(5):
        pixel(img, x0 + d * 5, y_topo + 7 + j, cor_simbolo)
        pixel(img, x0 + d * 6, y_topo + 7 + j, cor_simbolo)


def tufo(img, x, y, claro, escuro, contorno, altura=4, rng=None):
    rng = rng or random
    for i, dx in enumerate((-2, -1, 0, 1, 2)):
        h = altura - abs(dx) + rng.randint(-1, 0)
        for j in range(max(1, h)):
            pixel(img, x + dx + (1 if j > 2 and dx > 0 else 0), y - j, claro if j > h // 2 else escuro)
        pixel(img, x + dx, y - max(1, h), contorno)
