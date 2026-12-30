using System.Collections.Generic;
using UnityEngine;

namespace Valkyrie.Game.World
{
    /// <summary>
    /// Мягкий свет на лицах готовых моделей: материалы Standard со словом Head в имени получают шейдер Valkyrie/Skin.
    /// Сами файлы моделей не меняются, а новый материал один на всех, у кого был прежний.
    /// </summary>
    public static class SkinLight
    {
        private static readonly Dictionary<Material, Material> Made = new Dictionary<Material, Material>();

        public static void Apply(Transform model)
        {
            var shader = Resources.Load<Shader>("ValkyrieShaders/Skin");
            if (shader == null || !shader.isSupported) return;
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
            {
                Material[] all = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < all.Length; i++)
                {
                    if (!IsSkin(all[i])) continue;
                    Material skin;
                    if (!Made.TryGetValue(all[i], out skin) || skin == null)
                    {
                        skin = new Material(all[i]) { shader = shader, name = all[i].name + " (кожа)" };
                        skin.renderQueue = -1;
                        Made[all[i]] = skin;
                    }
                    all[i] = skin;
                    changed = true;
                }
                if (changed) r.sharedMaterials = all;
            }
        }

        private static bool IsSkin(Material m)
        {
            return m != null && m.name.Contains("Head") && m.shader != null && m.shader.name == "Standard"
                && m.HasProperty("_Mode") && m.GetFloat("_Mode") < 0.5f // только непрозрачные: волосы карточками не трогаем
                && m.GetTexture("_MetallicGlossMap") != null;
        }
    }
}
