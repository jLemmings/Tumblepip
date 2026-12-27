using UnityEngine;

namespace Tumblepip.View
{
    /// <summary>Colours objects that share one material.</summary>
    public static class Paint
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        private static MaterialPropertyBlock _block;
        private static Material _surface;
        private static Material _die;
        private static Material _flat;

        /// <summary>From Resources, because builds drop shaders that no asset uses.</summary>
        public static Material Surface =>
            _surface != null ? _surface : _surface = Resources.Load<Material>("Surface");

        /// <summary>Without light and shadow.</summary>
        public static Material Flat =>
            _flat != null ? _flat : _flat = Resources.Load<Material>("Flat");

        public static Material Die
        {
            get
            {
                if (_die != null) return _die;
                _die = new Material(Surface) { name = "Die" };
                _die.SetTexture(BaseMap, DieArt.Texture);
                return _die;
            }
        }

        /// <summary>After the dice got another look.</summary>
        public static void RefreshDie()
        {
            if (_die != null) _die.SetTexture(BaseMap, DieArt.Texture);
        }

        public static void Glow(Renderer renderer, Color color, Color glow)
        {
            _block ??= new MaterialPropertyBlock();
            _block.SetColor(BaseColor, color);
            _block.SetColor(EmissionColor, glow);
            renderer.SetPropertyBlock(_block);
        }

        public static Transform Primitive(PrimitiveType type, Transform parent, Color color)
        {
            // Not CreatePrimitive: it adds a collider, and builds leave out physics.
            var item = new GameObject(type.ToString());
            item.transform.SetParent(parent, false);
            item.AddComponent<MeshFilter>().sharedMesh = MeshOf(type);
            var renderer = item.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Surface;
            color.a = 1;
            Glow(renderer, color, Color.black);
            return item.transform;
        }

        /// <summary>The meshes that CreatePrimitive uses. The ones without "New-" are larger.</summary>
        private static Mesh MeshOf(PrimitiveType type) => Resources.GetBuiltinResource<Mesh>(
            type == PrimitiveType.Cube ? "Cube.fbx" : $"New-{type}.fbx");
    }
}
