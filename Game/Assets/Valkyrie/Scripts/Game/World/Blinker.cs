using System.Collections.Generic;
using UnityEngine;

namespace Valkyrie.Game.World
{
    /// <summary>Глаза готовой модели: моргание формой лица Blink (0 открыто, 100 закрыто) и прищур формой Squint. Модели без Blink не трогает.</summary>
    public class Blinker : MonoBehaviour
    {
        private const float Close = 0.07f, Open = 0.13f;

        private readonly List<SkinnedMeshRenderer> _faces = new List<SkinnedMeshRenderer>();
        private readonly List<int> _shapes = new List<int>(), _squints = new List<int>(); // у сетки без прищура −1
        private float _wait, _time = -1f, _squint;

        /// <summary>Насколько прищурен, 0–100.</summary>
        [System.NonSerialized] public float Squint;

        public static Blinker Attach(Transform model)
        {
            Blinker eyes = null;
            foreach (SkinnedMeshRenderer face in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (face.sharedMesh == null) continue;
                int blink = Shape(face.sharedMesh, "Blink");
                if (blink < 0) continue;
                if (eyes == null) eyes = model.gameObject.AddComponent<Blinker>();
                eyes._faces.Add(face);
                eyes._shapes.Add(blink);
                eyes._squints.Add(Shape(face.sharedMesh, "Squint"));
            }
            if (eyes != null) eyes._wait = Random.Range(0.5f, 4f);
            return eyes;
        }

        private static int Shape(Mesh mesh, string name)
        {
            for (int i = 0; i < mesh.blendShapeCount; i++)
            {
                string shape = mesh.GetBlendShapeName(i);
                if (shape == name || shape.EndsWith("." + name)) return i; // импорт из FBX ставит впереди имя сетки
            }
            return -1;
        }

        private void Update()
        {
            if (_squint != Squint)
            {
                _squint = Mathf.MoveTowards(_squint, Squint, Time.deltaTime * 150f);
                for (int i = 0; i < _faces.Count; i++) if (_faces[i] != null && _squints[i] >= 0) _faces[i].SetBlendShapeWeight(_squints[i], _squint);
            }
            if (_time < 0f)
            {
                _wait -= Time.deltaTime;
                if (_wait > 0f) return;
                _time = 0f;
            }
            _time += Time.deltaTime;
            float shut = _time < Close ? _time / Close : 1f - (_time - Close) / Open;
            if (shut <= 0f)
            {
                shut = 0f;
                _time = -1f;
                _wait = Random.value < 0.15f ? 0.12f : Random.Range(2.2f, 5.5f); // изредка моргает дважды подряд
            }
            for (int i = 0; i < _faces.Count; i++) if (_faces[i] != null) _faces[i].SetBlendShapeWeight(_shapes[i], 100f * Mathf.SmoothStep(0f, 1f, shut));
        }
    }
}
