// GRUPO 2 – Integrante 3: Colocación en la escena
// ------------------------------------------------------------------------------------------------
// CONTRATO: Colocar / EliminarUltimo / EliminarTodo / RotarUltimo.
//
// Pasos sugeridos:
//   1. Raycast con VisorArquitecturaManager.Instancia.RayoPuntero; si no toca piso,
//      punto 2 m frente a CamaraPrincipal bajado al piso con otro raycast.
//   2. Solo superficies con normal.y > 0.7.
//   3. Apoyar el objeto por su base y orientarlo hacia el usuario.
//   4. Crearlo como hijo de ContenedorModelo/ObjetosAgregados (ObtenerRaiz()).
//   5. Guardar una pila para "eliminar último".
// En Modo Maqueta NO se coloca: el visor apaga los colliders del edificio.
// ------------------------------------------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

public class ColocadorObjetos : MonoBehaviour
{
    public const string NombreRaiz = "ObjetosAgregados";

    private readonly List<GameObject> colocados = new List<GameObject>();

    /// <summary>Coloca el objeto en el piso. Devuelve false si no pudo.</summary>
    public bool Colocar(EntradaObjeto entrada)
    {
        if (entrada == null || entrada.prefab == null) return false;

        // TODO (Integrante 3): raycast al piso, instanciar bajo ObtenerRaiz(), agregar a 'colocados'.

        return false;
    }

    public void EliminarUltimo()
    {
        // TODO (Integrante 3)
    }

    public void EliminarTodo()
    {
        // TODO (Integrante 3)
    }

    public void RotarUltimo(float grados)
    {
        // TODO (Integrante 3)
    }

    /// <summary>Devuelve (o crea) el hijo ObjetosAgregados del edificio actual. Null si no hay modelo.</summary>
    protected Transform ObtenerRaiz()
    {
        VisorArquitecturaManager visor = VisorArquitecturaManager.Instancia;
        if (visor == null || visor.ContenedorModelo == null) return null;

        Transform raiz = visor.ContenedorModelo.Find(NombreRaiz);
        if (raiz == null)
        {
            raiz = new GameObject(NombreRaiz).transform;
            raiz.SetParent(visor.ContenedorModelo, false);
        }
        return raiz;
    }
}
