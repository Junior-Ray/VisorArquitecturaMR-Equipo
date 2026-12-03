// GRUPO 1 – Integrante 1: Catálogo de personas
// ------------------------------------------------------------------------------------------------
// Crear el asset con: clic derecho en Assets/Features/PersonasMaqueta/Resources/PersonasMaqueta
//   → Create → Visor → Catalogo Personas  → nombre exacto: CatalogoPersonas
// Reglas de cada prefab: 1.70 m reales, pivote en los pies, máx. ~2 000 triángulos,
// 1 material URP/Lit, SIN collider, sin sombras.
// ------------------------------------------------------------------------------------------------
using UnityEngine;

[CreateAssetMenu(menuName = "Visor/Catalogo Personas", fileName = "CatalogoPersonas")]
public class CatalogoPersonas : ScriptableObject
{
    public const string RutaResources = "PersonasMaqueta/CatalogoPersonas";

    [Tooltip("Prefabs de personas estáticas (de pie, sentada, caminando en pose fija...).")]
    public GameObject[] prefabs;
}
