using System.Collections.Generic;
using UnityEngine;

namespace EdoMuseum
{
    internal sealed class MuseumGeometry
    {
        private readonly Shader lit = Resources.Load<Shader>("Museum/Surface");
        private readonly Shader flat = Shader.Find("Unlit/Color");
        private readonly Shader imageShader = Shader.Find("Unlit/Texture");
        private readonly Dictionary<Color, Material> litColors = new Dictionary<Color, Material>();
        private readonly Dictionary<Color, Material> flatColors = new Dictionary<Color, Material>();
        private readonly Dictionary<string, Material> images = new Dictionary<string, Material>();
        private readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
        private readonly List<Object> owned = new List<Object>();
        private readonly Font font;
        private readonly Material worldText;

        internal MuseumGeometry()
        {
            font = Resources.Load<Font>("Museum/NotoSans-Regular") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            worldText = new Material(Resources.Load<Shader>("Museum/WorldText"));
            UpdateFontAtlas(font);
            Font.textureRebuilt += UpdateFontAtlas;
            owned.Add(worldText);
        }

        private void UpdateFontAtlas(Font rebuilt)
        {
            if (rebuilt == font)
                worldText.mainTexture = font.material.mainTexture;
        }

        internal static readonly Color Ink = Hex(0x17262C);
        internal static readonly Color Ivory = Hex(0xFCF3DE);
        internal static readonly Color Muted = Hex(0xD0C4AA);
        internal static readonly Color Brass = Hex(0xC49A58);
        internal static readonly Color Teal = Hex(0x24594F);
        internal static readonly Color Cinnabar = Hex(0x9E3930);

        internal static Color Hex(int value) => new Color32((byte)(value >> 16), (byte)(value >> 8), (byte)value, 255);

        internal Transform Group(Transform parent, string name, Vector3 position)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            group.localPosition = position;
            return group;
        }

        internal Transform Box(Transform parent, string name, Vector3 position, Vector3 size, Color color, bool solid = false, bool unlit = false)
        {
            var box = Primitive(PrimitiveType.Cube, parent, name, position, size, ColorMaterial(color, unlit));
            if (!solid)
                box.GetComponent<Collider>().enabled = false;
            return box;
        }

        internal Transform Primitive(PrimitiveType type, Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            var item = GameObject.CreatePrimitive(type).transform;
            item.name = name;
            item.SetParent(parent, false);
            item.localPosition = position;
            item.localScale = size;
            item.GetComponent<Renderer>().sharedMaterial = material;
            return item;
        }

        internal void HitBox(Transform parent, Vector3 center, Vector3 size)
        {
            var collider = parent.gameObject.AddComponent<BoxCollider>();
            collider.center = center;
            collider.size = size;
        }

        internal Material ColorMaterial(Color color, bool unlit = false)
        {
            var cache = unlit ? flatColors : litColors;
            if (cache.TryGetValue(color, out var material))
                return material;
            material = new Material(unlit ? flat : lit) { color = color };
            if (!unlit)
                material.SetFloat("_Glossiness", 0.22f);
            cache.Add(color, material);
            owned.Add(material);
            return material;
        }

        internal TextMesh Text(Transform parent, string text, Vector3 pos, float height, Color color,
            TextAnchor anchor = TextAnchor.UpperLeft, bool bold = false)
        {
            var label = Group(parent, text, pos).gameObject.AddComponent<TextMesh>();
            label.font = font;
            label.text = "И";
            label.fontSize = 84;
            label.characterSize = 0.1f;
            label.lineSpacing = 1.12f;
            label.anchor = anchor;
            label.alignment = anchor == TextAnchor.MiddleCenter || anchor == TextAnchor.UpperCenter
                ? TextAlignment.Center : TextAlignment.Left;
            label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            label.color = color;
            var renderer = label.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = worldText;
            float glyphHeight = renderer.localBounds.size.y;
            label.characterSize *= height / (glyphHeight > 0.001f ? glyphHeight : 0.61f);
            label.text = text;
            return label;
        }

        internal Vector2 Image(Transform parent, string image, Vector3 pos, Vector2 max)
        {
            if (!images.TryGetValue(image, out var material))
            {
                var texture = LoadArtwork(image);
                material = new Material(imageShader) { mainTexture = texture };
                images.Add(image, material);
                owned.Add(material);
            }

            var source = material.mainTexture;
            float aspect = source == null ? 1f : (float)source.width / source.height;
            float width = Mathf.Min(max.x, max.y * aspect);
            float height = width / aspect;
            var quad = Primitive(PrimitiveType.Quad, parent, image, pos, new Vector3(width, height, 1f), material);
            quad.GetComponent<Collider>().enabled = false;
            return new Vector2(width, height);
        }

        internal Texture2D LoadArtwork(string name)
        {
            if (textures.TryGetValue(name, out var texture))
                return texture;
            var asset = Resources.Load<TextAsset>("Museum/Artwork/" + name);
            if (asset == null)
                return null;
            texture = new Texture2D(2, 2, TextureFormat.RGB24, true) { name = name };
            if (!ImageConversion.LoadImage(texture, asset.bytes, true))
            {
                Object.Destroy(texture);
                return null;
            }
            textures.Add(name, texture);
            owned.Add(texture);
            return texture;
        }

