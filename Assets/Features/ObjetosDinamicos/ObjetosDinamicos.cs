// GRUPO 2 – Integrante 5 (Coordinador): punto de entrada del módulo
// ------------------------------------------------------------------------------------------------
// Se crea solo al dar Play. La UI y la voz llaman SOLO a EjecutarTexto(texto).
//   - PanelObjetos: panel World Space abajo a la DERECHA (la izquierda es del minimapa). Tecla O /
//     clic del stick izquierdo para mostrar/ocultar.
//   - ConsolaTexto (solo Editor): Enter abre una caja de texto.
//   - Voz: cualquier componente que implemente IFuenteVoz y se registre con RegistrarFuenteVoz
//     (hoy VozEditor en Windows; mañana voz en Quest) aparece como botón "Voz" en el panel.
//   - Catálogo HÍBRIDO (CATALOGO_HIBRIDO.md): se trabaja sobre una COPIA del asset (no se ensucia en
//     el Editor). Al iniciar se fusiona el manifiesto remoto (si hay urlManifiesto) y el panel se
//     rearma con los objetos nuevos. Los objetos remotos se descargan la primera vez que se piden.
// ------------------------------------------------------------------------------------------------
using System;
using UnityEngine;

public class ObjetosDinamicos : MonoBehaviour
{
    public static ObjetosDinamicos Instancia { get; private set; }

    [Tooltip("Grados que gira el último objeto con el comando \"girar\".")]
    public float gradosGiro = 90f;

    private CatalogoObjetos catalogo;
    private ColocadorObjetos colocador;
    private PanelObjetos panel;
    private CatalogoRemoto remoto;

    /// <summary>Se dispara cuando el catálogo cambió (por ejemplo, llegó el manifiesto remoto).</summary>
    public event Action OnCatalogoActualizado;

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
        CatalogoObjetos asset = Resources.Load<CatalogoObjetos>(CatalogoObjetos.RutaResources);
        if (asset == null)
            Debug.LogWarning("[G2 Objetos] Falta el asset Resources/" + CatalogoObjetos.RutaResources);
        else
        {
            // Copia en memoria: el catálogo remoto se fusiona aquí sin modificar el asset del proyecto.
            catalogo = Instantiate(asset);
            remoto = new CatalogoRemoto(catalogo);
        }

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

    async void Start()
    {
        if (remoto == null) return;
        int cambios = await remoto.CargarManifiestoAsync();
        if (this == null) return; // Se salió del Play mientras descargaba.
        if (cambios < 0)
        {
            Debug.LogWarning("[G2 Remoto] Catálogo en línea no disponible: " + remoto.UltimoError);
            return;
        }
        if (cambios == 0) return;
        Debug.Log("[G2 Remoto] Catálogo en línea: " + cambios + " objetos nuevos o actualizados" +
                  (remoto.ManifiestoDesdeCache ? " (copia guardada, sin conexión)." : "."));
        OnCatalogoActualizado?.Invoke();
    }

    void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
        if (remoto != null) remoto.Liberar();
        if (catalogo != null) Destroy(catalogo);
    }

    /// <summary>La voz (u otra entrada) se anuncia aquí para que el panel muestre su botón.</summary>
    public void RegistrarFuenteVoz(IFuenteVoz fuente) { FuenteVoz = fuente; }

    /// <summary>Única entrada para texto escrito, botones y voz.</summary>
    public void EjecutarTexto(string texto)
    {
        Comando c = InterpreteComandos.Interpretar(texto, catalogo);

        // Cambiar de pestaña solo toca la interfaz: vale en cualquier modo.
        if (c.accion == AccionComando.MostrarCategoria)
        {
            string nombre = panel != null ? panel.MostrarCategoria(c.idCategoria) : "";
            Responder(string.IsNullOrEmpty(nombre) ? "Esa categoría no tiene objetos." : "Mostrando: " + nombre);
            return;
        }

        if (!PuedeColocar()) return;
        switch (c.accion)
        {
            case AccionComando.Colocar:
                EntradaObjeto e = catalogo != null ? catalogo.BuscarPorId(c.idObjeto) : null;
                if (e != null && e.prefab == null && e.EsRemota) DescargarYColocar(e);
                else ColocarYResponder(e, c.idObjeto);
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

    private bool PuedeColocar()
    {
        VisorArquitecturaManager visor = VisorArquitecturaManager.Instancia;
        if (visor == null) return false;
        if (visor.ModoActual == ModoVisor.SinModelo) { Responder("Primero carga un modelo."); return false; }
        if (visor.ModoActual == ModoVisor.Maqueta) { Responder("Sal del Modo Maqueta para colocar objetos."); return false; }
        return true;
    }

    private void ColocarYResponder(EntradaObjeto e, string id)
    {
        string nombre = e != null ? e.NombreVisible : id;
        if (!colocador.Colocar(e)) { Responder("No se pudo colocar " + nombre + ". " + colocador.UltimoError); return; }
        string credito = e.Credito;
        Responder("Se colocó: " + nombre + (credito.Length > 0 ? " (" + credito + ")" : ""));
    }

    /// <summary>Objeto que no viene en el build: se descarga (o se lee de la caché) y luego se coloca donde apunta el usuario.</summary>
    private async void DescargarYColocar(EntradaObjeto e)
    {
        Responder("Descargando " + e.NombreVisible + "...");
        bool ok = await remoto.PrepararAsync(e);
        if (this == null) return;
        if (!ok) { Responder("No se pudo descargar " + e.NombreVisible + ". " + remoto.ErrorDe(e)); return; }
        // Mientras descargaba, el usuario pudo cambiar de modo o de modelo.
        if (PuedeColocar()) ColocarYResponder(e, e.id);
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
