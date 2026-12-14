using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// "Peso" dos golpes na tela: tremor da camera, pausa no impacto (hit-stop),
// faiscas em pixel e um clarao rapido. So desenha: nao mexe em regra nenhuma.
//
// Tudo anda em passos de 1 texel (1/96 de unidade, a densidade da Pixel Perfect Camera)
// para nao borrar a pixel art.
public class EfeitosDeImpacto : MonoBehaviour
{
    const float TEXEL = 1f / 96f;

    // forca de cada tipo de impacto
    public struct Forca
    {
        public float tremor;     // em texels
        public float duracaoTremor;
        public float pausa;      // segundos parados no impacto
        public int faiscas;
        public float clarao;     // opacidade do clarao branco (0 = sem)

        public Forca(float tremor, float duracaoTremor, float pausa, int faiscas, float clarao)
        {
            this.tremor = tremor;
            this.duracaoTremor = duracaoTremor;
            this.pausa = pausa;
            this.faiscas = faiscas;
            this.clarao = clarao;
        }
    }

    public static readonly Forca GOLPE_BASICO = new Forca(3f, 0.22f, 0.07f, 14, 0f);
    public static readonly Forca GOLPE_TECNICA = new Forca(4f, 0.26f, 0.09f, 20, 0f);
    public static readonly Forca GOLPE_ESPECIAL = new Forca(7f, 0.38f, 0.13f, 32, 0.35f);
    public static readonly Forca NOCAUTE = new Forca(9f, 0.45f, 0.2f, 40, 0.45f);
    public static readonly Forca BLOQUEIO = new Forca(2f, 0.15f, 0.05f, 10, 0f);
    public static readonly Forca EFEITO_DA_RODADA = new Forca(1.5f, 0.15f, 0f, 8, 0f);

    Camera cam;
    Vector3 posicaoCamera;
    float tremorRestante;
    float tremorTotal;
    float amplitude;

    Material material;
    Sprite quadradinho;
    RectTransform areaClarao;
    Image clarao;
    readonly List<Faisca> faiscas = new List<Faisca>();
    readonly Stack<SpriteRenderer> sobra = new Stack<SpriteRenderer>();
    bool pausado;

    class Faisca
    {
        public SpriteRenderer sr;
        public Vector2 posicao;
        public Vector2 velocidade;
        public float vida;
        public float vidaTotal;
        public Color cor;
    }

    // material: o mesmo dos sprites dos personagens (Sprite-Lit-Default no URP 2D)
    // areaDoCanvas: onde fica o clarao, na frente da arena e atras dos paineis
    public void Configurar(Camera cam, Material materialDosSprites, RectTransform areaDoCanvas)
    {
        this.cam = cam;
        posicaoCamera = cam.transform.position;
        material = materialDosSprites;

        Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        quadradinho = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 96f);

        if (areaDoCanvas != null)
        {
            GameObject go = new GameObject("Clarao", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            areaClarao = (RectTransform)go.transform;
            areaClarao.SetParent(areaDoCanvas, false);
            areaClarao.SetAsFirstSibling(); // atras dos paineis e do menu
            areaClarao.anchorMin = Vector2.zero;
            areaClarao.anchorMax = Vector2.one;
            areaClarao.offsetMin = Vector2.zero;
            areaClarao.offsetMax = Vector2.zero;
            clarao = go.GetComponent<Image>();
            clarao.raycastTarget = false;
            clarao.color = new Color(1f, 1f, 1f, 0f);
        }
    }

    void OnDestroy()
    {
        // nunca deixa o jogo parado se a cena fechar no meio de uma pausa
        if (pausado)
            Time.timeScale = 1f;
    }

    // ---------- o impacto completo ----------

    public void Impacto(Vector3 ondeNoMundo, float direcao, Color corPrincipal, Color corBrilho, Forca forca)
    {
        Tremer(forca.tremor, forca.duracaoTremor);
        Faiscas(ondeNoMundo, direcao, corPrincipal, corBrilho, forca.faiscas);
        if (forca.clarao > 0f)
            Clarao(forca.clarao);
        if (forca.pausa > 0f)
            Pausar(forca.pausa);
    }

    // ---------- tremor ----------

    public void Tremer(float texels, float duracao)
    {
        if (cam == null || texels <= 0f)
            return;
        // um tremor novo so substitui o atual se for mais forte
        if (tremorRestante > 0f && texels < amplitude * (tremorRestante / tremorTotal))
            return;
        amplitude = texels;
        tremorTotal = duracao;
        tremorRestante = duracao;
    }

    // ---------- pausa no impacto ----------

    public void Pausar(float segundos)
    {
        StartCoroutine(PausaNoImpacto(segundos));
    }

    IEnumerator PausaNoImpacto(float segundos)
    {
        pausado = true;
        Time.timeScale = 0f;
        yield return new WaitForSecondsRealtime(segundos);
        Time.timeScale = 1f;
        pausado = false;
    }

