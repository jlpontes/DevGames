using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Liga a cena com a classe Batalha: le os botoes e atualiza a tela.
// As regras ficam todas na Batalha; aqui so se mede o tempo da reacao e se mostra o resultado.
//
// Um golpe na tela:
// 1. o atacante escolhe o golpe e se prepara
// 2. abre a janela de reacao do defensor (barra com marcador); ele clica ou aperta Espaco
// 3. a Batalha resolve o golpe ja sabendo a reacao, e so entao o impacto aparece
//    (erro, desvio, bloqueio do Tanque ou contra-ataque)
// 4. no fim da rodada aparecem os efeitos e, a cada 3 rodadas, a troca de arena
public class ControladorBatalha : MonoBehaviour
{
    // usadas so quando a cena abre direto no editor, sem passar pela Selecao
    [Header("Equipes de teste (3 personagens cada)")]
    public DadosPersonagem[] equipeJogador1 = new DadosPersonagem[3];
    public DadosPersonagem[] equipeJogador2 = new DadosPersonagem[3];

    [Header("Arena")]
    public PersonagemNaArena personagemJogador1;
    public PersonagemNaArena personagemJogador2;
    public IconesTipo icones;
    public DadosPersonagem[] elenco; // os 9 personagens: o maior atributo enche a barra
    public SpriteRenderer fundoArena;
    public Sprite[] spritesArena = new Sprite[4]; // na ordem de Arenas.TODAS: Mar, Vulcao, Floresta, Lua

    [Header("Paineis de cima")]
    public PainelJogador painelJogador1;
    public PainelJogador painelJogador2;
    public TMP_Text textoRodada;

    [Header("Menu de acoes")]
    public RectTransform painelMenu;
    public TMP_Text textoVez;
    public GameObject grupoPrincipal;
    public GameObject grupoHabilidade;
    public GameObject grupoTrocar;
    public GameObject grupoItens;
    public Button botaoHabilidade;
    public Button botaoItens;
    public Button botaoTrocar;
    public Button botaoVoltar;
    public Vector2 tamanhoPrincipal = new Vector2(720, 216);
    public Vector2 tamanhoHabilidade = new Vector2(720, 420);
    public Vector2 tamanhoTrocar = new Vector2(1002, 444);
    public Vector2 tamanhoItens = new Vector2(900, 312);
    public BotaoAcao[] acoesGolpe = new BotaoAcao[3]; // basico, tecnica, especial
    public CartaoTroca[] cartoesTroca = new CartaoTroca[3];
    public BotaoItem[] acoesItem = new BotaoItem[4]; // na ordem de Itens.TODOS

    [Header("Registro")]
    public Button botaoRegistro;
    public GameObject painelRegistro;
    public TMP_Text textoMensagens;
    public int linhasNoRegistro = 8;

    [Header("Destaque e numeros")]
    public RectTransform areaCanvas;
    public RectTransform indicadorVez;       // seta sobre quem joga
    public TMP_Text modeloTextoFlutuante;    // copiado para cada dano e aviso
    public Color[] coresJogador = { new Color(0.93f, 0.52f, 0.14f), new Color(0.27f, 0.65f, 0.78f) };

    [Header("Janela de reacao")]
    public Vector2 posicaoDaBarra = new Vector2(0, 200); // a partir do centro da tela
    public float larguraDaBarra = 520f;

    [Header("Sair no meio da luta")]
    public Button botaoMenu;
    public GameObject confirmacaoMenu;
    public Button botaoConfirmarSaida;
    public Button botaoCancelarSaida;

    [Header("Resultado")]
    public GameObject painelResultado;
    public TMP_Text textoVencedor;
    public AnimacaoUI[] retratosVencedor = new AnimacaoUI[3];
    public Button botaoRevanche;
    public Button botaoTrocarPersonagens;
    public Button botaoMenuResultado;
    public TMP_Text textoRecompensa;

    enum Submenu { Principal, Habilidade, Trocar, Itens }

    // altura da cabeca acima do pe, em unidades do mundo (sprite de 128 texels, PPU 96, escala 2)
    const float ALTURA_CABECA = 2.2f;
    // antes do marcador partir: o clique que escolheu o golpe nao conta como reacao
    const float ESPERA_DA_BARRA = 0.35f;

    static readonly Color COR_DANO = new Color(1f, 0.42f, 0.29f);
    static readonly Color COR_CURA = new Color(0.48f, 0.67f, 0.27f);
    static readonly Color COR_POCAO = new Color(0.97f, 0.75f, 0.38f);
    static readonly Color COR_DESVIO = new Color(0.45f, 0.80f, 1f);
    static readonly Color COR_CONTRA = new Color(1f, 0.82f, 0.30f);
    static readonly Color COR_EFEITO = new Color(0.95f, 0.45f, 0.32f);
    static readonly Color COR_ZONA_BOA = new Color(0.20f, 0.64f, 0.98f, 0.92f);
    static readonly Color COR_ESPECIAL = new Color(0.96f, 0.28f, 0.18f);

    Batalha batalha;
    bool animando; // enquanto o golpe aparece na tela, os botoes ficam travados
    Submenu submenu = Submenu.Principal;
    int[] maximos = new int[3]; // maior ataque, defesa e velocidade do elenco
    Perfil perfil;
    bool recompensaDada;

