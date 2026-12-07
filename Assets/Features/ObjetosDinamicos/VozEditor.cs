// GRUPO 2 – Integrante 4: Voz en el Editor / PC Windows (segunda capa)
// ------------------------------------------------------------------------------------------------
// DictationRecognizer solo existe en Windows. El #if evita errores al compilar el APK para Quest.
// Requisito: Windows → Privacidad → Voz → activar "Reconocimiento de voz en línea".
// TODO (Integrante 4): agregar este componente desde ObjetosDinamicos (o con su propio
//                      RuntimeInitializeOnLoadMethod) y usar la tecla K para empezar/detener.
// Voz en Quest = siguiente etapa (Meta Voice SDK + Wit.ai), no es entregable del avance.
// ------------------------------------------------------------------------------------------------
using UnityEngine;

#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
using UnityEngine.Windows.Speech;
#endif

public class VozEditor : MonoBehaviour
{
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
    private DictationRecognizer dictado;

    public void Empezar()
    {
        // TODO (Integrante 4): crear DictationRecognizer, en DictationResult llamar a
        // ObjetosDinamicos.Instancia.EjecutarTexto(texto) y luego dictado.Start().
    }

    public void Detener()
    {
        // TODO (Integrante 4): dictado.Stop() y Dispose().
    }
#else
    public void Empezar() { Debug.Log("[G2 Voz] Solo disponible en Windows."); }
    public void Detener() { }
#endif
}
