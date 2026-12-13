using UnityEngine;

namespace MarbleRush.Presentation
{
    /// <summary>
    /// Materials for gift particles and trails, made in code. They use Unity's built-in Sprites/Default shader: it is
    /// unlit, tinted by vertex color, renders under URP, and is always included in builds, so no material asset is needed.
    /// </summary>
    public static class EffectMaterials
    {
        static Material _softDot;
        static Material _plain;

        /// <summary>A round, soft-edged dot for particles.</summary>
        public static Material SoftDot => _softDot ??= Create("Gift Particles", SoftDotTexture(64));

        /// <summary>Untextured, for trails.</summary>
        public static Material Plain => _plain ??= Create("Gift Trail", null);

        static Material Create(string name, Texture2D texture)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                Debug.LogError("[Gifts] Shader Sprites/Default not found; gift effects will render magenta.");
                shader = Shader.Find("Hidden/InternalErrorShader");
            }

            var material = new Material(shader) { name = name };
            if (texture != null)
                material.mainTexture = texture;
            return material;
        }

        static Texture2D SoftDotTexture(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Soft Dot",
                wrapMode = TextureWrapMode.Clamp,
            };
            var pixels = new Color32[size * size];
            float center = (size - 1) / 2f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float distance = Mathf.Sqrt((x - center) * (x - center) + (y - center) * (y - center)) / center;
                float alpha = Mathf.Clamp01(1f - distance);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * alpha * 255));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }
    }
}
