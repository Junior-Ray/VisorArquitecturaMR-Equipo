// GRUPO 2 – Integrante 4: Voz en el Editor / PC Windows (segunda capa)
// ------------------------------------------------------------------------------------------------
// Solo existe en Windows. El #if evita errores al compilar el APK para Quest.
//
// Dos modos (Inspector → modo):
//   - Comandos (por defecto): GrammarRecognizer con la gramática de GramaticaComandos, armada desde
//     el catálogo. Usa el reconocedor LOCAL de Windows (es-ES): no necesita internet ni el servicio
//     de dictado. Solo entiende frases de comando («pon una silla», «borra todo», «girar»...).
//   - Dictado: DictationRecognizer, texto libre. Requiere Windows → Privacidad → Voz →
//     "Reconocimiento de voz en línea" e internet. En algunas versiones de Windows 11 arranca pero
//     no entrega resultados; por eso no es el modo por defecto.
//
// Funcionamiento:
//   - ObjetosDinamicos lo agrega en Windows; se registra como IFuenteVoz y el panel muestra "Voz".
//   - Tecla K o botón Voz: empieza/detiene la escucha. Mientras escucha, el panel muestra
//     "Escuchando..." (y en Dictado, las hipótesis parciales).
//   - Cada frase reconocida va a ObjetosDinamicos.Instancia.EjecutarTexto(frase). Sigue escuchando
//     hasta que se pulse otra vez (en Dictado, Windows también corta por silencio).
//   - El reconocedor se libera al detenerse, al terminar con error y en OnDestroy.
// Voz en Quest = siguiente etapa (Meta Voice SDK + Wit.ai): otro componente con IFuenteVoz.
// ------------------------------------------------------------------------------------------------
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
using UnityEngine.Windows.Speech;
#endif

public enum ModoVoz { Comandos, Dictado }

public class VozEditor : MonoBehaviour, IFuenteVoz
{
    private const string AyudaPrivacidad = "Activa el reconocimiento de voz en línea en Windows → Privacidad → Voz.";

    [Tooltip("Comandos: gramática local, sin internet (recomendado). Dictado: texto libre en línea.")]
    public ModoVoz modo = ModoVoz.Comandos;

    [Tooltip("Idioma de la gramática del modo Comandos (debe estar instalado en Windows → Voz).")]
    public string idiomaGramatica = "es-ES";

#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
    [Tooltip("Modo Comandos: confianza mínima para aceptar una frase (Low acepta más, pero se equivoca más).")]
    public ConfidenceLevel confianzaMinima = ConfidenceLevel.Medium;

    private DictationRecognizer dictado;
    private GrammarRecognizer gramatica;
    private bool escuchando;
    private bool liberarPendiente;
    private bool oyoAlgo;
    private bool avisoSinAudio;
    private float inicioEscucha;

    [Tooltip("Si en estos segundos no llega ninguna hipótesis, el panel avisa que no llega audio.")]
    public float segundosSinAudio = 8f;

    public bool Disponible => true;
    public bool Escuchando => escuchando;

    void Awake()
    {
        if (ObjetosDinamicos.Instancia != null) ObjetosDinamicos.Instancia.RegistrarFuenteVoz(this);
    }

    void Update()
    {
        // Liberar fuera de los eventos del propio reconocedor.
        if (liberarPendiente) { liberarPendiente = false; Liberar(); }

        if (Keyboard.current != null && Keyboard.current.kKey.wasPressedThisFrame) Alternar();

        // Escucha activa pero sin ningún resultado.
        if (escuchando && !oyoAlgo && !avisoSinAudio && Time.unscaledTime - inicioEscucha > segundosSinAudio)
        {
            avisoSinAudio = true;
            if (modo == ModoVoz.Dictado)
                Responder("No llega nada del dictado. Prueba el modo Comandos (Inspector de VozEditor) o revisa el micrófono.");
            else
                Responder("Aún no reconocí ningún comando. Di, por ejemplo, «pon una silla». Si no funciona, revisa el micrófono.");
        }
    }

    void OnDestroy() { Liberar(); }

    public void Alternar()
    {
        if (escuchando) Detener();
        else Empezar();
    }

    public void Empezar()
    {
        if (escuchando) return;
        Liberar();

        try
        {
            if (modo == ModoVoz.Comandos) EmpezarComandos();
            else EmpezarDictado();
            escuchando = true;
            oyoAlgo = false;
            avisoSinAudio = false;
            inicioEscucha = Time.unscaledTime;
            Responder("Escuchando... di, por ejemplo, «pon una silla».");
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("[G2 Voz] No se pudo iniciar la voz (" + modo + "): " + ex.Message);
            Liberar();
            Responder(modo == ModoVoz.Dictado
                ? "No se pudo iniciar la voz. " + AyudaPrivacidad
                : "No se pudo iniciar la voz. Revisa que el idioma " + idiomaGramatica + " esté instalado en Windows → Voz.");
        }
    }