    TMP_Text textoArena;       // embaixo da rodada: arena atual e quando muda
    int finsDeRodadaVistos;    // para mostrar os efeitos de cada fim de rodada uma vez so
    int rodadaDaArenaVista;    // para anunciar cada troca de arena uma vez so
    int ultimoAgindo = -1;               // para tocar o "sua vez" so quando a vez muda
    bool[] especialPronto = new bool[2]; // para tocar o som da barra cheia uma vez
    EfeitosDeImpacto efeitos;            // tremor, pausa no impacto, faiscas e clarao

    void Start()
    {
        DadosPersonagem[] equipe1 = equipeJogador1;
        DadosPersonagem[] equipe2 = equipeJogador2;
        // vindo da Selecao, as equipes escolhidas tem prioridade sobre as de teste
        if (PartidaAtual.TemEquipes)
        {
            equipe1 = PartidaAtual.Equipe(0);
            equipe2 = PartidaAtual.Equipe(1);
        }

        if (!EquipeCompleta(equipe1) || !EquipeCompleta(equipe2))
        {
            Debug.LogError("Coloque 3 personagens em cada equipe no Inspector do ControladorBatalha.");
            return;
        }

        // um perfil so no aparelho: as evolucoes valem para os dois lados
        perfil = PerfilSalvo.Atual;

        // os itens separados na Selecao, ajustados ao estoque de agora
        // (numa revanche o estoque pode ter diminuido)
        Mochila mochila1 = new SelecaoItens(perfil.estoque, null, PartidaAtual.MochilaDe(0)).Mochila;
        Mochila mochila2 = new SelecaoItens(perfil.estoque, mochila1, PartidaAtual.MochilaDe(1)).Mochila;

        batalha = new Batalha(new Equipe(equipe1, perfil, mochila1), new Equipe(equipe2, perfil, mochila2),
            new System.Random(), true);

        foreach (DadosPersonagem p in elenco)
        {
            Atributos a = perfil.AtributosDe(p);
            maximos[0] = Mathf.Max(maximos[0], a.ataque);
            maximos[1] = Mathf.Max(maximos[1], a.defesa);
            maximos[2] = Mathf.Max(maximos[2], a.velocidade);
        }

        botaoHabilidade.onClick.AddListener(() => AbrirSubmenu(Submenu.Habilidade));
        botaoTrocar.onClick.AddListener(() => AbrirSubmenu(Submenu.Trocar));
        botaoItens.onClick.AddListener(() => AbrirSubmenu(Submenu.Itens));
        foreach (BotaoItem b in acoesItem)
        {
            TipoItem tipo = b.tipo;
            b.botao.onClick.AddListener(() => UsarItem(tipo));
        }
        botaoVoltar.onClick.AddListener(() => AbrirSubmenu(Submenu.Principal));
        acoesGolpe[0].botao.onClick.AddListener(() => UsarGolpe(TipoGolpe.Basico));
        acoesGolpe[1].botao.onClick.AddListener(() => UsarGolpe(TipoGolpe.Tecnica));
        acoesGolpe[2].botao.onClick.AddListener(() => UsarGolpe(TipoGolpe.Especial));
        for (int i = 0; i < cartoesTroca.Length; i++)
        {
            int indice = i; // copia para o lambda nao pegar o valor final do i
            cartoesTroca[i].botao.onClick.AddListener(() => TrocarPersonagem(indice));
        }

        botaoRegistro.onClick.AddListener(() => painelRegistro.SetActive(!painelRegistro.activeSelf));
        botaoMenu.onClick.AddListener(() => confirmacaoMenu.SetActive(true));
        botaoCancelarSaida.onClick.AddListener(() => confirmacaoMenu.SetActive(false));
        botaoConfirmarSaida.onClick.AddListener(() => SceneManager.LoadScene(Cenas.MENU));
        // revanche: recarrega a cena, que monta uma Batalha nova com as mesmas equipes
        botaoRevanche.onClick.AddListener(() => SceneManager.LoadScene(Cenas.BATALHA));
        botaoTrocarPersonagens.onClick.AddListener(() => SceneManager.LoadScene(Cenas.SELECAO));
        botaoMenuResultado.onClick.AddListener(() => SceneManager.LoadScene(Cenas.MENU));

        painelRegistro.SetActive(false);
        confirmacaoMenu.SetActive(false);
        painelResultado.SetActive(false);
        modeloTextoFlutuante.gameObject.SetActive(false);

        efeitos = new GameObject("EfeitosDeImpacto").AddComponent<EfeitosDeImpacto>();
        efeitos.Configurar(Camera.main, personagemJogador1.GetComponent<SpriteRenderer>().sharedMaterial, areaCanvas);

        textoArena = CriarTextoArena();
        if (batalha.ArenaAtual.HasValue)
            MostrarFundo(batalha.ArenaAtual.Value);

        personagemJogador1.Mostrar(batalha.Equipes[0].Ativo.Dados);
        personagemJogador2.Mostrar(batalha.Equipes[1].Ativo.Dados);
        AtualizarTela();

        // a musica e a da arena sorteada no inicio e nao muda nas trocas de arena
        Arena arenaInicial = batalha.ArenaAtual.HasValue ? batalha.ArenaAtual.Value : Arena.Floresta;
        TocadorAudio.Instancia.TocarMusica(CatalogoSons.MusicaDaArena(arenaInicial));
        StartCoroutine(VozesDeEntrada());
    }

    // os dois titulares se apresentam, um depois do outro
    IEnumerator VozesDeEntrada()
    {
        yield return new WaitForSeconds(0.3f);
        TocadorAudio.Instancia.TocarEfeito(CatalogoSons.Voz(batalha.Equipes[0].Ativo.Dados, MomentoVoz.Entrada));
        yield return new WaitForSeconds(0.8f);
        TocadorAudio.Instancia.TocarEfeito(CatalogoSons.Voz(batalha.Equipes[1].Ativo.Dados, MomentoVoz.Entrada));
    }

