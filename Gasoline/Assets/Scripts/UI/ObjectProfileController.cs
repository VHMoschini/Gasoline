using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ObjectProfileController : MonoBehaviour
{
    [SerializeField] private List<ObjectProfile> objects = new List<ObjectProfile>();
    [SerializeField] private bool canLoop = true;

    private int actualIndex = 0;

    void Start()
    {
        RefreshObjsProfile();
    }

    private void RefreshObjsProfile()
    {
        if (objects.Count == 0) return;
        // um objeto pode servir a mais de uma categoria (a mesma câmera, por exemplo)
        List<GameObject> active = objects[actualIndex].objs;
        for (int i = 0; i < objects.Count; i++)
            foreach (GameObject obj in objects[i].objs)
                if (!active.Contains(obj)) obj.SetActive(false);
        foreach (GameObject obj in active) obj.SetActive(true);
    }

    /// <summary>Vai direto para um perfil (toque no ícone).</summary>
    public void SetObjProfile(int index)
    {
        if (index < 0 || index >= objects.Count) return;
        actualIndex = index;
        RefreshObjsProfile();
    }

    public void IncrementObjProfile()
    {

        if (actualIndex + 1 == objects.Count)
        {
            if (canLoop)
                actualIndex = 0;
        }
        else
        {
            actualIndex++;
        }

        RefreshObjsProfile();
    }
    public void DecrementObjProfile()
    {
        if (actualIndex - 1 < 0)
        {
            if (canLoop)
                actualIndex = objects.Count - 1;
        }
        else
        {
            actualIndex--;
        }

        RefreshObjsProfile();
    }
}

[Serializable]
public struct ObjectProfile
{
    [SerializeField] internal string profileName;
    [SerializeField] internal List<GameObject> objs;
}