    /// <summary>Gramática local armada desde el catálogo actual (incluye objetos remotos).</summary>
    private void EmpezarComandos()
    {
        CatalogoObjetos catalogo = ObjetosDinamicos.Instancia != null ? ObjetosDinamicos.Instancia.Catalogo : null;
        string ruta = Path.Combine(Application.temporaryCachePath, "G2_comandos.xml");
        File.WriteAllText(ruta, GramaticaComandos.GenerarSRGS(catalogo, idiomaGramatica), new UTF8Encoding(false));

        PhraseRecognitionSystem.OnError += AlFallarFrases;
        if (PhraseRecognitionSystem.Status != SpeechSystemStatus.Running) PhraseRecognitionSystem.Restart();

        gramatica = new GrammarRecognizer(ruta, confianzaMinima);
        gramatica.OnPhraseRecognized += AlReconocerFrase;
        gramatica.Start();
    }

    private void EmpezarDictado()
    {
        // El dictado no puede convivir con el reconocedor de frases de Windows.
        if (PhraseRecognitionSystem.Status == SpeechSystemStatus.Running) PhraseRecognitionSystem.Shutdown();

        dictado = new DictationRecognizer();
        dictado.DictationHypothesis += AlEscucharParcial;
        dictado.DictationResult += AlReconocer;
        dictado.DictationComplete += AlTerminar;
        dictado.DictationError += AlFallar;
        dictado.Start();
    }

    private void AlReconocerFrase(PhraseRecognizedEventArgs a)
    {
        oyoAlgo = true;
        Debug.Log("[G2 Voz] Comando reconocido (" + a.confidence + "): " + a.text);
        if (ObjetosDinamicos.Instancia != null) ObjetosDinamicos.Instancia.EjecutarTexto(a.text);
    }

    private void AlFallarFrases(SpeechError error)
    {
        Debug.LogWarning("[G2 Voz] Error del reconocedor de comandos: " + error);
        escuchando = false;
        liberarPendiente = true;
        Responder("Error de voz (" + error + "). Revisa el micrófono y el idioma " + idiomaGramatica + " en Windows → Voz.");
    }

    public void Detener()
    {
        bool estaba = escuchando;
        Liberar();
        if (estaba) Responder("Voz detenida.");
    }

    private void AlEscucharParcial(string texto)
    {
        oyoAlgo = true;
        if (ObjetosDinamicos.Instancia != null) ObjetosDinamicos.Instancia.MostrarEnPanel("Escuchando... " + texto);
    }

    private void AlReconocer(string texto, ConfidenceLevel confianza)
    {
        oyoAlgo = true;
        Debug.Log("[G2 Voz] Reconocido (" + confianza + "): " + texto);
        if (ObjetosDinamicos.Instancia != null) ObjetosDinamicos.Instancia.EjecutarTexto(texto);
    }

    private void AlTerminar(DictationCompletionCause causa)
    {
        if (!escuchando) return; // Lo detuvo el usuario.
        escuchando = false;
        liberarPendiente = true;

        switch (causa)
        {
            case DictationCompletionCause.Complete:
            case DictationCompletionCause.Canceled:
                Responder("Voz detenida.");
                break;
            case DictationCompletionCause.TimeoutExceeded:
                Responder("Voz detenida por silencio. Pulsa Voz o K para seguir.");
                break;
            case DictationCompletionCause.MicrophoneUnavailable:
                Responder("No se encontró un micrófono.");
                break;
            case DictationCompletionCause.NetworkFailure:
                Responder("La voz necesita internet. Revisa la conexión.");
                break;
            case DictationCompletionCause.AudioQualityFailure:
                Responder("No se entendió el audio. Habla más cerca del micrófono.");
                break;
            default:
                Responder("La voz se detuvo (" + causa + "). " + AyudaPrivacidad);
                break;
        }
    }

    private void AlFallar(string error, int hresult)
    {
        Debug.LogWarning("[G2 Voz] Error de dictado: " + error + " (0x" + hresult.ToString("X8") + ")");
        escuchando = false;
        liberarPendiente = true;
        Responder("Error de voz. " + AyudaPrivacidad);
    }

    private void Liberar()
    {
        escuchando = false;
        if (gramatica != null)
        {
            gramatica.OnPhraseRecognized -= AlReconocerFrase;
            PhraseRecognitionSystem.OnError -= AlFallarFrases;
            try
            {
                if (gramatica.IsRunning) gramatica.Stop();
                gramatica.Dispose();
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("[G2 Voz] Al liberar la gramática: " + ex.Message);
            }
            gramatica = null;
        }
        if (dictado == null) return;
        dictado.DictationHypothesis -= AlEscucharParcial;
        dictado.DictationResult -= AlReconocer;
        dictado.DictationComplete -= AlTerminar;
        dictado.DictationError -= AlFallar;
        try
        {
            if (dictado.Status == SpeechSystemStatus.Running) dictado.Stop();
            dictado.Dispose();
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("[G2 Voz] Al liberar el dictado: " + ex.Message);
        }
        dictado = null;
    }
#else
    public bool Disponible => false;
    public bool Escuchando => false;
    public void Alternar() { Empezar(); }
    public void Empezar() { Debug.Log("[G2 Voz] Solo disponible en Windows."); }
    public void Detener() { }
#endif

    private static void Responder(string mensaje)
    {
        if (ObjetosDinamicos.Instancia != null) ObjetosDinamicos.Instancia.Responder(mensaje);
    }
}
