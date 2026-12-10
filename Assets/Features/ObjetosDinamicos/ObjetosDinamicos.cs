// GRUPO 2 – Integrante 5 (Coordinador): punto de entrada del módulo
// ------------------------------------------------------------------------------------------------
// Se crea solo al dar Play. La UI y la voz llaman SOLO a EjecutarTexto(texto).
//   - PanelObjetos: panel World Space abajo a la DERECHA (la izquierda es del minimapa). Tecla O /
//     clic del stick izquierdo para mostrar/ocultar.
//   - ConsolaTexto (solo Editor): Enter abre una caja de texto.
//   - Voz: cualquier componente que implemente IFuenteVoz y se registre con RegistrarFuenteVoz
//     (hoy VozEditor en Windows; mañana voz en Quest) aparece como botón "Voz" en el panel.
// ------------------------------------------------------------------------------------------------
using UnityEngine;

public class ObjetosDinamicos : MonoBehaviour
{
    public static ObjetosDinamicos Instancia { get; private set; }

    [Tooltip("Grados que gira el último objeto con el comando \"girar\".")]
    public float gradosGiro = 90f;

    private CatalogoObjetos catalogo;
    private ColocadorObjetos colocador;
    private PanelObjetos panel;

    /// <summary>Catálogo cargado de Resources (null si falta el asset).</summary>
    public CatalogoObjetos Catalogo => catalogo;

    public ColocadorObjetos Colocador => colocador;

    /// <summary>Fuente de voz registrada (null si no hay voz en esta plataforma).</summary>
    public IFuenteVoz FuenteVoz { get; private set; }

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

#if UNITY_EDITOR
        gameObject.AddComponent<ConsolaTexto>();
#endif
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        // Se registra solo como IFuenteVoz; fuera de Windows no hay botón Voz.
        gameObject.AddComponent<VozEditor>();
#endif
        // El panel se arma en su Start, cuando ya se registró la voz.
        panel = gameObject.AddComponent<PanelObjetos>();
    }

    void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
    }

    /// <summary>La voz (u otra entrada) se anuncia aquí para que el panel muestre su botón.</summary>
    public void RegistrarFuenteVoz(IFuenteVoz fuente) { FuenteVoz = fuente; }

    /// <summary>Única entrada para texto escrito, botones y voz.</summary>
    public void EjecutarTexto(string texto)
    {
        VisorArquitecturaManager visor = VisorArquitecturaManager.Instancia;
        if (visor == null) return;

        if (visor.ModoActual == ModoVisor.SinModelo) { Responder("Primero carga un modelo."); return; }
        if (visor.ModoActual == ModoVisor.Maqueta) { Responder("Sal del Modo Maqueta para colocar objetos."); return; }

        Comando c = InterpreteComandos.Interpretar(texto, catalogo);
        switch (c.accion)
        {
            case AccionComando.Colocar:
                EntradaObjeto e = catalogo != null ? catalogo.BuscarPorId(c.idObjeto) : null;
                string nombre = e != null ? e.NombreVisible : c.idObjeto;
                if (colocador.Colocar(e)) Responder("Se colocó: " + nombre);
                else Responder("No se pudo colocar " + nombre + ". " + colocador.UltimoError);
                break;
            case AccionComando.EliminarUltimo:
                if (colocador.Cantidad == 0) { Responder("No hay objetos para eliminar."); break; }
                colocador.EliminarUltimo();
                Responder("Se eliminó el último objeto.");
                break;
            case AccionComando.EliminarTodo:
                int n = colocador.Cantidad;
                if (n == 0) { Responder("No hay objetos para eliminar."); break; }
                colocador.EliminarTodo();
                Responder(n == 1 ? "Se eliminó 1 objeto." : "Se eliminaron " + n + " objetos.");
                break;
            case AccionComando.Rotar:
                if (colocador.Cantidad == 0) { Responder("No hay objetos para girar."); break; }
                colocador.RotarUltimo(gradosGiro);
                Responder("Se giró el último objeto.");
                break;
            default:
                Responder(catalogo == null ? "Falta el catálogo de objetos." : "No entendí: \"" + texto + "\"");
                break;
        }
    }

    /// <summary>Muestra el resultado en la barra de estado del visor y en el panel.</summary>
    public void Responder(string mensaje)
    {
        VisorArquitecturaManager visor = VisorArquitecturaManager.Instancia;
        if (visor != null) visor.MostrarMensaje(mensaje);
        else Debug.Log("[G2 Objetos] " + mensaje);
        MostrarEnPanel(mensaje);
    }

    /// <summary>Solo en la línea de respuesta del panel (para "Escuchando..." y textos parciales).</summary>
    public void MostrarEnPanel(string mensaje)
    {
        if (panel != null) panel.MostrarRespuesta(mensaje);
    }
}
