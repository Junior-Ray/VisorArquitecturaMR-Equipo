// ================================================================================================
// CARGADOR DE PRUEBA (SOLO EN EL EDITOR DE UNITY)
// ------------------------------------------------------------------------------------------------
// Permite probar con cualquier .glb sin gafas y sin abrir el Portal:
//   1. Crea la carpeta  Assets/StreamingAssets  y copia ahí tus .glb de prueba.
//   2. Da Play en la escena  Assets/_Recovery/0 (1).unity
//   3. Presiona 1, 2, 3 ... 9 para cargar el 1.º, 2.º, 3.º ... .glb (orden alfabético).
//
// Controles del visor en el Editor: WASD caminar | clic derecho + mouse mirar | M maqueta |
// V dron | N siguiente piso | TAB menú.
//
// NO subir los .glb a Git (pesan mucho): compártanlos por Drive.
// ================================================================================================

using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

public class CargadorModeloPrueba : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Crear()
    {
        if (!Application.isEditor) return; // En las gafas no se crea.
        new GameObject("CargadorModeloPrueba").AddComponent<CargadorModeloPrueba>();
    }

    void Update()
    {
        Keyboard teclado = Keyboard.current;
        if (teclado == null) return;

        for (int i = 0; i < 9; i++)
        {
            if (teclado[Key.Digit1 + i].wasPressedThisFrame) Cargar(i);
        }
    }

    private void Cargar(int indice)
    {
        string carpeta = Application.streamingAssetsPath;
        if (!Directory.Exists(carpeta))
        {
            Debug.LogWarning("[Prueba] Crea la carpeta Assets/StreamingAssets y copia ahí tus .glb");
            return;
        }

        string[] archivos = Directory.GetFiles(carpeta, "*.glb");
        System.Array.Sort(archivos);
        if (indice >= archivos.Length)
        {
            Debug.LogWarning("[Prueba] Solo hay " + archivos.Length + " .glb en StreamingAssets.");
            return;
        }

        VisorArquitecturaManager visor = VisorArquitecturaManager.Instancia;
        if (visor == null)
        {
            Debug.LogWarning("[Prueba] No hay VisorArquitecturaManager en la escena abierta.");
            return;
        }

        string nombre = Path.GetFileName(archivos[indice]);
        Debug.Log("[Prueba] Cargando " + nombre);
        visor.CargarModeloPorIdentificador("LOCAL:" + nombre);
    }
}
