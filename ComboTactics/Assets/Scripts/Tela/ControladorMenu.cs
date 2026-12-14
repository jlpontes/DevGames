using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Tela inicial com PvP e Loja. O modo Historia nao entra nesta versao: o botao fica
// escondido (em vez de "Em breve") para a primeira tela nao parecer inacabada.
public class ControladorMenu : MonoBehaviour
{
    public Button botaoPvP;
    public Button botaoHistoria;
    public Button botaoLoja;
    public TMP_Text textoSaldo;

    void Awake()
    {
        // voltar ao Menu descarta a partida anterior
        PartidaAtual.Limpar();
    }

    void Start()
    {
        botaoPvP.onClick.AddListener(AbrirSelecao);
        botaoLoja.onClick.AddListener(() => SceneManager.LoadScene(Cenas.LOJA));
        if (botaoHistoria != null)
            botaoHistoria.gameObject.SetActive(false);
        textoSaldo.text = PerfilSalvo.Atual.moedas.ToString();
    }

    void AbrirSelecao()
    {
        SceneManager.LoadScene(Cenas.SELECAO);
    }
}
