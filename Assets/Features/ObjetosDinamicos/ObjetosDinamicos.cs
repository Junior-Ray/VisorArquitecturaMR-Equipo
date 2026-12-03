// GRUPO 2 – Integrante 4 (Coordinador): punto de entrada del módulo
// ------------------------------------------------------------------------------------------------
// Se crea solo al dar Play. La UI y la voz llaman SOLO a EjecutarTexto(texto).
// TODO (Integrante 4): panel World Space a la DERECHA del usuario (la izquierda es del minimapa),
//                      botones rápidos, campo de texto (solo Editor), tecla O para mostrar/ocultar.
// ------------------------------------------------------------------------------------------------
using UnityEngine;

public class ObjetosDinamicos : MonoBehaviour
{
    public static ObjetosDinamicos Instancia { get; private set; }

    private CatalogoObjetos catalogo;
    private ColocadorObjetos colocador;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Crear()
    {
        if (FindFirstObjectByType<ObjetosDinamicos>() != null) return;
        new GameObject("Modulo_ObjetosDinamicos").AddComponent<ObjetosDinamicos>();
    }

    void Awake()
    {
        Instancia = this;
        colocador = gameObject.AddComponent<ColocadorObjetos>();
        catalogo = Resources.Load<CatalogoObjetos>(CatalogoObjetos.RutaResources);
        if (catalogo == null)
            Debug.LogWarning("[G2 Objetos] Falta el asset Resources/" + CatalogoObjetos.RutaResources);
    }

    /// <summary>Única entrada para texto escrito, botones y voz.</summary>
    public void EjecutarTexto(string texto)
    {
        VisorArquitecturaManager visor = VisorArquitecturaManager.Instancia;
        if (visor == null) return;

        if (visor.ModoActual == ModoVisor.SinModelo) { visor.MostrarMensaje("Primero carga un modelo."); return; }
        if (visor.ModoActual == ModoVisor.Maqueta) { visor.MostrarMensaje("Sal del Modo Maqueta para colocar objetos."); return; }

        Comando c = InterpreteComandos.Interpretar(texto, catalogo);
        switch (c.accion)
        {
            case AccionComando.Colocar:
                EntradaObjeto e = catalogo != null ? catalogo.BuscarPorId(c.idObjeto) : null;
                visor.MostrarMensaje(colocador.Colocar(e) ? "Objeto colocado: " + c.idObjeto : "No se pudo colocar: " + c.idObjeto);
                break;
            case AccionComando.EliminarUltimo:
                colocador.EliminarUltimo();
                visor.MostrarMensaje("Último objeto eliminado.");
                break;
            case AccionComando.EliminarTodo:
                colocador.EliminarTodo();
                visor.MostrarMensaje("Objetos eliminados.");
                break;
            case AccionComando.Rotar:
                colocador.RotarUltimo(90f);
                break;
            default:
                visor.MostrarMensaje("No entendí: \"" + texto + "\"");
                break;
        }
    }
}
