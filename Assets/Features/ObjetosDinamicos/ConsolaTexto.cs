// GRUPO 2 – Integrante 5 (Coordinador): consola de texto (solo Editor)
// ------------------------------------------------------------------------------------------------
// Problema: el visor lee el teclado cada frame (M = maqueta, V = dron, N = piso, 1–9 = cargar modelo).
// Escribir "mesa" activaría la maqueta.
// Solución sin tocar el visor: Enter abre una caja de texto IMGUI abajo al centro del Game view y,
// mientras está abierta, se deshabilita el teclado del Input System (el visor no recibe teclas).
// IMGUI sigue recibiendo las teclas porque en el Editor le llegan por los eventos nativos.
//   Enter → EjecutarTexto y cierra · Esc → cancela.
// Al cerrar se vuelve a habilitar el teclado y se reinicia (ResetDevice) para que no queden teclas pegadas.
// ------------------------------------------------------------------------------------------------
#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.InputSystem;

public class ConsolaTexto : MonoBehaviour
{
    private const string NombreControl = "G2_ConsolaTexto";

    private bool abierta;
    private string texto = "";
    private bool enfocar;
    private float tiempoApertura;
    private float bloqueoHasta;
    private Keyboard teclado;
    private GUIStyle estiloCaja;
    private GUIStyle estiloAyuda;

    void Update()
    {
        if (abierta || Time.unscaledTime < bloqueoHasta) return;
        Keyboard k = Keyboard.current;
        if (k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame)) Abrir(k);
    }

    private void Abrir(Keyboard k)
    {
        abierta = true;
        texto = "";
        enfocar = true;
        tiempoApertura = Time.unscaledTime;
        teclado = k;
        InputSystem.DisableDevice(teclado);
    }

    private void Cerrar(bool ejecutar)
    {
        abierta = false;
        GUI.FocusControl(null);
        HabilitarTeclado();
        // El Enter con el que se cerró sigue apretado: que no vuelva a abrir la consola.
        bloqueoHasta = Time.unscaledTime + 0.3f;

        string comando = texto.Trim();
        texto = "";
        if (ejecutar && comando.Length > 0 && ObjetosDinamicos.Instancia != null)
            ObjetosDinamicos.Instancia.EjecutarTexto(comando);
    }

    private void HabilitarTeclado()
    {
        if (teclado == null) return;
        if (!teclado.enabled) InputSystem.EnableDevice(teclado);
        InputSystem.ResetDevice(teclado);
        teclado = null;
    }

    void OnDisable()
    {
        if (abierta) { abierta = false; HabilitarTeclado(); }
    }

    void OnGUI()
    {
        if (!abierta) return;

        Event e = Event.current;
        if (e.type == EventType.KeyDown)
        {
            bool enter = e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter || e.character == '\n';
            // Se ignora el mismo Enter que abrió la consola.
            if (enter && Time.unscaledTime - tiempoApertura > 0.2f) { e.Use(); Cerrar(true); return; }
            if (enter) { e.Use(); return; }
            if (e.keyCode == KeyCode.Escape) { e.Use(); Cerrar(false); return; }
        }

        if (estiloCaja == null)
        {
            estiloCaja = new GUIStyle(GUI.skin.textField) { fontSize = 20, alignment = TextAnchor.MiddleLeft };
            estiloAyuda = new GUIStyle(GUI.skin.label) { fontSize = 13, alignment = TextAnchor.MiddleCenter };
            estiloAyuda.normal.textColor = Color.white;
        }

        float ancho = Mathf.Min(560f, Screen.width - 40f);
        Rect caja = new Rect((Screen.width - ancho) * 0.5f, Screen.height - 90f, ancho, 34f);
        GUI.Box(new Rect(caja.x - 8f, caja.y - 26f, caja.width + 16f, caja.height + 34f), GUIContent.none);
        GUI.Label(new Rect(caja.x, caja.y - 24f, caja.width, 20f), "Comando (Enter ejecuta · Esc cancela)", estiloAyuda);

        GUI.SetNextControlName(NombreControl);
        texto = GUI.TextField(caja, texto, 80, estiloCaja);
        if (enfocar && e.type == EventType.Repaint)
        {
            GUI.FocusControl(NombreControl);
            enfocar = false;
        }
    }
}
#endif
