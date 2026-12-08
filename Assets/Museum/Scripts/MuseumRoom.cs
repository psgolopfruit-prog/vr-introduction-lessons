using System;
using UnityEngine;

namespace EdoMuseum
{
    internal sealed class MuseumRoom
    {
        internal static readonly Vector3 Arrival = new Vector3(0f, 0f, -5.9f);
        private readonly Transform root;
        private readonly MuseumGeometry art;
        private readonly MuseumTour tour;
        private readonly Color wall = MuseumGeometry.Hex(0xDECDB2);
        private readonly Color darkWood = MuseumGeometry.Hex(0x382B23);
        private readonly Color plinth = MuseumGeometry.Hex(0xEDE0C5);

        internal MuseumRoom(Transform root, MuseumGeometry art, MuseumTour tour)
        {
            this.root = root;
            this.art = art;
            this.tour = tour;
        }

        internal void Build()
        {
            Box("Foundation", new Vector3(0f, -0.15f, 0f), new Vector3(13f, 0.3f, 16.2f), darkWood, true);
            Color[] floor = { MuseumGeometry.Hex(0x806244), MuseumGeometry.Hex(0x8A6A4D), MuseumGeometry.Hex(0x977556) };
            for (int i = 0; i < 13; i++)
                Box("Oak board", new Vector3(i - 6f, 0.001f, 0f), new Vector3(0.987f, 0.025f, 16f), floor[(i * 2) % floor.Length]);

            Box("Left wall", new Vector3(-6.52f, 1.85f, 0f), new Vector3(0.28f, 3.7f, 16.2f), wall, true);
            Box("Right wall", new Vector3(6.52f, 1.85f, 0f), new Vector3(0.28f, 3.7f, 16.2f), wall, true);
            Box("North wall", new Vector3(0f, 1.85f, 8.02f), new Vector3(13.3f, 3.7f, 0.28f), wall, true);
            Box("South wall", new Vector3(0f, 1.85f, -8.02f), new Vector3(13.3f, 3.7f, 0.28f), wall, true);
            Box("Ceiling", new Vector3(0f, 3.84f, 0f), new Vector3(13.3f, 0.2f, 16.3f), MuseumGeometry.Hex(0xEADCBF));

            for (int side = -1; side <= 1; side += 2)
            {
                Box("Side skirting", new Vector3(side * 6.35f, 0.12f, 0f), new Vector3(0.10f, 0.24f, 15.85f), darkWood);
                Box("Side frieze", new Vector3(side * 6.34f, 3.17f, 0f), new Vector3(0.13f, 0.22f, 15.85f), darkWood);
                Box("End skirting", new Vector3(0f, 0.12f, side * 7.87f), new Vector3(13f, 0.24f, 0.10f), darkWood);
                for (int column = -1; column <= 1; column++)
                    Box("Wall pilaster", new Vector3(side * 6.29f, 1.62f, column * 4.7f),
                        new Vector3(0.24f, 3.18f, 0.21f), darkWood);
            }

            for (int beam = -2; beam <= 2; beam++)
            {
                Box("Exposed roof beam", new Vector3(0f, 3.62f, beam * 3.18f), new Vector3(13f, 0.22f, 0.22f), darkWood);
                for (int side = -1; side <= 1; side += 2)
                {
                    var lamp = art.Group(root, "Paper lantern", new Vector3(side * 3.72f, 3.30f, beam * 3.18f));
                    art.Box(lamp, "Lantern shade", Vector3.zero, new Vector3(0.38f, 0.24f, 0.38f), MuseumGeometry.Ivory, unlit: true);
                    art.Box(lamp, "Lantern rim", new Vector3(0f, -0.13f, 0f), new Vector3(0.42f, 0.04f, 0.42f), darkWood);
                    var light = lamp.gameObject.AddComponent<Light>();
                    light.type = LightType.Point;
                    light.range = 5.9f;
                    light.intensity = 0.48f;
                    light.color = new Color(1f, 0.85f, 0.71f);
                }
            }

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.68f, 0.64f, 0.59f);
            var fill = art.Group(root, "Soft fill light", new Vector3(0f, 3f, -1.5f));
            fill.localRotation = Quaternion.Euler(68f, -28f, 0f);
            var directional = fill.gameObject.AddComponent<Light>();
            directional.type = LightType.Directional;
            directional.intensity = 0.78f;
            directional.color = new Color(1f, 0.93f, 0.82f);

            Print(0, new Vector3(-6.32f, 1.82f, -2.45f), -90f);
            Print(1, new Vector3(-6.32f, 1.82f, 2.40f), -90f);
            Print(2, new Vector3(6.32f, 1.86f, -2.45f), 90f);
            Print(3, new Vector3(6.32f, 1.86f, 2.40f), 90f);
            Object(4, new Vector3(-2.00f, 0f, 5.45f));
            Object(5, new Vector3(2.00f, 0f, 5.45f));

            Pad("Вход", Arrival, 0f);
            Pad("Хокусай", new Vector3(-3.75f, 0f, -2.5f), -90f);
            Pad("Фудзи", new Vector3(-3.75f, 0f, 2.35f), -90f);
            Pad("Сад", new Vector3(3.75f, 0f, -2.5f), 90f);
            Pad("Зимний Эдо", new Vector3(3.75f, 0f, 2.35f), 90f);
            Pad("Керамика", new Vector3(0f, 0f, 3.78f), 0f);

