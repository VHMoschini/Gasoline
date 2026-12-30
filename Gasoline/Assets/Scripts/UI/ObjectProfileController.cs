using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ObjectProfileController : MonoBehaviour
{
    [SerializeField] private List<ObjectProfile> objects = new List<ObjectProfile>();
    [SerializeField] private bool canLoop = true;
    [Tooltip("Escurece a tela na troca: para perfis que mudam o cenário inteiro.")]
    [SerializeField] private bool fadeBetween = false;
    [Tooltip("Opcional: marca que desliza até o ícone aceso (o objeto \"Selected\" do perfil).")]
    [SerializeField] private RectTransform marker;
    [Tooltip("Distância do centro do ícone até a marca.")]
    [SerializeField] private float markerSide = -58f;

    private int actualIndex = 0;

    void Start()
    {
        Apply(false);
    }

    private void OnEnable()
    {
        if (_started) Mark(false);
    }

    private bool _started;
    private Vector3 _markFrom, _markTo;

    private void RefreshObjsProfile()
    {
        SceneLoader loader = fadeBetween ? FindFirstObjectByType<SceneLoader>() : null;
        if (loader != null) loader.Blink(() => Apply(true));   // vale o último toque dado durante o escuro
        else Apply(true);
    }

    private void Apply(bool animate)
    {
        if (objects.Count == 0) return;
        _started = true;
        // um objeto pode servir a mais de uma categoria (a mesma câmera, por exemplo)
        List<GameObject> active = objects[actualIndex].objs;
        for (int i = 0; i < objects.Count; i++)
            foreach (GameObject obj in objects[i].objs)
                if (!active.Contains(obj)) obj.SetActive(false);
        foreach (GameObject obj in active) obj.SetActive(true);
        Mark(animate);
    }

    private void Mark(bool animate)
    {
        if (marker == null || objects.Count == 0) return;
        GameObject icon = objects[actualIndex].objs.Find(o => o.name == "Selected");
        if (icon == null) return;
        _markFrom = marker.localPosition;
        _markTo = marker.parent.InverseTransformPoint(icon.transform.position);
        _markTo.x += markerSide;
        _markTo.z = 0f;
        if (!animate) { marker.localPosition = _markTo; return; }
        Gasoline.UI.UIMotion.Value(marker, 0.2f, 0f, u => marker.localPosition = Vector3.Lerp(_markFrom, _markTo, u));
        Gasoline.UI.UIMotion.Punch(icon.transform, 0.22f);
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
