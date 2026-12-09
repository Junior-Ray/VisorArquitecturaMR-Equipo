// GRUPO 2 – Integrante 2: Pruebas del intérprete
// ------------------------------------------------------------------------------------------------
// Menú: Visor → Grupo 2 → Probar intérprete
// Batch: Unity.exe -batchmode -nographics -projectPath . -executeMethod PruebasInterprete.Ejecutar -quit
//
// Usa el CatalogoObjetos.asset real; si aún no existe, uno temporal en memoria con los mismos sinónimos.
// Para agregar un caso: una línea más en Casos (frase, acción esperada, id esperado o "" si no aplica).
// ------------------------------------------------------------------------------------------------
using System.Text;
using UnityEditor;
using UnityEngine;

public static class PruebasInterprete
{
    private struct Caso
    {
        public string frase;
        public AccionComando accion;
        public string id;
        public Caso(string f, AccionComando a, string i = "") { frase = f; accion = a; id = i; }
    }

    private const AccionComando Col = AccionComando.Colocar;
    private const AccionComando Ult = AccionComando.EliminarUltimo;
    private const AccionComando Todo = AccionComando.EliminarTodo;
    private const AccionComando Rot = AccionComando.Rotar;
    private const AccionComando Nada = AccionComando.Desconocido;

    private static readonly Caso[] Casos =
    {
        // Colocar
        new Caso("colocar silla", Col, "silla"),
        new Caso("Colocar silla.", Col, "silla"),
        new Caso("COLOCA UNA MESA", Col, "mesa"),
        new Caso("pon una planta por favor", Col, "planta"),
        new Caso("Pon una planta, por favor.", Col, "planta"),
        new Caso("poner el sofá", Col, "sofa"),
        new Caso("agrega una lámpara", Col, "lampara"),
        new Caso("Añade un estante.", Col, "estante"),
        new Caso("inserta una banca", Col, "banca"),
        new Caso("crea una cama", Col, "cama"),
        new Caso("¿Puedes poner una cama, por favor?", Col, "cama"),
        new Caso("coloca un árbol aquí", Col, "planta"),
        new Caso("pon la luz ahí", Col, "lampara"),
        new Caso("pon las luces", Col, "lampara"),
        new Caso("agrega un librero", Col, "estante"),
        new Caso("coloca un escritorio", Col, "mesa"),
        new Caso("Eh, pon un banco.", Col, "banca"),
        new Caso("pon dos sillas", Col, "silla"),
        new Caso("quiero un sillón", Col, "sofa"),
        // Sin verbo: colocar
        new Caso("sillon", Col, "sofa"),
        new Caso("silla", Col, "silla"),
        new Caso("Sillas.", Col, "silla"),
        new Caso("Sillones", Col, "sofa"),
        new Caso("una maceta", Col, "planta"),
        // Eliminar último
        new Caso("eliminar último", Ult),
        new Caso("Borra la última.", Ult),
        new Caso("quitar", Ult),
        new Caso("deshacer", Ult),
        new Caso("Deshacer.", Ult),
        new Caso("saca la silla", Ult),
        // Eliminar todo
        new Caso("borra todo", Todo),
        new Caso("Borrar todo.", Todo),
        new Caso("Eliminar todos los objetos.", Todo),
        new Caso("quita todas", Todo),
        // Rotar
        new Caso("girar", Rot),
        new Caso("Gira la mesa.", Rot, "mesa"),
        new Caso("rotar", Rot),
        new Caso("voltea", Rot),
        // No entendidas
        new Caso("hola", Nada),
        new Caso("", Nada),
        new Caso("pon", Nada),
        new Caso("colocar avión", Nada),
        new Caso("todo", Nada),
    };

    [MenuItem("Visor/Grupo 2/Probar intérprete")]
    public static void Ejecutar()
    {
        CatalogoObjetos catalogo = Resources.Load<CatalogoObjetos>(CatalogoObjetos.RutaResources);
        bool temporal = catalogo == null;
        if (temporal) catalogo = CatalogoTemporal();

        int correctas = 0;
        StringBuilder fallos = new StringBuilder();
        foreach (Caso caso in Casos)
        {
            Comando c = InterpreteComandos.Interpretar(caso.frase, catalogo);
            bool ok = c.accion == caso.accion && (caso.id.Length == 0 || c.idObjeto == caso.id);
            if (ok) correctas++;
            else fallos.AppendLine("  FALLA: \"" + caso.frase + "\" → " + c.accion + " '" + c.idObjeto +
                                   "' (esperado " + caso.accion + " '" + caso.id + "')");
        }

        string resumen = "[G2 Pruebas] Intérprete: " + correctas + "/" + Casos.Length + " frases correctas" +
                         (temporal ? " (catálogo temporal: falta el asset)" : "") + ".";
        if (correctas == Casos.Length) Debug.Log(resumen);
        else Debug.LogError(resumen + "\n" + fallos);

        if (temporal) Object.DestroyImmediate(catalogo);
    }

    private static CatalogoObjetos CatalogoTemporal()
    {
        CatalogoObjetos c = ScriptableObject.CreateInstance<CatalogoObjetos>();
        c.entradas.Add(new EntradaObjeto { id = "silla", sinonimos = new[] { "sillas", "asiento" } });
        c.entradas.Add(new EntradaObjeto { id = "mesa", sinonimos = new[] { "mesas", "escritorio" } });
        c.entradas.Add(new EntradaObjeto { id = "sofa", sinonimos = new[] { "sofás", "sillón", "sillones", "mueble" } });
        c.entradas.Add(new EntradaObjeto { id = "cama", sinonimos = new[] { "camas" } });
        c.entradas.Add(new EntradaObjeto { id = "planta", sinonimos = new[] { "plantas", "maceta", "árbol" } });
        c.entradas.Add(new EntradaObjeto { id = "lampara", sinonimos = new[] { "lámpara", "lámparas", "luz" } });
        c.entradas.Add(new EntradaObjeto { id = "banca", sinonimos = new[] { "bancas", "banco", "bancos" } });
        c.entradas.Add(new EntradaObjeto { id = "estante", sinonimos = new[] { "estantes", "librero", "repisa" } });
        return c;
    }
}
