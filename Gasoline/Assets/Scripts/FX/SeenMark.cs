using UnityEngine;
/// <summary>Só para o OcclusionTool medir o que a câmera desenha. Nenhuma cena guarda isto.</summary>
[ExecuteAlways] public class SeenMark : MonoBehaviour { public static Camera cam; public static long tris; public static int count; public int n; void OnWillRenderObject() { if (Camera.current != cam) return; tris += n; count++; } }