    bool EquipeCompleta(DadosPersonagem[] equipe)
    {
        if (equipe == null || equipe.Length != 3)
            return false;
        foreach (DadosPersonagem p in equipe)
        {
            if (p == null)
                return false;
        }
        return true;
    }

    // (o nome nao e "Arena" porque esse e o tipo do ambiente)
    PersonagemNaArena NaArena(int jogador)
    {
        return jogador == 0 ? personagemJogador1 : personagemJogador2;
    }

    // quem precisa agir agora: o dono do derrotado ou o jogador da vez
    int JogadorAgindo()
    {
        if (batalha.AguardandoSubstituto())
            return batalha.PrecisaDeSubstituto(0) ? 0 : 1;
        return batalha.JogadorDaVez;
    }

    void AbrirSubmenu(Submenu novo)
    {
        if (animando)
            return;
        submenu = novo;
        AtualizarTela();
    }

    // ---------- golpe ----------

    void UsarGolpe(TipoGolpe golpe)
    {
        if (animando || batalha == null || !batalha.PodeAtacar(golpe))
            return;

        submenu = Submenu.Principal;
        StartCoroutine(Golpe(golpe));
    }

    IEnumerator Golpe(TipoGolpe golpe)
    {
        animando = true;
        AtualizarTela(); // fecha o submenu ja travado

        int atacante = batalha.JogadorDaVez;
        int defensor = 1 - atacante;
        JanelaReacao janela = batalha.JanelaDoDefensor(golpe);
        string nomeGolpe = batalha.Equipes[atacante].Ativo.Dados.NomeDoGolpe(golpe);

        NaArena(atacante).Preparar();
        Reacao reacao = Reacao.Errou;
        yield return JanelaDeReacao(defensor, nomeGolpe, janela, r => reacao = r);

        // a regra resolve ja sabendo a reacao; so depois o impacto aparece
        batalha.Atacar(golpe, reacao);
        yield return MostrarGolpe(batalha.UltimoAtaque);
        yield return DepoisDaAcao();
    }

    // Barra com o marcador correndo ate o fim. A zona azul (desvio) e a dourada (contra-ataque)
    // ficam em volta do ponto de impacto, sorteado a cada golpe. Vale so o primeiro clique.
    IEnumerator JanelaDeReacao(int defensor, string nomeGolpe, JanelaReacao janela, System.Action<Reacao> responder)
    {
        RectTransform raiz = NovoRetangulo("JanelaReacao", areaCanvas, Vector2.zero, new Vector2(4000, 4000),
            new Color(0f, 0f, 0f, janela.Especial ? 0.25f : 0.12f), true);
        raiz.SetAsLastSibling();
        CapturaClique captura = raiz.gameObject.AddComponent<CapturaClique>();

        float largura = larguraDaBarra;
        const float altura = 22f;
        string titulo = "Jogador " + (defensor + 1) + ": "
            + (janela.Especial ? "defenda o especial!" : "defenda " + nomeGolpe + "!");
        NovoTexto(raiz, titulo, posicaoDaBarra + new Vector2(0, 56), 40, janela.Especial ? COR_ESPECIAL : COR_CONTRA);
        NovoTexto(raiz, janela.Especial
                ? "Clique ou Espaço no impacto · só dá para desviar"
                : "Clique ou Espaço no impacto · azul desvia, dourado contra-ataca",
            posicaoDaBarra + new Vector2(0, -44), 24, Color.white);

        RectTransform barra = NovoRetangulo("Barra", raiz, posicaoDaBarra, new Vector2(largura + 6, altura + 6),
            new Color(0f, 0f, 0f, 0.75f), false);
        float alvo = Random.Range(0.55f, 0.85f);
        float xAlvo = (alvo - 0.5f) * largura;
        float larguraBoa = Mathf.Min(1f, 2f * janela.Bom / janela.Travessia) * largura;
        NovoRetangulo("Desvio", barra, new Vector2(xAlvo, 0), new Vector2(larguraBoa, altura - 6), COR_ZONA_BOA, false);
        if (janela.Perfeito > 0f)
        {
            float larguraPerfeita = Mathf.Min(1f, 2f * janela.Perfeito / janela.Travessia) * largura;
            NovoRetangulo("Contra", barra, new Vector2(xAlvo, 0), new Vector2(larguraPerfeita, altura - 6), COR_CONTRA, false);
        }
        RectTransform marcador = NovoRetangulo("Marcador", barra, new Vector2(-largura * 0.5f, 0), new Vector2(6, altura + 16),
            Color.white, false);

        yield return new WaitForSeconds(ESPERA_DA_BARRA);
        captura.Clicou = false;

        float impacto = alvo * janela.Travessia;
        float erro = float.PositiveInfinity;
        for (float t = 0f; t <= janela.Travessia; t += Time.deltaTime)
        {
            marcador.anchoredPosition = new Vector2((t / janela.Travessia - 0.5f) * largura, 0);
            if (Apertou(captura))
            {
                erro = t - impacto;
                break;
            }
            yield return null;
        }

        yield return new WaitForSeconds(0.12f); // o marcador fica parado um instante onde o jogador clicou
        Destroy(raiz.gameObject);
        responder(Reacoes.Avaliar(erro, janela));
    }