    // ---------- clarao ----------

    public void Clarao(float opacidade)
    {
        if (clarao != null)
            StartCoroutine(ApagarClarao(opacidade));
    }

    IEnumerator ApagarClarao(float opacidade)
    {
        const float duracao = 0.18f;
        for (float t = 0f; t < duracao; t += Time.unscaledDeltaTime)
        {
            // em degraus, como um flash de jogo antigo
            float a = opacidade * (1f - Mathf.Floor(t / duracao * 4f) / 4f);
            clarao.color = new Color(1f, 0.97f, 0.88f, a);
            yield return null;
        }
        clarao.color = new Color(1f, 1f, 1f, 0f);
    }

    // ---------- faiscas ----------

    // direcao: +1 se o golpe vai para a direita, -1 para a esquerda (as faiscas saem para tras do alvo)
    public void Faiscas(Vector3 onde, float direcao, Color corPrincipal, Color corBrilho, int quantidade)
    {
        if (material == null || quantidade <= 0)
            return;

        for (int i = 0; i < quantidade; i++)
        {
            SpriteRenderer sr = sobra.Count > 0 ? sobra.Pop() : NovaFaisca();
            sr.gameObject.SetActive(true);

            float angulo = Random.Range(-70f, 70f) * Mathf.Deg2Rad;
            float rapidez = Random.Range(1.2f, 4.2f);
            Vector2 v = new Vector2(Mathf.Cos(angulo) * direcao, Mathf.Sin(angulo)) * rapidez;
            v.y += Random.Range(0.5f, 2.2f);

            Faisca f = new Faisca
            {
                sr = sr,
                posicao = (Vector2)onde + Random.insideUnitCircle * 0.12f,
                velocidade = v,
                vidaTotal = Random.Range(0.3f, 0.65f),
                cor = Random.value < 0.35f ? corBrilho : corPrincipal,
            };
            f.vida = f.vidaTotal;
            int tamanho = Random.value < 0.25f ? 3 : Random.value < 0.6f ? 2 : 1; // em texels
            sr.transform.localScale = new Vector3(tamanho, tamanho, 1f);
            sr.color = f.cor;
            faiscas.Add(f);
        }
    }

    SpriteRenderer NovaFaisca()
    {
        GameObject go = new GameObject("Faisca");
        go.transform.SetParent(transform, false);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = quadradinho;
        sr.sharedMaterial = material;
        sr.sortingOrder = 20; // na frente dos personagens
        return sr;
    }

    void LateUpdate()
    {
        // faiscas andam no tempo do jogo: ficam paradas no ar durante a pausa do impacto
        float dt = Time.deltaTime;
        for (int i = faiscas.Count - 1; i >= 0; i--)
        {
            Faisca f = faiscas[i];
            f.vida -= dt;
            if (f.vida <= 0f)
            {
                f.sr.gameObject.SetActive(false);
                sobra.Push(f.sr);
                faiscas.RemoveAt(i);
                continue;
            }
            f.velocidade += new Vector2(0f, -9f) * dt;  // gravidade
            f.velocidade *= 1f - 2.5f * dt;             // arrasto
            f.posicao += f.velocidade * dt;
            f.sr.transform.position = new Vector3(Encaixar(f.posicao.x), Encaixar(f.posicao.y), 0f);
            // pisca no fim da vida
            float p = f.vida / f.vidaTotal;
            f.sr.enabled = p > 0.3f || Mathf.FloorToInt(f.vida * 30f) % 2 == 0;
        }

        // tremor anda no tempo real: continua durante a pausa do impacto
        if (cam == null)
            return;
        if (tremorRestante > 0f)
        {
            tremorRestante -= Time.unscaledDeltaTime;
            float forca = amplitude * Mathf.Clamp01(tremorRestante / tremorTotal);
            float dx = Mathf.Round(Random.Range(-forca, forca)) * TEXEL;
            float dy = Mathf.Round(Random.Range(-forca, forca) * 0.6f) * TEXEL;
            cam.transform.position = posicaoCamera + new Vector3(dx, dy, 0f);
        }
        else
        {
            cam.transform.position = posicaoCamera;
        }
    }

    static float Encaixar(float v)
    {
        return Mathf.Round(v / TEXEL) * TEXEL;
    }

    // cores das faiscas por elemento (paleta das sheets)
    public static void CoresDoElemento(Elemento elemento, out Color principal, out Color brilho)
    {
        switch (elemento)
        {
            case Elemento.Fogo:
                principal = new Color(0.93f, 0.52f, 0.14f);
                brilho = new Color(0.97f, 0.75f, 0.38f);
                break;
            case Elemento.Agua:
                principal = new Color(0.27f, 0.65f, 0.86f);
                brilho = new Color(0.78f, 0.92f, 1f);
                break;
            default:
                principal = new Color(0.48f, 0.67f, 0.27f);
                brilho = new Color(0.85f, 0.93f, 0.55f);
                break;
        }
    }
}
