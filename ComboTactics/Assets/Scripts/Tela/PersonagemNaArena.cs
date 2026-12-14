using System.Collections;
using UnityEngine;

// Mostra o personagem ativo de um dos lados da arena e toca as animacoes dele
public class PersonagemNaArena : MonoBehaviour
{
    // quadros por segundo de cada animacao (SPRITES.md)
    const float FPS_PARADO = 6f;
    const float FPS_GOLPE = 10f;
    const float FPS_DANO = 10f;
    const float FPS_DERROTA = 8f;

    public SpriteRenderer spriteRenderer;
    public bool olharParaEsquerda; // o jogador 2 fica virado para o jogador 1

    DadosPersonagem dados;
    Sprite[] quadros;
    float fps;
    bool repetir;
    bool derrotado;
    float tempo;
    Vector3 posicaoInicial;

    void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        spriteRenderer.flipX = olharParaEsquerda;
        posicaoInicial = transform.localPosition;
    }

    public void Mostrar(DadosPersonagem novo)
    {
        StopAllCoroutines();
        transform.localPosition = posicaoInicial;
        spriteRenderer.color = Color.white;

        dados = novo;
        derrotado = false;
        Tocar(dados.spritesParado, FPS_PARADO, true);
    }

    // troca a animacao atual. Se a lista estiver vazia, continua na que estava.
    bool Tocar(Sprite[] novosQuadros, float novoFps, bool emLoop)
    {
        if (novosQuadros == null || novosQuadros.Length == 0)
            return false;

        quadros = novosQuadros;
        fps = novoFps;
        repetir = emLoop;
        tempo = 0f;
        spriteRenderer.sprite = quadros[0];
        return true;
    }

    void Update()
    {
        if (quadros == null || quadros.Length == 0)
            return;

        tempo += Time.deltaTime;
        int i = (int)(tempo * fps);

        if (i >= quadros.Length)
        {
            if (repetir)
                i %= quadros.Length;
            else if (derrotado)
                i = quadros.Length - 1; // fica no ultimo quadro da derrota
            else
            {
                // golpe ou dano acabou: volta a ficar parado
                Tocar(dados.spritesParado, FPS_PARADO, true);
                return;
            }
        }
        spriteRenderer.sprite = quadros[i];
    }

    // distancias em unidades do mundo (o personagem esta em escala 2: 1 unidade = 48 texels da sheet)
    const float AVANCO_GOLPE = 2.0f;     // Guerreiro e Tanque atravessam a arena ate quase encostar
    const float AVANCO_ESPECIAL = 2.3f;
    const float AVANCO_MAGIA = 0.55f;    // o Mago so da um passo: o golpe dele e a distancia
    const float RECUO_PREPARO = 0.18f;   // toma impulso para tras antes da janela de reacao
    const float EMPURRAO_DANO = 0.22f;

    // ponto do peito, onde nascem as faiscas do impacto
    public Vector3 Peito
    {
        get { return transform.position + Vector3.up * 1.0f; }
    }

    // para onde o personagem olha: +1 direita, -1 esquerda
    public float Frente
    {
        get { return olharParaEsquerda ? -1f : 1f; }
    }

    // antes da janela de reacao: recua e se agacha um pouco, tomando impulso
    public void Preparar()
    {
        StopAllCoroutines();
        StartCoroutine(Mover(transform.localPosition, posicaoInicial + new Vector3(-RECUO_PREPARO * Frente, 0f, 0f), 0.18f));
    }

    public void Atacar(bool especial)
    {
        StopAllCoroutines(); // para o Preparar, se ainda estiver andando
        spriteRenderer.color = Color.white;
        Tocar(especial ? dados.spritesEspecial : dados.spritesAtaque, FPS_GOLPE, false);
        float avanco = dados.classe == Classe.Mago ? AVANCO_MAGIA : especial ? AVANCO_ESPECIAL : AVANCO_GOLPE;
        StartCoroutine(AvancarEVoltar(avanco, especial ? 0.55f : 0.32f));
    }

    public void LevarDano()
    {
        StopAllCoroutines(); // se ainda voltava de um golpe (contra-ataque), o empurrao parte dali
        spriteRenderer.color = Color.white;
        // sem a animacao de dano, pisca em vermelho
        if (!Tocar(dados.spritesDano, FPS_DANO, false))
            StartCoroutine(Piscar());
        StartCoroutine(Empurrao());
    }

    // o golpe joga o alvo para tras e ele volta derrapando
    IEnumerator Empurrao()
    {
        Vector3 longe = transform.localPosition + new Vector3(-EMPURRAO_DANO * Frente, 0f, 0f);
        transform.localPosition = longe; // na hora do impacto, sem transicao
        yield return new WaitForSeconds(0.12f);
        yield return Mover(longe, posicaoInicial, 0.25f, Suave);
    }

    // desvio: salta para tras e volta, meio transparente.
    // bloqueio (Tanque): recua pouco, firme, e pisca em azul claro.
    public void Desviar(bool bloqueio)
    {
        StopAllCoroutines();
        transform.localPosition = posicaoInicial;
        StartCoroutine(bloqueio ? Bloquear() : Esquivar());
    }

    IEnumerator Esquivar()
    {
        float paraTras = olharParaEsquerda ? 1f : -1f;
        Vector3 longe = posicaoInicial + new Vector3(0.8f * paraTras, 0.3f, 0f);
        spriteRenderer.color = new Color(1f, 1f, 1f, 0.55f);
        yield return Mover(posicaoInicial, longe, 0.1f);
        yield return new WaitForSeconds(0.15f);
        yield return Mover(longe, posicaoInicial, 0.15f);
        spriteRenderer.color = Color.white;
    }

    IEnumerator Bloquear()
    {
        float paraTras = olharParaEsquerda ? 1f : -1f;
        Vector3 recuo = posicaoInicial + new Vector3(0.2f * paraTras, 0f, 0f);
        spriteRenderer.color = new Color(0.7f, 0.85f, 1f);
        yield return Mover(posicaoInicial, recuo, 0.06f);
        yield return new WaitForSeconds(0.18f);
        yield return Mover(recuo, posicaoInicial, 0.12f);
        spriteRenderer.color = Color.white;
    }

    public void Derrotado()
    {
        StopAllCoroutines();
        transform.localPosition = posicaoInicial;
        derrotado = true;

        // sem a animacao de derrota, so fica cinza
        if (!Tocar(dados.spritesDerrota, FPS_DERROTA, false))
            spriteRenderer.color = new Color(0.4f, 0.4f, 0.4f, 0.6f);
    }

    // investe contra o inimigo, segura no impacto e volta para o lugar
    IEnumerator AvancarEVoltar(float distancia, float segurar)
    {
        Vector3 alvo = posicaoInicial + new Vector3(distancia * Frente, 0f, 0f);

        // parte de onde estiver (pode estar recuado pelo Preparar): disparada rapida, sem aceleracao
        yield return Mover(transform.localPosition, alvo, 0.11f, Arrancada);
        yield return new WaitForSeconds(segurar);
        yield return Mover(alvo, posicaoInicial, 0.24f, Suave);
    }

    static float Arrancada(float t) { return 1f - (1f - t) * (1f - t) * (1f - t); }
    static float Suave(float t) { return t * t * (3f - 2f * t); }
    static float Linear(float t) { return t; }

    IEnumerator Mover(Vector3 de, Vector3 para, float duracao)
    {
        return Mover(de, para, duracao, Linear);
    }

    IEnumerator Mover(Vector3 de, Vector3 para, float duracao, System.Func<float, float> curva)
    {
        float t = 0f;
        while (t < duracao)
        {
            t += Time.deltaTime;
            Vector3 p = Vector3.Lerp(de, para, curva(Mathf.Clamp01(t / duracao)));
            // em passos de 1 texel da tela, para a pixel art nao tremer
            p.x = Mathf.Round(p.x * 96f) / 96f;
            p.y = Mathf.Round(p.y * 96f) / 96f;
            transform.localPosition = p;
            yield return null;
        }
        transform.localPosition = para;
    }

    // fica vermelho algumas vezes
    IEnumerator Piscar()
    {
        for (int i = 0; i < 3; i++)
        {
            spriteRenderer.color = Color.red;
            yield return new WaitForSeconds(0.08f);
            spriteRenderer.color = Color.white;
            yield return new WaitForSeconds(0.08f);
        }
    }
}