    static bool Apertou(CapturaClique captura)
    {
        bool tecla = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
        bool clique = captura.Clicou;
        captura.Clicou = false;
        return tecla || clique;
    }

    // A regra ja foi aplicada pela Batalha. Aqui so mostra na tela:
    // o atacante faz o golpe, e o defensor apanha, desvia, bloqueia ou devolve.
    IEnumerator MostrarGolpe(ResultadoAtaque resultado)
    {
        int atacante = resultado.Atacante;
        int defensor = 1 - atacante;
        bool especial = resultado.Golpe == TipoGolpe.Especial;
        DadosPersonagem dadosAtacante = batalha.Equipes[atacante].Ativo.Dados;
        DadosPersonagem dadosDefensor = batalha.Equipes[defensor].Ativo.Dados;

        NaArena(atacante).Atacar(especial);
        TocadorAudio.Instancia.TocarEfeitos(CatalogoSons.SonsDoGolpe(resultado, dadosAtacante));
        if (resultado.Reforcou)
        {
            string texto = resultado.ReforcoDeAtaque ? "Ataque +15%" : "Defesa +15%";
            StartCoroutine(Flutuar(texto, Cabeca(atacante), 40, COR_POCAO, 0f));
        }

        yield return new WaitForSeconds(especial ? 0.5f : 0.3f);

        Vector2 cabeca = Cabeca(defensor);
        if (resultado.Reacao == Reacao.Errou)
        {
            if (resultado.Derrotou)
                NaArena(defensor).Derrotado();
            else
                NaArena(defensor).LevarDano();
            TocadorAudio.Instancia.TocarEfeitos(CatalogoSons.SonsDoAcerto(resultado, dadosDefensor));
            Impacto(atacante, defensor, dadosAtacante, ForcaDoGolpe(resultado.Golpe, resultado.Derrotou));

            // o numero nasce na altura da cabeca e sobe pouco, para nao entrar no painel de cima
            StartCoroutine(Flutuar("-" + resultado.Dano, cabeca, especial ? 80 : 64, COR_DANO, 0f, true));
            MostrarAviso(resultado.Saldo, cabeca);
            if (resultado.AplicouEfeito)
                StartCoroutine(Flutuar(Efeitos.Nome(resultado.Efeito) + "!", cabeca + new Vector2(0, 110), 36, COR_EFEITO, 0.25f));
            AtualizarTela(); // a barra de vida desce na hora do acerto
            yield return new WaitForSeconds(0.5f);
            yield break;
        }

        bool contra = resultado.Reacao == Reacao.ContraAtaque;
        bool bloqueio = !contra && batalha.Equipes[defensor].Ativo.Dados.classe == Classe.Tanque;
        string rotulo = contra ? "CONTRA-ATAQUE!" : bloqueio ? "BLOQUEIO" : "DESVIO";
        StartCoroutine(Flutuar(rotulo, cabeca, 48, contra ? COR_CONTRA : COR_DESVIO, 0f));
        TocadorAudio.Instancia.TocarEfeito(contra ? CatalogoSons.CONTRA_ATAQUE : CatalogoSons.DESVIO);
        AtualizarTela(); // stamina da reacao

        if (!contra)
        {
            NaArena(defensor).Desviar(bloqueio);
            if (bloqueio)
                efeitos.Impacto(NaArena(defensor).Peito, NaArena(atacante).Frente, COR_DESVIO, Color.white,
                    EfeitosDeImpacto.BLOQUEIO);
            else
                efeitos.Faiscas(NaArena(defensor).Peito, NaArena(atacante).Frente, Color.white, COR_DESVIO, 8);
            yield return new WaitForSeconds(0.55f);
            yield break;
        }

        // contra-ataque: o defensor devolve com o golpe basico
        yield return new WaitForSeconds(0.25f);
        NaArena(defensor).Atacar(false);
        yield return new WaitForSeconds(0.3f);

        if (resultado.ContraDerrotou)
            NaArena(atacante).Derrotado();
        else
            NaArena(atacante).LevarDano();
        TocadorAudio.Instancia.TocarEfeitos(CatalogoSons.SonsDoContraAtaque(resultado, dadosAtacante));
        Impacto(defensor, atacante, dadosDefensor, ForcaDoGolpe(TipoGolpe.Basico, resultado.ContraDerrotou));
        Vector2 cabecaAtacante = Cabeca(atacante);
        StartCoroutine(Flutuar("-" + resultado.DanoContra, cabecaAtacante, 64, COR_CONTRA, 0f, true));
        MostrarAviso(resultado.SaldoContra, cabecaAtacante);
        AtualizarTela();
        yield return new WaitForSeconds(0.5f);
    }

    // tremor, pausa e faiscas na cor do elemento de quem bateu
    void Impacto(int quemBateu, int quemApanhou, DadosPersonagem dadosDeQuemBateu, EfeitosDeImpacto.Forca forca)
    {
        EfeitosDeImpacto.CoresDoElemento(dadosDeQuemBateu.elemento, out Color principal, out Color brilho);
        efeitos.Impacto(NaArena(quemApanhou).Peito, NaArena(quemBateu).Frente, principal, brilho, forca);
    }

    static EfeitosDeImpacto.Forca ForcaDoGolpe(TipoGolpe golpe, bool derrotou)
    {
        if (derrotou)
            return EfeitosDeImpacto.NOCAUTE;
        if (golpe == TipoGolpe.Especial)
            return EfeitosDeImpacto.GOLPE_ESPECIAL;
        return golpe == TipoGolpe.Tecnica ? EfeitosDeImpacto.GOLPE_TECNICA : EfeitosDeImpacto.GOLPE_BASICO;
    }