        internal void Frame(Transform parent, string image)
        {
            Vector2 size = Image(parent, image, new Vector3(0f, 0f, -0.075f), new Vector2(1.58f, 1.24f));
            Box(parent, "Passe-partout", new Vector3(0f, 0f, -0.019f),
                new Vector3(size.x + 0.20f, size.y + 0.20f, 0.086f), Ivory);
            float w = size.x + 0.27f, h = size.y + 0.27f;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Box(parent, "Wood frame", new Vector3(sign * w * 0.5f, 0f, -0.059f),
                    new Vector3(0.063f, h + 0.062f, 0.09f), Hex(0x4E392D));
                Box(parent, "Wood frame", new Vector3(0f, sign * h * 0.5f, -0.059f),
                    new Vector3(w, 0.063f, 0.09f), Hex(0x4E392D));
            }
        }

        internal Transform Replica(Transform parent, MuseumCatalog.Form kind, Vector3 position, float size)
        {
            bool bowl = kind == MuseumCatalog.Form.TeaBowl;
            var root = Group(parent, bowl ? "Raku bowl, educational reconstruction" : "Satsuma burner, educational reconstruction", position);
            root.localScale = Vector3.one * size;
            if (bowl)
            {
                Lathe(root, "Hand-formed clay", new[]
                {
                    new Vector2(0.03f, 0.024f), new Vector2(0.24f, 0.024f), new Vector2(0.26f, 0.075f),
                    new Vector2(0.32f, 0.09f), new Vector2(0.43f, 0.22f), new Vector2(0.48f, 0.46f),
                    new Vector2(0.47f, 0.60f), new Vector2(0.43f, 0.60f), new Vector2(0.41f, 0.29f),
                    new Vector2(0.31f, 0.155f), new Vector2(0.04f, 0.145f)
                }, ColorMaterial(Hex(0x352D28)), 0.024f);
                Lathe(root, "Unglazed ring", new[] { new Vector2(0.02f, 0.008f), new Vector2(0.245f, 0.008f),
                    new Vector2(0.25f, 0.055f) }, ColorMaterial(Hex(0x855741)), 0.01f);
            }
            else
            {
                Lathe(root, "Glazed body", new[] { new Vector2(0.04f, 0.10f), new Vector2(0.24f, 0.10f),
                    new Vector2(0.40f, 0.23f), new Vector2(0.46f, 0.39f), new Vector2(0.43f, 0.51f),
                    new Vector2(0.38f, 0.58f), new Vector2(0.36f, 0.56f), new Vector2(0.30f, 0.23f),
                    new Vector2(0.04f, 0.21f) }, ColorMaterial(Hex(0xE4CA95)), 0f);
                Lathe(root, "Gold lip", new[] { new Vector2(0.388f, 0.55f), new Vector2(0.393f, 0.585f),
                    new Vector2(0.374f, 0.596f) }, ColorMaterial(Brass), 0f);
                for (int i = 0; i < 12; i++)
                {
                    float angle = i * (Mathf.PI * 2f / 12f);
                    Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    var rib = Box(root, "Pierced lid rib", direction * 0.24f + Vector3.up * 0.615f,
                        new Vector3(0.32f, 0.049f, 0.044f), Brass);
                    rib.localRotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, -17f);
                    var emblem = Primitive(PrimitiveType.Sphere, root, "Enamel", direction * 0.439f + Vector3.up * 0.38f,
                        Vector3.one * 0.057f, ColorMaterial(i % 2 == 0 ? Cinnabar : Teal));
                    emblem.GetComponent<Collider>().enabled = false;
                    if (i % 4 == 0)
                    {
                        var foot = Primitive(PrimitiveType.Sphere, root, "Foot", direction * 0.245f + Vector3.up * 0.086f,
                            new Vector3(0.12f, 0.16f, 0.12f), ColorMaterial(Hex(0xA97F46)));
                        foot.GetComponent<Collider>().enabled = false;
                    }
                }
                var knob = Primitive(PrimitiveType.Sphere, root, "Lid knob", Vector3.up * 0.73f,
                    new Vector3(0.154f, 0.12f, 0.154f), ColorMaterial(Brass));
                knob.GetComponent<Collider>().enabled = false;
            }
            return root;
        }

        private void Lathe(Transform parent, string name, Vector2[] profile, Material material, float irregularity)
        {
            const int segments = 64;
            var vertices = new Vector3[profile.Length * segments];
            var triangles = new int[(profile.Length - 1) * segments * 6];
            int index = 0;
            for (int row = 0; row < profile.Length; row++)
            {
                for (int s = 0; s < segments; s++)
                {
                    float angle = s * Mathf.PI * 2f / segments;
                    float radius = profile[row].x * (1f + irregularity * Mathf.Sin(5f * angle + row * 0.18f));
                    float y = profile[row].y + irregularity * 0.38f * Mathf.Sin(3f * angle);
                    int a = row * segments + s;
                    vertices[a] = new Vector3(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius);
                    if (row == profile.Length - 1)
                        continue;
                    int b = row * segments + (s + 1) % segments;
                    triangles[index++] = a; triangles[index++] = a + segments; triangles[index++] = b;
                    triangles[index++] = b; triangles[index++] = a + segments; triangles[index++] = b + segments;
                }
            }

            var mesh = new Mesh { name = name, vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var node = Group(parent, name, Vector3.zero).gameObject;
            node.AddComponent<MeshFilter>().sharedMesh = mesh;
            node.AddComponent<MeshRenderer>().sharedMaterial = material;
            owned.Add(mesh);
        }

        internal void Dispose()
        {
            Font.textureRebuilt -= UpdateFontAtlas;
            foreach (var item in owned)
                Object.Destroy(item);
        }
    }
}
