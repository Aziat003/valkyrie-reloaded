using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Valkyrie.Game.World
{
    /// <summary>
    /// Прячет фигуру или постройку, оставляя её тень, и возвращает всё как было. Режим теней у каждой части свой:
    /// у готовых моделей подробная сетка тени не бросает, а отдельная простая, наоборот, видна только как тень.
    /// </summary>
    public class ShadowVeil
    {
        private readonly Dictionary<Renderer, ShadowCastingMode> _was = new Dictionary<Renderer, ShadowCastingMode>();

        public void Hide(Transform root)
        {
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (_was.ContainsKey(r)) continue;
                _was[r] = r.shadowCastingMode;
                if (r.shadowCastingMode == ShadowCastingMode.Off) r.forceRenderingOff = true;
                else r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            }
        }

        public void Show()
        {
            foreach (KeyValuePair<Renderer, ShadowCastingMode> was in _was)
            {
                if (was.Key == null) continue; // оружие успели сменить
                was.Key.shadowCastingMode = was.Value;
                was.Key.forceRenderingOff = false;
            }
            _was.Clear();
        }
    }
}