    void MostrarAviso(int saldo, Vector2 cabeca)
    {
        string aviso = Efetividade.Rotulo(saldo);
        if (aviso == null)
            return;
        Color cor = saldo > 0 ? new Color(0.97f, 0.75f, 0.38f) : new Color(0.6f, 0.65f, 0.75f);
        StartCoroutine(Flutuar(aviso, cabeca + new Vector2(0, 60), 40, cor, 0.1f));
    }

    // Depois de qualquer acao: efeitos do fim da rodada, troca de arena e, se acabou, o resultado
    IEnumerator DepoisDaAcao()
    {
        animando = true;

        if (batalha.FinsDeRodada != finsDeRodadaVistos)
        {
            finsDeRodadaVistos = batalha.FinsDeRodada;
            if (batalha.EfeitosDaRodada.Count > 0)
                yield return MostrarEfeitosDaRodada(batalha.EfeitosDaRodada);
        }

        yield return MostrarMudancaDeArena();

        animando = false;
        AtualizarTela();

        if (batalha.Terminou)
            StartCoroutine(MostrarResultado());
    }

    // so os personagens na arena ganham numero; o que aconteceu no banco fica no registro
    IEnumerator MostrarEfeitosDaRodada(List<DanoDeEfeito> danos)
    {
        yield return new WaitForSeconds(0.2f);
        int[] empilhados = new int[2];
        bool mostrou = false;
        foreach (DanoDeEfeito d in danos)
        {
            if (d.Indice != batalha.Equipes[d.Jogador].IndiceAtivo)
                continue;
            Vector2 cabeca = Cabeca(d.Jogador) + new Vector2(0, 50 * empilhados[d.Jogador]);
            empilhados[d.Jogador]++;
            StartCoroutine(Flutuar("-" + d.Dano + " " + Efeitos.Nome(d.Tipo), cabeca, 44, COR_EFEITO, 0f));
            if (d.Derrotou)
                NaArena(d.Jogador).Derrotado();
            else
                NaArena(d.Jogador).LevarDano();
            efeitos.Impacto(NaArena(d.Jogador).Peito, -NaArena(d.Jogador).Frente, COR_EFEITO, COR_POCAO,
                d.Derrotou ? EfeitosDeImpacto.NOCAUTE : EfeitosDeImpacto.EFEITO_DA_RODADA);
            TocadorAudio.Instancia.TocarEfeitos(
                CatalogoSons.SonsDoEfeito(d, batalha.Equipes[d.Jogador].Lutadores[d.Indice].Dados));
            mostrou = true;
        }
        AtualizarTela();
        if (mostrou)
            yield return new WaitForSeconds(0.7f);
    }

    IEnumerator MostrarMudancaDeArena()
    {
        if (batalha.Terminou || !batalha.ArenaMudouNestaRodada || batalha.Rodada == rodadaDaArenaVista)
            yield break;
        rodadaDaArenaVista = batalha.Rodada;

        Arena arena = batalha.ArenaAtual.Value;
        StartCoroutine(SomDaRoleta());
        MostrarFundo(arena);
        StartCoroutine(AcenderFundo());
        StartCoroutine(Flutuar("Arena: " + Arenas.Nome(arena), new Vector2(0, 120), 72, COR_POCAO, 0f));
        StartCoroutine(Flutuar(Arenas.Descricao(arena), new Vector2(0, 50), 40, Color.white, 0.1f));
        AtualizarTela();
        yield return new WaitForSeconds(1.1f);
    }

    // tique de roleta cada vez mais devagar e, no fim, o som da arena revelada
    IEnumerator SomDaRoleta()
    {
        float intervalo = 0.05f;
        for (int i = 0; i < 7; i++)
        {
            TocadorAudio.Instancia.TocarEfeito(CatalogoSons.ROLETA_TIQUE);
            yield return new WaitForSeconds(intervalo);
            intervalo *= 1.35f;
        }
        TocadorAudio.Instancia.TocarEfeito(CatalogoSons.REVELACAO);
    }

    void MostrarFundo(Arena arena)
    {
        int i = (int)arena;
        if (fundoArena == null || spritesArena == null || i >= spritesArena.Length || spritesArena[i] == null)
            return;
        fundoArena.sprite = spritesArena[i];
    }

    // o fundo novo entra escuro e clareia
    IEnumerator AcenderFundo()
    {
        if (fundoArena == null)
            yield break;
        Color escuro = new Color(0.3f, 0.3f, 0.35f);
        const float duracao = 0.5f;
        for (float t = 0f; t < duracao; t += Time.deltaTime)
        {
            fundoArena.color = Color.Lerp(escuro, Color.white, t / duracao);
            yield return null;
        }
        fundoArena.color = Color.white;
    }

    // ---------- itens e troca ----------

    void UsarItem(TipoItem tipo)
    {
        if (animando || batalha == null)
            return;

        if (!batalha.UsarItem(tipo))
            return;

        // o item sai do estoque do perfil so quando e usado
        perfil.Consumir(tipo);
        PerfilSalvo.Salvar();

        submenu = Submenu.Principal;
        StartCoroutine(MostrarItem(batalha.UltimoItem));
    }

