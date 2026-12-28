using System.Collections.Generic;
using UnityEngine;
using Gasoline.FX;

namespace Gasoline.Cars
{
    /// <summary>O que o carro está usando. Peça nula = a de série.</summary>
    public struct CarLoadout
    {
        public CarModelData car;
        public ItemData wheel, bumper, spoiler, extra, livery, color;

        public static CarLoadout FromPlayer(CarModelData fallback)
        {
            ItemData chosen = PlayerDatabase.GetEquipedItemsByType(SaveItem.ItemType.Carro);
            return new CarLoadout
            {
                car = chosen != null && chosen.car != null ? chosen.car : fallback,
                wheel = PlayerDatabase.GetEquipedItemsByType(SaveItem.ItemType.Wheel),
                bumper = PlayerDatabase.GetEquipedItemsByType(SaveItem.ItemType.Bumper),
                spoiler = PlayerDatabase.GetEquipedItemsByType(SaveItem.ItemType.Spoiler),
                extra = PlayerDatabase.GetEquipedItemsByType(SaveItem.ItemType.Acessorio),
                livery = PlayerDatabase.GetEquipedItemsByType(SaveItem.ItemType.Adesivo),
                color = PlayerDatabase.GetEquipedItemsByType(SaveItem.ItemType.Color)
            };
        }

        /// <summary>Troca um item (para mostrar na loja como ficaria).</summary>
        public CarLoadout With(ItemData item)
        {
            CarLoadout l = this;
            if (item == null) return l;
            switch (item.type)
            {
                case SaveItem.ItemType.Carro: if (item.car != null) l.car = item.car; break;
                case SaveItem.ItemType.Wheel: l.wheel = item; break;
                case SaveItem.ItemType.Bumper: l.bumper = item; break;
                case SaveItem.ItemType.Spoiler: l.spoiler = item; break;
                case SaveItem.ItemType.Acessorio: l.extra = item; break;
                case SaveItem.ItemType.Adesivo: l.livery = item; break;
                case SaveItem.ItemType.Color: l.color = item; break;
            }
            return l;
        }

        /// <summary>Carro + peças. Cor e adesivo são só visuais.</summary>
        public CarStats Stats
        {
            get
            {
                CarStats s = car != null ? car.stats : new CarStats();
                if (wheel != null) s += wheel.stats;
                if (bumper != null) s += bumper.stats;
                if (spoiler != null) s += spoiler.stats;
                if (extra != null) s += extra.stats;
                return s.Clamped();
            }
        }
    }

    /// <summary>
    /// Monta qualquer carro do catálogo no mesmo prefab: junta carroceria e peças numa malha só
    /// (um draw call por carro), coloca as rodas, e leva colisor, escapamento, marcas de pneu e
    /// lanternas para o lugar. Usado igual na garagem e na corrida.
    /// </summary>
    public class CarModel : MonoBehaviour
    {
        [Tooltip("Carro usado quando nada foi escolhido.")]
        public CarModelData defaultCar;
        [Tooltip("Carroceria: a malha é trocada aqui e a pintura no renderer ao lado.")]
        public MeshFilter body;
        public MeshRenderer paint;
        [Tooltip("Frente E, frente D, trás E, trás D.")]
        public Transform[] wheelRoots = new Transform[4];
        public MeshFilter[] wheels = new MeshFilter[4];
        [Tooltip("Suporte das peças antigas, que são objetos soltos (para-choque, aerofólio).")]
        public PoolInstantiator bumperHolder, spoilerHolder;

        [Header("Só na corrida")]
        public BoxCollider box;
        [Tooltip("Marcas de pneu, na ordem das rodas.")]
        public Transform[] skids = new Transform[0];
        [Tooltip("Escapamentos e chamas: acompanham a traseira.")]
        public Transform[] exhausts = new Transform[0];
        public CarLightTrails trails;

        public CarModelData Car { get; private set; }

