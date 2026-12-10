// GRUPO 2 – Integrante 4: gramática de comandos de voz (SRGS)
// ------------------------------------------------------------------------------------------------
// Para el modo "Comandos" de VozEditor (GrammarRecognizer): en lugar de dictado libre en línea, el
// reconocedor LOCAL de Windows solo escucha frases con esta forma, lo que funciona sin internet y
// acierta más con frases cortas:
//   [quiero|puedes] VERBO_COLOCAR [un|una|el|la...] OBJETO [por favor|aquí|ahí]
//   OBJETO                                  ("silla")
//   VERBO_BORRAR [todo|todos|todas|el último|la última|ARTÍCULO OBJETO]
//   deshacer · VERBO_GIRAR [ARTÍCULO OBJETO] · dale la vuelta · VERBO_LIMPIAR [todo]
//   VERBO_MOSTRAR [la|el] CATEGORÍA | todo   («muestra cocina», «abre dormitorio»)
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
    {
        "colocar", "coloca", "coloque", "colócame", "colócalo", "colócala", "coloquemos",
        "pon", "poner", "ponme", "ponlo", "ponla", "ponga", "póngame", "pongamos", "me pones",
        "agrega", "agregar", "agrégame", "agregue", "agreguemos",
        "añade", "añadir", "añádeme", "añada", "inserta", "insertar", "crea", "crear",
        "mete", "meter", "ubica", "ubicar", "instala", "instalar", "trae", "traer", "tráeme", "dame",
    };
    public static readonly string[] VerbosBorrar =
    {
        "elimina", "eliminar", "elimínalo", "elimínala", "borra", "borrar", "bórralo", "bórrala",
        "quita", "quitar", "quítalo", "quítala", "saca", "sacar", "sácalo", "sácala",
        "retira", "retirar", "remueve", "remover",
    };
    public static readonly string[] VerbosLimpiar = { "limpia", "limpiar", "vacía", "vaciar" };
    public static readonly string[] VerbosDeshacer = { "deshacer", "deshaz", "anula", "anular" };
    public static readonly string[] VerbosGirar =
    {
        "gira", "girar", "gíralo", "gírala", "rota", "rotar", "rótalo", "rótala",
        "voltea", "voltear", "voltéalo", "voltéala", "dale la vuelta", "dale vuelta", "media vuelta",
    };
    public static readonly string[] VerbosMostrar =
    {
        "muestra", "mostrar", "muéstrame", "ver", "abre", "abrir", "cambia a", "categoría", "sección",
    };
    public static readonly string[] Articulos = { "un", "una", "el", "la", "unos", "unas", "los", "las", "otro", "otra" };

    /// <summary>Palabras con las que se puede nombrar cada categoría (sin repetir).</summary>
    public static List<string> PalabrasCategorias(CatalogoObjetos catalogo)
    {
        List<string> palabras = new List<string>();
        if (catalogo == null) return palabras;
        foreach (CategoriaObjeto c in catalogo.categorias)
        {
            if (c == null || string.IsNullOrEmpty(c.id)) continue;
            Agregar(palabras, c.etiqueta);
            Agregar(palabras, c.id);
            if (c.sinonimos != null) foreach (string s in c.sinonimos) Agregar(palabras, s);
        }
        return palabras;
    }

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
        x.AppendLine("  <item><ruleref uri=\"#deshacer\"/></item>");
        x.AppendLine("  <item><ruleref uri=\"#limpiar\"/><item repeat=\"0-1\"><one-of><item>todo</item><item>todos</item></one-of></item></item>");
        // Girar.
        x.AppendLine("  <item><ruleref uri=\"#girar\"/><item repeat=\"0-1\"><ruleref uri=\"#articulo\"/><ruleref uri=\"#objeto\"/></item></item>");
        // Cambiar de pestaña.
        x.AppendLine("  <item><ruleref uri=\"#mostrar\"/><item repeat=\"0-1\"><one-of><item>la</item><item>el</item></one-of></item>" +
                     "<one-of><item><ruleref uri=\"#categoria\"/></item><item>todo</item><item>todos</item><item>todas</item></one-of></item>");
        x.AppendLine("</one-of></rule>");

        Regla(x, "colocar", VerbosColocar);
        Regla(x, "borrar", VerbosBorrar);
        Regla(x, "girar", VerbosGirar);
        Regla(x, "limpiar", VerbosLimpiar);
        Regla(x, "deshacer", VerbosDeshacer);
        Regla(x, "mostrar", VerbosMostrar);
        Regla(x, "articulo", Articulos);
        Regla(x, "pedido", new[] { "quiero", "puedes", "podrías", "por favor", "necesito", "me puedes" });
        Regla(x, "cierre", new[] { "por favor", "aquí", "ahí", "acá" });
        List<string> objetos = PalabrasObjetos(catalogo);
        if (objetos.Count == 0) objetos.Add("silla"); // Una regla vacía invalida la gramática.
        Regla(x, "objeto", objetos.ToArray());
        List<string> categorias = PalabrasCategorias(catalogo);
        if (categorias.Count == 0) categorias.Add("todo");
        Regla(x, "categoria", categorias.ToArray());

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