    IEnumerator MostrarItem(ResultadoItem resultado)
    {
        animando = true;
        AtualizarTela();
        TocadorAudio.Instancia.TocarEfeito(CatalogoSons.SomDoItem(resultado.Tipo));

        Vector2 cabeca = Cabeca(resultado.Jogador);
        if (resultado.Tipo == TipoItem.KitMedico)
            StartCoroutine(Flutuar("+" + resultado.Cura, cabeca, 64, COR_CURA, 0f));
        else if (resultado.Tipo == TipoItem.Remedio)
            StartCoroutine(Flutuar("Curado!", cabeca, 44, COR_CURA, 0f));
        else
        {
            string texto = resultado.Tipo == TipoItem.PocaoAtaque ? "Ataque +30%" : "Defesa +30%";
            StartCoroutine(Flutuar(texto, cabeca, 44, COR_POCAO, 0f));
        }
        AtualizarTela(); // a barra de vida sobe na hora

        yield return new WaitForSeconds(0.7f);
        yield return DepoisDaAcao();
    }

    void TravarBotoes()
    {
        botaoHabilidade.interactable = false;
        botaoItens.interactable = false;
        botaoTrocar.interactable = false;
        botaoVoltar.interactable = false;
        foreach (BotaoAcao b in acoesGolpe) b.botao.interactable = false;
        foreach (CartaoTroca c in cartoesTroca) c.botao.interactable = false;
        foreach (BotaoItem b in acoesItem) b.botao.interactable = false;
    }

    void TrocarPersonagem(int indice)
    {
        if (animando || batalha == null)
            return;

        // depois de uma derrota, a troca serve para escolher quem entra
        int jogador = JogadorAgindo();
        bool feito = batalha.AguardandoSubstituto()
            ? batalha.EscolherSubstituto(jogador, indice)
            : batalha.Trocar(indice);

        if (feito)
        {
            DadosPersonagem entrou = batalha.Equipes[jogador].Ativo.Dados;
            NaArena(jogador).Mostrar(entrou);
            submenu = Submenu.Principal;
            TocadorAudio.Instancia.TocarEfeito(CatalogoSons.TROCA);
            TocadorAudio.Instancia.TocarEfeito(CatalogoSons.Voz(entrou, MomentoVoz.Entrada));
            // a troca pode fechar a rodada (efeitos) e o substituto pode abrir uma nova (arena)
            StartCoroutine(DepoisDaAcao());
        }
        AtualizarTela();
    }

    // ---------- tela ----------

    void AtualizarTela()
    {
        int agindo = batalha.Terminou ? -1 : JogadorAgindo();
        painelJogador1.Atualizar(batalha.Equipes[0], agindo == 0, icones, batalha.Rodada);
        painelJogador2.Atualizar(batalha.Equipes[1], agindo == 1, icones, batalha.Rodada);
        textoRodada.text = "Rodada " + batalha.Rodada;
        AtualizarTextoArena();
        MostrarUltimasMensagens(linhasNoRegistro);
        TocarAvisos(agindo);

        if (batalha.Terminou)
        {
            if (batalha.Empate)
            {
                textoVez.text = "Empate!";
                textoVez.color = Color.white;
            }
            else
            {
                textoVez.text = "Jogador " + (batalha.Vencedor + 1) + " venceu!";
                textoVez.color = coresJogador[batalha.Vencedor];
            }
            MostrarSubmenu(Submenu.Principal, false);
            TravarBotoes();
            return;
        }

        // na escolha de substituto o Trocar abre direto, sem Voltar
        bool escolhendoSubstituto = batalha.AguardandoSubstituto();
        Submenu visivel = escolhendoSubstituto ? Submenu.Trocar : submenu;
        MostrarSubmenu(visivel, !escolhendoSubstituto && visivel != Submenu.Principal);

        textoVez.text = escolhendoSubstituto
            ? "Jogador " + (agindo + 1) + ", escolha quem entra"
            : "Vez do Jogador " + (agindo + 1);
        textoVez.color = coresJogador[agindo];

        Equipe equipe = batalha.Equipes[agindo];

        botaoHabilidade.interactable = true;
        // sempre abre: sem itens, o submenu mostra tudo zerado
        botaoItens.interactable = !escolhendoSubstituto;
        bool podeTrocar = false;
        for (int i = 0; i < equipe.Lutadores.Count; i++)
            podeTrocar |= equipe.PodeTrocarPara(i);
        botaoTrocar.interactable = podeTrocar;
        botaoVoltar.interactable = true;

        // golpes do personagem ativo, com o tipo e o efeito embaixo do nome
        DadosPersonagem ativo = equipe.Ativo.Dados;
        TipoGolpe[] tipos = { TipoGolpe.Basico, TipoGolpe.Tecnica, TipoGolpe.Especial };
        for (int i = 0; i < 3; i++)
        {
            bool pode = !escolhendoSubstituto;
            string detalhe = DetalheDoGolpe(ativo, tipos[i]);
            if (tipos[i] == TipoGolpe.Especial)
            {
                pode = pode && equipe.EspecialDisponivel;
                if (!equipe.EspecialDisponivel)
                    detalhe = "Especial (carregando)";
            }
            acoesGolpe[i].Mostrar(ativo.NomeDoGolpe(tipos[i]), detalhe, pode);
        }

        // a equipe de quem age, com vida e atributos; so troca para vivo fora da arena
        for (int i = 0; i < cartoesTroca.Length; i++)
        {
            Lutador l = equipe.Lutadores[i];
            string estado = null;
            if (!l.EstaVivo) estado = "Derrotado";
            else if (i == equipe.IndiceAtivo) estado = "Na arena";
            cartoesTroca[i].Mostrar(l, maximos, icones, estado, equipe.PodeTrocarPara(i));
        }

        // itens que este jogador trouxe da Selecao
        foreach (BotaoItem b in acoesItem)
        {
            int quantidade = equipe.Mochila.Quantidade(b.tipo);
            string titulo = Itens.Nome(b.tipo) + (Itens.Disponivel(b.tipo) ? " (" + quantidade + ")" : "");
            string detalhe = !Itens.Disponivel(b.tipo) ? "Em breve"
                : b.tipo == TipoItem.KitMedico && quantidade > 0 && equipe.Ativo.VidaCheia ? "Vida cheia"
                : b.tipo == TipoItem.Remedio && quantidade > 0 && !equipe.Ativo.TemEfeitoNegativo ? "Sem efeitos"
                : EfeitoCurto(b.tipo);
            b.Mostrar(titulo, detalhe, !escolhendoSubstituto && batalha.PodeUsarItem(b.tipo));
        }

        if (animando)
            TravarBotoes();
    }

