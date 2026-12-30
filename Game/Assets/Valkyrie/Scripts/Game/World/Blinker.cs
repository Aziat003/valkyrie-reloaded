using System.Collections.Generic;
using UnityEngine;

namespace Valkyrie.Game.World
{
    /// <summary>Моргание готовой модели: форма лица Blink, 0 открыто, 100 закрыто. Модели без такой формы не трогает.</summary>
    public class Blinker : MonoBehaviour
    {
        private const float Close = 0.07f, Open = 0.13f;

        private readonly List<SkinnedMeshRenderer> _faces = new List<SkinnedMeshRenderer>();
        private readonly List<int> _shapes = new List<int>();
        private float _wait, _time = -1f;

        public static void Attach(Transform model)
        {
            Blinker eyes = null;
            foreach (SkinnedMeshRenderer face in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (face.sharedMesh == null) continue;
                for (int i = 0; i < face.sharedMesh.blendShapeCount; i++)
                {
                    string shape = face.sharedMesh.GetBlendShapeName(i);
                    if (shape != "Blink" && !shape.EndsWith(".Blink")) continue; // импорт из FBX ставит впереди имя сетки
                    if (eyes == null) eyes = model.gameObject.AddComponent<Blinker>();
                    eyes._faces.Add(face);
                    eyes._shapes.Add(i);
                }
            }
            if (eyes != null) eyes._wait = Random.Range(0.5f, 4f);
        }

        private void Update()
        {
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
