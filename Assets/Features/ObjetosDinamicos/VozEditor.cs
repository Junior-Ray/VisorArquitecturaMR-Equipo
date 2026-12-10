// GRUPO 2 – Integrante 4: Voz en el Editor / PC Windows (segunda capa)
// ------------------------------------------------------------------------------------------------
// DictationRecognizer solo existe en Windows. El #if evita errores al compilar el APK para Quest.
// Requisito: Windows → Privacidad → Voz → activar "Reconocimiento de voz en línea".
//
// Funcionamiento:
//   - ObjetosDinamicos lo agrega en Windows; se registra como IFuenteVoz y el panel muestra "Voz".
//   - Tecla K o botón Voz: empieza/detiene la escucha. Mientras escucha, el panel muestra
//     "Escuchando..." y las hipótesis parciales.
//   - Cada frase reconocida va a ObjetosDinamicos.Instancia.EjecutarTexto(frase). Sigue escuchando
//     hasta que se pulse otra vez, o hasta que Windows corte por silencio.
//   - El reconocedor se libera al detenerse, al terminar con error y en OnDestroy.
// Voz en Quest = siguiente etapa (Meta Voice SDK + Wit.ai): otro componente con IFuenteVoz.
// ------------------------------------------------------------------------------------------------
using UnityEngine;
using UnityEngine.InputSystem;

#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
using UnityEngine.Windows.Speech;
#endif

public class VozEditor : MonoBehaviour, IFuenteVoz
{
    private const string AyudaPrivacidad = "Activa el reconocimiento de voz en línea en Windows → Privacidad → Voz.";

#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
    private DictationRecognizer dictado;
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

        // Escucha activa pero sin ninguna hipótesis: casi siempre es el micrófono (dispositivo o nivel).
        if (escuchando && !oyoAlgo && !avisoSinAudio && Time.unscaledTime - inicioEscucha > segundosSinAudio)
        {
            avisoSinAudio = true;
            Responder("No llega tu voz. Revisa Windows → Sonido → Entrada: micrófono correcto y nivel alto.");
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

        // El dictado no puede convivir con el reconocedor de frases de Windows.
        if (PhraseRecognitionSystem.Status == SpeechSystemStatus.Running) PhraseRecognitionSystem.Shutdown();

        try
        {
            dictado = new DictationRecognizer();
            dictado.DictationHypothesis += AlEscucharParcial;
            dictado.DictationResult += AlReconocer;
            dictado.DictationComplete += AlTerminar;
            dictado.DictationError += AlFallar;
            dictado.Start();
            escuchando = true;
            oyoAlgo = false;
            avisoSinAudio = false;
            inicioEscucha = Time.unscaledTime;
            Responder("Escuchando... di, por ejemplo, «colocar silla».");
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("[G2 Voz] No se pudo iniciar el dictado: " + ex.Message);
            Liberar();
            Responder("No se pudo iniciar la voz. " + AyudaPrivacidad);
        }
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