    // o que cada golpe faz alem do dano, pela classe (ver Efeitos)
    static string DetalheDoGolpe(DadosPersonagem p, TipoGolpe tipo)
    {
        string efeito = Efeitos.Nome(Efeitos.DoElemento(p.elemento));
        switch (tipo)
        {
            case TipoGolpe.Basico:
                return "Básico";
            case TipoGolpe.Tecnica:
                if (p.classe == Classe.Guerreiro) return "Técnica (Ataque +15%)";
                if (p.classe == Classe.Tanque) return "Técnica (Defesa +15%)";
                if (p.classe == Classe.Mago) return "Técnica (50% de " + efeito + ")";
                return "Técnica";
            default:
                return "Especial (" + efeito + ")";
        }
    }

    static string EfeitoCurto(TipoItem tipo)
    {
        switch (tipo)
        {
            case TipoItem.KitMedico: return "Cura metade da vida";
            case TipoItem.PocaoAtaque: return "Mais dano por 3 rodadas";
            case TipoItem.PocaoDefesa: return "Menos dano por 3 rodadas";
            default: return "Tira os efeitos";
        }
    }

    // embaixo do texto da rodada, no mesmo estilo e menor
    // "sua vez" quando a vez muda (fora das animacoes) e um som quando a barra de especial enche
    void TocarAvisos(int agindo)
    {
        for (int i = 0; i < 2; i++)
        {
            bool pronto = batalha.Equipes[i].EspecialDisponivel;
            if (pronto && !especialPronto[i])
                TocadorAudio.Instancia.TocarEfeito(CatalogoSons.STAMINA_CHEIA);
            especialPronto[i] = pronto;
        }

        if (animando || agindo < 0 || agindo == ultimoAgindo)
            return;
        if (ultimoAgindo != -1)
            TocadorAudio.Instancia.TocarEfeito(CatalogoSons.SUA_VEZ);
        ultimoAgindo = agindo;
    }

    TMP_Text CriarTextoArena()
    {
        if (textoRodada == null)
            return null;
        TMP_Text t = Instantiate(textoRodada, textoRodada.transform.parent);
        t.name = "Arena";
        RectTransform rt = t.rectTransform;
        rt.anchoredPosition = textoRodada.rectTransform.anchoredPosition + new Vector2(0, -rt.sizeDelta.y);
        t.enableAutoSizing = true;
        t.fontSizeMin = 12;
        t.fontSizeMax = textoRodada.fontSize * 0.75f;
        t.color = COR_POCAO;
        t.text = "";
        return t;
    }

    void AtualizarTextoArena()
    {
        if (textoArena == null)
            return;
        if (!batalha.ArenaAtual.HasValue)
        {
            textoArena.text = "";
            return;
        }
        int faltam = batalha.RodadasParaMudarArena;
        textoArena.text = Arenas.Nome(batalha.ArenaAtual.Value) + " · "
            + (faltam <= 1 ? "muda na próxima" : "muda em " + faltam);
    }

    void MostrarSubmenu(Submenu qual, bool comVoltar)
    {
        grupoPrincipal.SetActive(qual == Submenu.Principal);
        grupoHabilidade.SetActive(qual == Submenu.Habilidade);
        grupoTrocar.SetActive(qual == Submenu.Trocar);
        grupoItens.SetActive(qual == Submenu.Itens);
        botaoVoltar.gameObject.SetActive(comVoltar);
        painelMenu.sizeDelta = qual == Submenu.Principal ? tamanhoPrincipal
            : qual == Submenu.Habilidade ? tamanhoHabilidade
            : qual == Submenu.Itens ? tamanhoItens : tamanhoTrocar;
    }

    void MostrarUltimasMensagens(int quantidade)
    {
        List<string> registro = batalha.Registro;
        int inicio = Mathf.Max(0, registro.Count - quantidade);
        textoMensagens.text = string.Join("\n", registro.GetRange(inicio, registro.Count - inicio));
    }

    void LateUpdate()
    {
        if (batalha == null)
            return;

        // seta balancando sobre a cabeca de quem joga
        bool mostrar = !batalha.Terminou && !animando && !confirmacaoMenu.activeSelf;
        indicadorVez.gameObject.SetActive(mostrar);
        if (!mostrar)
            return;

        Vector3 cabeca = NaArena(JogadorAgindo()).transform.position + Vector3.up * (ALTURA_CABECA + 0.05f);
        float balanco = Mathf.Round(Mathf.Sin(Time.time * 5f) * 3f) * 3f; // passos de 1 texel
        indicadorVez.anchoredPosition = PontoNoCanvas(cabeca) + new Vector2(0, balanco);
    }

