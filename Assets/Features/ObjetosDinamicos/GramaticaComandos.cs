// GRUPO 2 – Integrante 4: gramática de comandos de voz (SRGS)
// ------------------------------------------------------------------------------------------------
// Para el modo "Comandos" de VozEditor (GrammarRecognizer): en lugar de dictado libre en línea, el
// reconocedor LOCAL de Windows solo escucha frases con esta forma, lo que funciona sin internet y
// acierta más con frases cortas:
//   [quiero|puedes] VERBO_COLOCAR [un|una|el|la...] OBJETO [por favor|aquí|ahí]
//   OBJETO                                  ("silla")
//   VERBO_BORRAR [todo|todos|todas|el último|la última|ARTÍCULO OBJETO]
//   deshacer · VERBO_GIRAR [ARTÍCULO OBJETO]
// Los OBJETOS salen del catálogo (etiqueta, id y sinónimos, también los del catálogo remoto), así
// que un objeto nuevo se puede decir sin tocar esta clase. El texto reconocido pasa por el mismo
// InterpreteComandos que el texto escrito.
// Las palabras se escriben CON tildes (así las pronuncia el reconocedor).
// ------------------------------------------------------------------------------------------------
using System.Collections.Generic;
using System.Security;
using System.Text;

public static class GramaticaComandos
{
    public static readonly string[] VerbosColocar =
        { "colocar", "coloca", "coloque", "pon", "poner", "ponga", "agrega", "agregar", "agregue",
          "añade", "añadir", "añada", "inserta", "insertar", "crea", "crear" };
    public static readonly string[] VerbosBorrar =
        { "elimina", "eliminar", "borra", "borrar", "quita", "quitar", "saca", "sacar" };
    public static readonly string[] VerbosGirar =
        { "gira", "girar", "rota", "rotar", "voltea", "voltear" };
    public static readonly string[] Articulos = { "un", "una", "el", "la", "unos", "unas", "los", "las", "otro", "otra" };

    /// <summary>Palabras con las que se puede nombrar cada objeto del catálogo (sin repetir).</summary>
    public static List<string> PalabrasObjetos(CatalogoObjetos catalogo)
    {
        List<string> palabras = new List<string>();
        if (catalogo == null) return palabras;
        foreach (EntradaObjeto e in catalogo.entradas)
        {
            if (e == null || string.IsNullOrEmpty(e.id) || !e.TieneModelo) continue;
            Agregar(palabras, e.etiqueta);
            Agregar(palabras, e.id.Replace('_', ' '));
            if (e.sinonimos != null) foreach (string s in e.sinonimos) Agregar(palabras, s);
        }
        return palabras;
    }

    private static void Agregar(List<string> lista, string palabra)
    {
        if (string.IsNullOrWhiteSpace(palabra)) return;
        string p = palabra.Trim().ToLowerInvariant();
        if (!lista.Contains(p)) lista.Add(p);
    }

    /// <summary>Documento SRGS (XML) para GrammarRecognizer.</summary>
    public static string GenerarSRGS(CatalogoObjetos catalogo, string idioma = "es-ES")
    {
        StringBuilder x = new StringBuilder();
        x.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
        x.Append("<grammar version=\"1.0\" xml:lang=\"").Append(SecurityElement.Escape(idioma))
         .AppendLine("\" mode=\"voice\" root=\"comando\" xmlns=\"http://www.w3.org/2001/06/grammar\">");

        x.AppendLine("<rule id=\"comando\" scope=\"public\"><one-of>");
        // Colocar.
        x.AppendLine("  <item><item repeat=\"0-1\"><ruleref uri=\"#pedido\"/></item><ruleref uri=\"#colocar\"/>" +
                     "<item repeat=\"0-1\"><ruleref uri=\"#articulo\"/></item><ruleref uri=\"#objeto\"/>" +
                     "<item repeat=\"0-1\"><ruleref uri=\"#cierre\"/></item></item>");
        x.AppendLine("  <item><item repeat=\"0-1\"><ruleref uri=\"#articulo\"/></item><ruleref uri=\"#objeto\"/></item>");
        // Borrar.
        x.AppendLine("  <item><ruleref uri=\"#borrar\"/><item repeat=\"0-1\"><one-of>" +
                     "<item>todo</item><item>todos</item><item>todas</item><item>todos los objetos</item>" +
                     "<item>el último</item><item>la última</item><item>último</item><item>última</item>" +
                     "<item><ruleref uri=\"#articulo\"/><ruleref uri=\"#objeto\"/></item>" +
                     "</one-of></item></item>");
        x.AppendLine("  <item>deshacer</item><item>deshaz</item>");
        // Girar.
        x.AppendLine("  <item><ruleref uri=\"#girar\"/><item repeat=\"0-1\"><ruleref uri=\"#articulo\"/><ruleref uri=\"#objeto\"/></item></item>");
        x.AppendLine("</one-of></rule>");

        Regla(x, "colocar", VerbosColocar);
        Regla(x, "borrar", VerbosBorrar);
        Regla(x, "girar", VerbosGirar);
        Regla(x, "articulo", Articulos);
        Regla(x, "pedido", new[] { "quiero", "puedes", "por favor" });
        Regla(x, "cierre", new[] { "por favor", "aquí", "ahí", "acá" });
        List<string> objetos = PalabrasObjetos(catalogo);
        if (objetos.Count == 0) objetos.Add("silla"); // Una regla vacía invalida la gramática.
        Regla(x, "objeto", objetos.ToArray());

        x.AppendLine("</grammar>");
        return x.ToString();
    }

    private static void Regla(StringBuilder x, string id, string[] palabras)
    {
        x.Append("<rule id=\"").Append(id).Append("\"><one-of>");
        foreach (string p in palabras) x.Append("<item>").Append(SecurityElement.Escape(p)).Append("</item>");
        x.AppendLine("</one-of></rule>");
    }
}
