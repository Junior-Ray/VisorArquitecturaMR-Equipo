// GRUPO 2 – Integrante 2: Pruebas del intérprete
// ------------------------------------------------------------------------------------------------
// Menú: Visor → Grupo 2 → Probar intérprete
// Batch: Unity.exe -batchmode -nographics -projectPath . -executeMethod PruebasInterprete.Ejecutar -quit
//
// Usa el CatalogoObjetos.asset real; si aún no existe, uno temporal en memoria con los mismos sinónimos.
// Para agregar un caso: una línea más en Casos (frase, acción esperada, id esperado o "" si no aplica).
// ------------------------------------------------------------------------------------------------
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Xml;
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
    private const AccionComando Ver = AccionComando.MostrarCategoria;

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
        new Caso("coloca un mesón", Col, "mesa"),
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
        // Vocabulario ampliado: pronombres pegados, formas habladas, más verbos y sinónimos
        new Caso("Colócame una silla aquí.", Col, "silla"),
        new Caso("ponme un sofá", Col, "sofa"),
        new Caso("agrégame dos lámparas", Col, "lampara"),
        new Caso("me pones una mesa por favor", Col, "mesa"),
        new Caso("vamos a poner una cama", Col, "cama"),
        new Caso("pongamos una maceta", Col, "planta"),
        new Caso("oye, mete otro banco", Col, "banca"),
        new Caso("ubica una estantería ahí", Col, "estante"),
        new Caso("necesito un foco", Col, "lampara"),
        new Caso("dame un catre", Col, "cama"),
        new Caso("trae unas flores", Col, "planta"),
        new Caso("quisiera un diván", Col, "sofa"),
        new Caso("instala un farol en el jardín", Col, "lampara"),
        new Caso("hay que poner otra silleta", Col, "silla"),
        new Caso("mesón", Col, "mesa"),
        new Caso("Quítalo.", Ult),
        new Caso("bórralo", Ult),
        new Caso("elimina el anterior", Ult),
        new Caso("retira la última silla", Ult),
        new Caso("anula eso", Ult),
        new Caso("limpia todo", Todo),
        new Caso("vaciar", Todo),
        new Caso("saca todos los objetos", Todo),
        new Caso("gíralo", Rot),
        new Caso("dale la vuelta", Rot),
        new Caso("media vuelta", Rot),
        new Caso("voltea el sofá", Rot, "sofa"),
        // Cambiar de pestaña (categoría)
        new Caso("muestra la cocina", Ver),
        new Caso("Ver dormitorio.", Ver),
        new Caso("abre baño", Ver),
        new Caso("muéstrame el jardín", Ver),
        new Caso("categoría oficina", Ver),
        new Caso("cambia a sala", Ver),
        new Caso("muestra todo", Ver),
        new Caso("muestra luces", Ver),
        // No entendidas
        new Caso("hola", Nada),
        new Caso("", Nada),
        new Caso("pon", Nada),
        new Caso("colocar avión", Nada),
        new Caso("todo", Nada),
        new Caso("muestra", Nada),
        new Caso("pon todo", Nada),
        new Caso("vamos", Nada),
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
            bool ok = c.accion == caso.accion && (caso.id.Length == 0 || c.idObjeto == caso.id) &&
                      (caso.accion != Ver || CategoriaEsperada(caso.frase) == c.idCategoria);
            if (ok) correctas++;
            else fallos.AppendLine("  FALLA: \"" + caso.frase + "\" → " + c.accion + " '" + c.idObjeto +
                                   "' (esperado " + caso.accion + " '" + caso.id + "')");
        }

        string resumen = "[G2 Pruebas] Intérprete: " + correctas + "/" + Casos.Length + " frases correctas" +
                         (temporal ? " (catálogo temporal: falta el asset)" : "") + ".";
        if (correctas == Casos.Length) Debug.Log(resumen);
        else Debug.LogError(resumen + "\n" + fallos);

        if (temporal) Object.DestroyImmediate(catalogo);
        ProbarGramatica();
    }

    /// <summary>
    /// La gramática de voz (modo Comandos) solo deja decir ciertas frases: todas deben dar el comando
    /// correcto en el intérprete. Se prueba con el catálogo local + el remoto de ejemplo.
    /// </summary>
    private static void ProbarGramatica()
    {
        CatalogoObjetos asset = Resources.Load<CatalogoObjetos>(CatalogoObjetos.RutaResources);
        CatalogoObjetos cat = asset != null ? Object.Instantiate(asset) : CatalogoTemporal();
        if (File.Exists(ExportadorCatalogoRemoto.RutaManifiesto))
            cat.Fusionar(JsonUtility.FromJson<ManifiestoCatalogo>(File.ReadAllText(ExportadorCatalogoRemoto.RutaManifiesto)), u => u);
        // El catálogo temporal no tiene prefabs: para la gramática basta con que "tengan modelo".
        foreach (EntradaObjeto e in cat.entradas) if (!e.TieneModelo) e.urlModelo = "prueba";

        int ok = 0, total = 0;
        StringBuilder fallos = new StringBuilder();
        void Caso(string frase, AccionComando accion, string id)
        {
            total++;
            Comando c = InterpreteComandos.Interpretar(frase, cat);
            if (c.accion == accion && (id.Length == 0 || c.idObjeto == id)) ok++;
            else fallos.AppendLine("  FALLA: \"" + frase + "\" → " + c.accion + " '" + c.idObjeto + "' (esperado " + accion + " '" + id + "')");
        }

        void CasoCategoria(string frase, string idCategoria)
        {
            total++;
            Comando c = InterpreteComandos.Interpretar(frase, cat);
            if (c.accion == AccionComando.MostrarCategoria && c.idCategoria == idCategoria) ok++;
            else fallos.AppendLine("  FALLA: \"" + frase + "\" → " + c.accion + " cat '" + c.idCategoria + "' (esperado MostrarCategoria '" + idCategoria + "')");
        }

        // 1. XML válido y sin referencias rotas.
        string srgs = GramaticaComandos.GenerarSRGS(cat);
        total++;
        try
        {
            XmlDocument doc = new XmlDocument();
            doc.LoadXml(srgs);
            XmlNamespaceManager ns = new XmlNamespaceManager(doc.NameTable);
            ns.AddNamespace("g", "http://www.w3.org/2001/06/grammar");
            bool referenciasOk = true;
            // SRGS: dentro de <one-of> solo puede haber <item>.
            foreach (XmlElement o in doc.SelectNodes("//g:one-of", ns))
                foreach (XmlNode h in o.ChildNodes)
                    if (h is XmlElement he && he.LocalName != "item")
                    {
                        referenciasOk = false;
                        fallos.AppendLine("  FALLA: <one-of> contiene <" + he.LocalName + "> (solo se permite <item>).");
                    }
            foreach (XmlElement r in doc.SelectNodes("//g:ruleref", ns))
            {
                string destino = r.GetAttribute("uri").TrimStart('#');
                if (doc.SelectSingleNode("//g:rule[@id='" + destino + "']", ns) == null)
                {
                    referenciasOk = false;
                    fallos.AppendLine("  FALLA: la gramática referencia una regla que no existe: " + destino);
                }
            }
            if (referenciasOk) ok++;
        }
        catch (XmlException ex) { fallos.AppendLine("  FALLA: la gramática no es XML válido: " + ex.Message); }

        // 2. Cada forma de nombrar cada objeto → su id.
        foreach (EntradaObjeto e in cat.entradas)
        {
            if (e == null || !e.TieneModelo) continue;
            List<string> formas = new List<string> { e.etiqueta, e.id.Replace('_', ' ') };
            if (e.sinonimos != null) formas.AddRange(e.sinonimos);
            foreach (string f in formas)
            {
                if (string.IsNullOrWhiteSpace(f)) continue;
                Caso("pon una " + f.ToLowerInvariant(), AccionComando.Colocar, e.id);
                Caso(f.ToLowerInvariant(), AccionComando.Colocar, e.id);
            }
        }

        // 3. Cada verbo de la gramática → su acción.
        foreach (string v in GramaticaComandos.VerbosColocar) Caso(v + " una silla", AccionComando.Colocar, "silla");
        foreach (string v in GramaticaComandos.VerbosBorrar)
        {
            Caso(v + " todo", AccionComando.EliminarTodo, "");
            Caso(v + " el último", AccionComando.EliminarUltimo, "");
            Caso(v + " la silla", AccionComando.EliminarUltimo, "");
        }
        foreach (string v in GramaticaComandos.VerbosGirar) Caso(v, AccionComando.Rotar, "");
        foreach (string v in GramaticaComandos.VerbosLimpiar)
        {
            Caso(v, AccionComando.EliminarTodo, "");
            Caso(v + " todo", AccionComando.EliminarTodo, "");
        }
        foreach (string v in GramaticaComandos.VerbosDeshacer) Caso(v, AccionComando.EliminarUltimo, "");
        // Cada forma de nombrar cada categoría, con cada verbo de mostrar → MostrarCategoria con su id.
        foreach (CategoriaObjeto categ in cat.categorias)
        {
            if (categ == null || string.IsNullOrEmpty(categ.id)) continue;
            List<string> formas = new List<string> { categ.etiqueta, categ.id };
            if (categ.sinonimos != null) formas.AddRange(categ.sinonimos);
            foreach (string f in formas)
            {
                if (string.IsNullOrWhiteSpace(f)) continue;
                foreach (string v in GramaticaComandos.VerbosMostrar) CasoCategoria(v + " " + f.ToLowerInvariant(), categ.id);
            }
        }
        foreach (string v in GramaticaComandos.VerbosMostrar) CasoCategoria(v + " todo", "");
        foreach (string a in GramaticaComandos.Articulos) Caso("coloca " + a + " mesa", AccionComando.Colocar, "mesa");
        Caso("quiero poner una cama por favor", AccionComando.Colocar, "cama");
        Caso("puedes agregar una planta ahí", AccionComando.Colocar, "planta");
        Caso("deshaz", AccionComando.EliminarUltimo, "");

        string resumen = "[G2 Pruebas] Gramática de voz: " + ok + "/" + total + " frases correctas (" +
                         GramaticaComandos.PalabrasObjetos(cat).Count + " palabras de objetos).";
        if (ok == total) Debug.Log(resumen);
        else Debug.LogError(resumen + "\n" + fallos);
        Object.DestroyImmediate(cat);
    }

    /// <summary>Categoría que debe salir de cada frase "Ver" de la lista.</summary>
    private static string CategoriaEsperada(string frase)
    {
        string f = CatalogoObjetos.Normalizar(frase);
        if (f.Contains("cocina")) return "cocina";
        if (f.Contains("dormitorio")) return "dormitorio";
        if (f.Contains("bano")) return "bano";
        if (f.Contains("jardin")) return "exterior";
        if (f.Contains("oficina")) return "oficina";
        if (f.Contains("sala")) return "sala";
        if (f.Contains("luces")) return "iluminacion";
        return ""; // "muestra todo"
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
        foreach (CategoriaRemota d in GeneradorCatalogoObjetos.Categorias)
            c.categorias.Add(new CategoriaObjeto { id = d.id, etiqueta = d.etiqueta, sinonimos = d.sinonimos, orden = d.orden });
        return c;
    }
}