    Vector2 Cabeca(int jogador)
    {
        return PontoNoCanvas(NaArena(jogador).transform.position + Vector3.up * (ALTURA_CABECA - 0.2f));
    }

    // posicao na area da tela (origem no centro) de um ponto do mundo
    Vector2 PontoNoCanvas(Vector3 mundo)
    {
        Vector3 tela = Camera.main.WorldToScreenPoint(mundo);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(areaCanvas, tela, null, out Vector2 local);
        return local;
    }

    // retangulo de cor lisa, centrado em posicao (a partir do centro do pai)
    static RectTransform NovoRetangulo(string nome, Transform pai, Vector2 posicao, Vector2 tamanho, Color cor, bool recebeClique)
    {
        GameObject go = new GameObject(nome, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(pai, false);
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = posicao;
        rt.sizeDelta = tamanho;
        Image imagem = go.GetComponent<Image>();
        imagem.color = cor;
        imagem.raycastTarget = recebeClique;
        return rt;
    }

    // texto no estilo dos numeros flutuantes, parado
    TMP_Text NovoTexto(Transform pai, string texto, Vector2 posicao, float tamanho, Color cor)
    {
        TMP_Text t = Instantiate(modeloTextoFlutuante, pai);
        t.gameObject.SetActive(true);
        t.text = texto;
        t.fontSize = tamanho;
        t.color = cor;
        t.raycastTarget = false;
        t.alignment = TextAlignmentOptions.Center;
        RectTransform rt = t.rectTransform;
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = posicao;
        rt.sizeDelta = new Vector2(1400, tamanho * 1.6f);
        return t;
    }

    // numero ou aviso que sobe e some sobre o alvo
    // impacto: o numero nasce grande e treme um instante antes de subir (dano)
    IEnumerator Flutuar(string texto, Vector2 inicio, float tamanho, Color cor, float atraso, bool impacto = false)
    {
        if (atraso > 0f)
            yield return new WaitForSeconds(atraso);

        TMP_Text t = Instantiate(modeloTextoFlutuante, modeloTextoFlutuante.transform.parent);
        t.gameObject.SetActive(true);
        t.text = texto;
        t.fontSize = tamanho;
        RectTransform rt = t.rectTransform;

        const float duracao = 1.1f;
        for (float tempo = 0f; tempo < duracao; tempo += Time.deltaTime)
        {
            float p = tempo / duracao;
            rt.anchoredPosition = inicio + new Vector2(0, Mathf.Round(p * 60f / 3f) * 3f);
            if (impacto)
            {
                // 1,8x -> 1x nos primeiros 0,15 s, em degraus; e um tremor de 1 texel (3 unidades do canvas)
                float escala = tempo < 0.15f ? 1.8f - Mathf.Floor(tempo / 0.15f * 4f) * 0.2f : 1f;
                rt.localScale = new Vector3(escala, escala, 1f);
                if (tempo < 0.2f)
                    rt.anchoredPosition += new Vector2(Random.Range(-1, 2) * 3f, Random.Range(-1, 2) * 3f);
            }
            t.color = new Color(cor.r, cor.g, cor.b, p < 0.6f ? 1f : 1f - (p - 0.6f) / 0.4f);
            yield return null;
        }
        Destroy(t.gameObject);
    }

    IEnumerator MostrarResultado()
    {
        // o perfil e um so e toda partida PvP rende a vitoria; paga na hora,
        // antes da espera, para sair pelo Menu logo depois nao perder as moedas
        if (!recompensaDada)
        {
            recompensaDada = true;
            perfil.Ganhar(Recompensa.PARTIDA_PVP);
            PerfilSalvo.Salvar();
        }

        // deixa a animacao de derrota terminar antes de cobrir a arena
        yield return new WaitForSeconds(1.2f);

        textoRecompensa.text = "+" + Recompensa.PARTIDA_PVP + " moedas";

        // no empate (os dois caem pelos efeitos no mesmo fim de rodada) mostra a equipe do Jogador 1 apagada
        int mostrado = batalha.Empate ? 0 : batalha.Vencedor;
        if (batalha.Empate)
        {
            textoVencedor.text = "Empate!";
            textoVencedor.color = Color.white;
        }
        else
        {
            textoVencedor.text = "Vitória do Jogador " + (mostrado + 1) + "!";
            textoVencedor.color = coresJogador[mostrado];
        }

        List<Lutador> lutadores = batalha.Equipes[mostrado].Lutadores;
        for (int i = 0; i < retratosVencedor.Length; i++)
        {
            Lutador l = lutadores[i];
            Image imagem = retratosVencedor[i].GetComponent<Image>();
            if (l.EstaVivo)
            {
                retratosVencedor[i].Tocar(l.Dados.spritesParado);
                imagem.color = Color.white;
            }
            else
            {
                // caido: fica parado e apagado
                retratosVencedor[i].Tocar(new[] { l.Dados.spritesParado[0] });
                imagem.color = new Color(0.35f, 0.35f, 0.4f, 0.8f);
            }
        }
        painelResultado.SetActive(true);
        // vinheta de vitoria; no empate ninguem venceu, entao toca a de derrota
        TocadorAudio.Instancia.TocarMusica(batalha.Empate ? CatalogoSons.VINHETA_DERROTA : CatalogoSons.VINHETA_VITORIA, false);
        TocadorAudio.Instancia.TocarEfeito(CatalogoSons.MOEDAS);
    }
}