            var sign = art.Group(root, "Entrance board", new Vector3(0f, 1.96f, -2.88f));
            art.Box(sign, "Entrance board", Vector3.zero, new Vector3(2.28f, 1.06f, 0.11f), MuseumGeometry.Ink);
            art.Box(sign, "Accent", new Vector3(0f, 0.45f, -0.066f), new Vector3(2.02f, 0.016f, 0.017f), MuseumGeometry.Brass);
            art.Text(sign, "ЯПОНИЯ ЭПОХИ ЭДО", new Vector3(0f, 0.23f, -0.069f), 0.13f,
                MuseumGeometry.Ivory, TextAnchor.MiddleCenter, true);
            art.Text(sign, "Найди четыре экспоната с золотой меткой.\nПосмотри на экспонат, чтобы увидеть подсказку.\nНаведи указатель и нажми спуск для осмотра.",
                new Vector3(0f, -0.02f, -0.071f), 0.052f, MuseumGeometry.Muted, TextAnchor.UpperCenter);
            art.Text(sign, "A / J  Открыть журнал", new Vector3(0f, -0.39f, -0.072f), 0.055f,
                MuseumGeometry.Brass, TextAnchor.MiddleCenter, true);
            Marker(sign, "Открыть журнал", tour.OpenJournal, center: Vector3.zero, size: new Vector3(2.28f, 1.06f, 0.16f));

            var end = art.Group(root, "Ceramics heading", new Vector3(0f, 2.69f, 7.85f));
            art.Text(end, "ПОВСЕДНЕВНЫЕ ПРЕДМЕТЫ", Vector3.zero, 0.18f,
                MuseumGeometry.Ink, TextAnchor.MiddleCenter, true);
            art.Text(end, "Чайная церемония и благовония", Vector3.down * 0.34f, 0.10f,
                MuseumGeometry.Ink, TextAnchor.MiddleCenter);
        }

        private Transform Box(string name, Vector3 position, Vector3 size, Color color, bool solid = false)
            => art.Box(root, name, position, size, color, solid);

        private void Print(int index, Vector3 position, float facing)
        {
            var item = MuseumCatalog.Exhibits[index];
            var mount = art.Group(root, item.Title, position);
            mount.localRotation = Quaternion.Euler(0f, facing, 0f);
            art.Frame(mount, item.Image);
            Plaque(mount, item, new Vector3(0f, -0.90f, -0.057f));
            Marker(mount, item.Title, () => tour.OpenExhibit(index), index, new Vector3(0f, -0.11f, -0.12f),
                new Vector3(1.88f, 2.00f, 0.19f));
        }

        private void Object(int index, Vector3 position)
        {
            var item = MuseumCatalog.Exhibits[index];
            var mount = art.Group(root, item.Title, position);
            art.Box(mount, "Stone pedestal", new Vector3(0f, 0.53f, 0f), new Vector3(1.20f, 1.06f, 1.13f), plinth, true);
            art.Box(mount, "Pedestal base", new Vector3(0f, 0.06f, 0f), new Vector3(1.32f, 0.12f, 1.25f), darkWood);
            art.Box(mount, "Dark display surface", new Vector3(0f, 1.067f, 0f), new Vector3(1.24f, 0.055f, 1.16f), MuseumGeometry.Ink);
            art.Replica(mount, item.Display, new Vector3(0f, 1.09f, 0f), 0.72f);
            Plaque(mount, item, new Vector3(0f, 0.78f, -0.579f));
            Marker(mount, item.Title, () => tour.OpenExhibit(index), index, new Vector3(0f, 1.11f, -0.27f),
                new Vector3(1.37f, 1.14f, 0.82f));
        }

        private void Plaque(Transform parent, MuseumCatalog.Exhibit item, Vector3 position)
        {
            art.Box(parent, "Label", position, new Vector3(1.30f, 0.218f, 0.027f), MuseumGeometry.Ink);
            if (item.CollectionSlot >= 0)
                art.Box(parent, "Collection marker", position + new Vector3(-0.60f, 0f, -0.017f),
                    new Vector3(0.035f, 0.17f, 0.013f), MuseumGeometry.Brass, unlit: true);
            art.Text(parent, item.Title, position + new Vector3(-0.53f, 0.077f, -0.021f), 0.061f,
                MuseumGeometry.Ivory, bold: true);
            art.Text(parent, item.Credit, position + new Vector3(-0.53f, -0.026f, -0.023f), 0.038f, MuseumGeometry.Muted);
        }

        private void Pad(string title, Vector3 position, float yaw)
        {
            var pad = art.Group(root, "Teleport · " + title, position);
            var disc = art.Primitive(PrimitiveType.Cylinder, pad, "Teleport marker", new Vector3(0f, 0.022f, 0f),
                new Vector3(0.97f, 0.018f, 0.97f), art.ColorMaterial(MuseumGeometry.Teal, true));
            disc.GetComponent<Collider>().enabled = false;
            var inlay = art.Primitive(PrimitiveType.Cylinder, pad, "Brass inlay", new Vector3(0f, 0.043f, 0f),
                new Vector3(0.69f, 0.006f, 0.69f), art.ColorMaterial(MuseumGeometry.Brass, true));
            inlay.GetComponent<Collider>().enabled = false;
            art.Text(pad, title, new Vector3(0f, 0.054f, 0f), 0.080f, MuseumGeometry.Ink,
                TextAnchor.MiddleCenter, true).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Marker(pad, "Перейти · " + title, () => tour.Teleport(position, yaw),
                center: Vector3.up * 0.11f, size: new Vector3(1.03f, 0.21f, 1.03f));
        }

        internal MuseumMarker Marker(Transform node, string hint, Action action, int exhibit = -1,
            Vector3 center = default, Vector3 size = default)
        {
            art.HitBox(node, center, size);
            var marker = node.gameObject.AddComponent<MuseumMarker>();
            marker.Hint = hint;
            marker.Activate = action;
            marker.ExhibitIndex = exhibit;
            return marker;
        }
    }
}
