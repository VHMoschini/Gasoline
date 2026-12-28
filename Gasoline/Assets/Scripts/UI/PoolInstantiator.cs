using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PoolInstantiator : MonoBehaviour
{

    private List<GameObject> objects = new List<GameObject>();

    /// <summary>Troca o objeto exposto (nulo = só limpa) e devolve o novo.</summary>
    internal GameObject Replace(GameObject obj)
    {
        foreach (GameObject o in objects)
            if (o != null) Destroy(o);
        objects.Clear();
        if (obj == null) return null;
        GameObject made = Instantiate(obj, transform);
        objects.Add(made);
        return made;
    }

    internal void instantiate(GameObject obj)
    {
        foreach (GameObject o in objects)
        {
            Destroy(o);
        }

        objects.Add(Instantiate(obj, transform));
    }
}