        /// <summary>Multiplica o boost ganho no drift (vem do atributo drift).</summary>
        public float DriftBoost { get; set; } = 1f;

        private Mesh _mesh;
        private bool _built;
        private Vector3[] _exhaust0;
        private Vector3 _box0, _boxCenter0, _trailL, _trailR;

        public bool Built { get { return _built; } }

        private void OnDestroy() { if (_mesh != null) Destroy(_mesh); }

        public void ApplyPlayer() { Apply(CarLoadout.FromPlayer(defaultCar)); }

        public void Apply(CarLoadout l)
        {
            CarModelData car = l.car != null ? l.car : defaultCar;
            if (car == null || car.body == null || body == null) return;
            CacheBase();
            Car = car;
            _built = true;

            // ---- carroceria + peças numa malha
            List<CombineInstance> list = new List<CombineInstance>();
            Add(list, car.body);
            Add(list, PartMesh(car, l.bumper, "Bumper_Serie"));
            Add(list, PartMesh(car, l.spoiler, "Spoiler_Serie"));
            Add(list, PartMesh(car, l.extra, "Extra_Serie"));
            Add(list, PartMesh(car, l.livery, "Livery_Serie"));
            if (list.Count == 1) body.sharedMesh = car.body;
            else
            {
                if (_mesh == null) { _mesh = new Mesh(); _mesh.name = "Carro montado"; }
                _mesh.Clear();
                _mesh.CombineMeshes(list.ToArray(), true, false, false);
                body.sharedMesh = _mesh;
            }
            if (paint != null)
            {
                Material m = l.color != null ? l.color.colorMaterial : car.defaultPaint;
                if (m != null) paint.sharedMaterial = m;
            }

            Legacy(bumperHolder, l.bumper, car);
            Legacy(spoilerHolder, l.spoiler, car);
            Wheels(car, l.wheel);
            Fit(car);
        }

        private static Mesh PartMesh(CarModelData car, ItemData item, string stock)
        {
            if (item != null && item.carObject != null) return null;   // peça antiga: objeto solto
            string id = item != null && !string.IsNullOrEmpty(item.partId) ? item.partId : stock;
            return car.Part(id);
        }

        private static void Add(List<CombineInstance> list, Mesh m)
        {
            if (m == null || m.vertexCount == 0) return;
            if (!m.isReadable && list.Count > 0) return;
            list.Add(new CombineInstance { mesh = m, transform = Matrix4x4.identity });
        }

        /// <summary>Peça antiga, feita para o Clássico: vai para o ponto equivalente do outro carro.</summary>
        private void Legacy(PoolInstantiator holder, ItemData item, CarModelData car)
        {
            if (holder == null) return;
            GameObject go = item != null && item.carObject != null ? holder.Replace(item.carObject) : holder.Replace(null);
            if (go == null || defaultCar == null || car == defaultCar) return;
            Transform space = body.transform;
            float kx = car.halfWidth / defaultCar.halfWidth;
            foreach (MeshRenderer r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.transform.parent != null && r.transform.parent.GetComponentInParent<MeshRenderer>() != null &&
                    r.transform.parent.IsChildOf(go.transform)) continue;   // filho acompanha o pai
                Vector3 p = space.InverseTransformPoint(r.bounds.center), q = p;
                q.x *= kx;
                if (p.z > 0.9f)
                {
                    q.z += car.nose - defaultCar.nose;
                    if (p.y > 0.75f && car.hood > 1.2f)
                    {
                        // sem capô (a van): o que ia em cima dele vai para trás, como motor traseiro
                        r.transform.rotation = Quaternion.AngleAxis(180f, space.up) * r.transform.rotation;
                        p = space.InverseTransformPoint(r.bounds.center);
                        q = new Vector3(0f, 1f, car.tail - 0.12f);
                    }
                    else if (p.y > 0.75f) q.y += car.hood - defaultCar.hood;
                }
                else if (p.z < -0.8f && p.y > 1.2f)
                {
                    q.z += car.spoilerZ - defaultCar.spoilerZ;
                    q.y += car.spoilerY - defaultCar.spoilerY;
                }
                else if (p.z < -0.9f) q.z += car.tail - defaultCar.tail;
                else if (p.y > 1.2f) q.y += car.roof - defaultCar.roof;
                r.transform.position += space.TransformPoint(q) - space.TransformPoint(p);
            }
        }

