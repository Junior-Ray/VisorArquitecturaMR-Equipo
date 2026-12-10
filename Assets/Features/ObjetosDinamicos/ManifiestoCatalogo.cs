// GRUPO 2 – Catálogo híbrido: formato del manifiesto remoto (catalogo.json)
// ------------------------------------------------------------------------------------------------
// Se lee con JsonUtility. Ejemplo:
// {
//   "version": 1,
//   "categorias": [ { "id": "dormitorio", "etiqueta": "Dormitorio", "sinonimos": ["cuarto"], "orden": 3 } ],
//   "objetos": [
//     { "id": "velador", "etiqueta": "Velador", "categoria": "dormitorio", "sinonimos": ["veladores", "mesita"],
//       "url": "modelos/velador.glb", "sha256": "…", "bytes": 5120, "triangulos": 120,
//       "licencia": "CC0", "autor": "Grupo 2", "fuente": "generado" }
//   ]
// }
// "url" puede ser absoluta (https://…) o relativa a la ubicación del propio catalogo.json.
// Lo genera Editor/ExportadorCatalogoRemoto.cs (modelos hechos en Unity) o
// Remoto~/herramientas/normalizar.mjs (modelos externos: Kenney, Quaternius, Poly Pizza CC0...).
// ------------------------------------------------------------------------------------------------
using System;

[Serializable]
public class ManifiestoCatalogo
{
    public int version = 1;
    public CategoriaRemota[] categorias = new CategoriaRemota[0];
    public ModeloRemoto[] objetos = new ModeloRemoto[0];
}

[Serializable]
public class CategoriaRemota
{
    public string id;
    public string etiqueta;
    public string[] sinonimos;
    public int orden;
}

[Serializable]
public class ModeloRemoto
{
    public string id;
    public string etiqueta;
    public string categoria;
    public string[] sinonimos;
    public string url;
    public string sha256;
    public long bytes;
    public int triangulos;
    public float escala = 1f;
    public float rotacionY;
    public string licencia;
    public string autor;
    public string fuente;
}