        private void Wheels(CarModelData car, ItemData item)
        {
            Mesh mesh = car.stockWheel;
            Material mat = car.wheelMaterial;
            bool unit = car != defaultCar;   // rodas novas: raio 0,5 e largura 0,4
            if (item != null && item.wheelMesh != null) { mesh = item.wheelMesh; mat = item.wheelMaterial; unit = false; }
            for (int i = 0; i < wheels.Length; i++)
            {
                if (wheels[i] == null || wheelRoots[i] == null) continue;
                bool left = i % 2 == 0, front = i < 2;
                wheelRoots[i].localPosition = new Vector3(left ? -car.track : car.track, car.wheelRadius,
                                                          front ? car.wheelBase * 0.5f : -car.wheelBase * 0.5f);
                wheels[i].sharedMesh = mesh;
                MeshRenderer r = wheels[i].GetComponent<MeshRenderer>();
                if (mat != null) r.sharedMaterial = mat;
                bool factory = item == null || item.wheelMesh == null ? !unit : false;
                // a roda original do Clássico tem o lado de fora em -x; todas as outras, em +x
                wheels[i].transform.localRotation = Quaternion.Euler(0f, factory ? 0f : 180f, 0f);
                Vector3 e = mesh.bounds.extents;
                wheels[i].transform.localScale = factory
                    ? Vector3.one
                    : new Vector3(car.tyreWidth * 0.5f / e.x, car.wheelRadius / e.y, car.wheelRadius / e.y);
            }
        }

        private void CacheBase()
        {
            if (_exhaust0 != null) return;
            _exhaust0 = new Vector3[exhausts.Length];
            for (int i = 0; i < exhausts.Length; i++) if (exhausts[i] != null) _exhaust0[i] = exhausts[i].localPosition;
            if (box != null) { _box0 = box.size; _boxCenter0 = box.center; }
            if (trails != null) { _trailL = trails.leftLight; _trailR = trails.rightLight; }
        }

        private void Fit(CarModelData car)
        {
            if (defaultCar == null) return;
            float dz = car.tail - defaultCar.tail, kx = car.halfWidth / defaultCar.halfWidth;
            for (int i = 0; i < exhausts.Length; i++)
                if (exhausts[i] != null)
                    exhausts[i].localPosition = _exhaust0[i] + new Vector3(0f, car == defaultCar ? 0f : -0.12f, dz);
            for (int i = 0; i < skids.Length; i++)
                if (skids[i] != null && wheelRoots[i] != null)
                {
                    Vector3 p = wheelRoots[i].localPosition;
                    skids[i].localPosition = new Vector3(p.x, skids[i].localPosition.y, p.z);
                }
            if (box != null)
            {
                float len = (car.nose - car.tail) - (defaultCar.nose - defaultCar.tail);
                box.size = new Vector3(_box0.x * kx, _box0.y, _box0.z + len);
                box.center = _boxCenter0 + new Vector3(0f, 0f, (car.nose + car.tail) * 0.5f - (defaultCar.nose + defaultCar.tail) * 0.5f);
            }
            if (trails != null)
            {
                Vector3 d = new Vector3(0f, 0f, dz);
                trails.leftLight = new Vector3(_trailL.x * kx, _trailL.y, _trailL.z) + d;
                trails.rightLight = new Vector3(_trailR.x * kx, _trailR.y, _trailR.z) + d;
            }
        }
    }
}
