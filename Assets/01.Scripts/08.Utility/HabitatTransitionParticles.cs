using UnityEngine;
using UnityEngine.UI;

namespace _01.Scripts._08.Utility
{
    internal sealed class HabitatTransitionParticles : RawImage
    {
        private const float ReferenceWidth = 360f;
        private const float ReferenceHeight = 640f;
        private const int AtlasColumns = 8;

        private enum Shape
        {
            Grass,
            Seed,
            Bubble,
            Drop,
            Streak,
            Leaf,
            Snowflake,
            Speck,
        }

        private readonly Vector4[] _seeds = new Vector4[150];
        private readonly Vector4[] _grassTufts = new Vector4[95];
        private Habitat _habitat;
        private Color32 _tint;
        private float _elapsed;
        private float _progress;
        private bool _opening;

        protected override void Awake()
        {
            base.Awake();
            var random = new System.Random(51);
            for (int i = 0; i < _seeds.Length; i++)
            {
                _seeds[i] = new Vector4(Next(random), Next(random), Next(random), Next(random));
            }

            random = new System.Random(25);
            for (int i = 0; i < _grassTufts.Length; i++)
            {
                _grassTufts[i] = new Vector4(Next(random), Next(random), Next(random), Next(random));
            }
        }

        internal void Begin(Habitat habitat, Color32 tint)
        {
            _habitat = habitat;
            _tint = tint;
        }

        internal void SetFrame(float elapsed, float progress, bool opening)
        {
            _elapsed = elapsed;
            _progress = progress;
            _opening = opening;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (texture == null)
            {
                return;
            }

            float weight = Ease(-.01f, .11f, _elapsed);
            if (_opening)
            {
                weight *= 1f - Ease(.34f, 1f, _progress);
            }

            float front = -.34f + _progress * 1.68f;
            float edgeWeight = Ease(0f, .21f, _progress) * (1f - Ease(.82f, 1f, _progress));
            if (edgeWeight > 0f)
            {
                if (_habitat == Habitat.Meadow)
                {
                    AddGrassEdge(mesh, front, edgeWeight);
                }
                else if (_habitat == Habitat.Forest)
                {
                    AddCanopyEdge(mesh, front, edgeWeight);
                }
            }

            int count = _habitat switch
            {
                Habitat.Meadow => 48,
                Habitat.Ocean => 54,
                Habitat.Desert => 150,
                Habitat.Forest => 42,
                _ => 94,
            };

            for (int i = 0; i < count; i++)
            {
                Vector4 seed = _seeds[i];
                float depth = Mathf.Lerp(.25f, 1f, seed.z);
                float phase = seed.w * 2f * Mathf.PI;
                float y = Mathf.Lerp(.025f, .975f, seed.x);
                y += .038f * Mathf.Sin(phase + _elapsed * (3f + depth));
                y -= _elapsed * (_habitat == Habitat.Ocean ? .045f : .025f);
                y = Mathf.Repeat(y + .08f, 1.16f) - .08f;
                float x = Mathf.Repeat(seed.y * 1.19f + _elapsed * (.21f + .20f * depth), 1.22f) - .10f;
                if (i % 3 == 0 && _progress < 1f)
                {
                    x = -.32f + _progress * 1.66f + .27f * (y - .5f) + (seed.y - .37f) * .33f;
                }

                if ((_opening && x < front - .10f) || (_progress >= .85f && Mathf.Abs(x - .5f) < .23f && Mathf.Abs(y - .51f) < .085f))
                {
                    continue;
                }

                float strength = weight * depth * (.79f + .21f * Mathf.Cos(phase + _elapsed * 5f));
                Vector2 point = new Vector2(x * ReferenceWidth, y * ReferenceHeight);
                AddParticle(mesh, i, point, depth, phase, strength);
            }
        }

        private void AddParticle(VertexHelper mesh, int index, Vector2 point, float depth, float phase, float strength)
        {
            Color32 tint = _tint;
            tint.a = (byte)Mathf.RoundToInt(222f * strength);
            switch (_habitat)
            {
                case Habitat.Meadow:
                    if (index % 3 == 0)
                    {
                        Color32 grass = index % 2 == 0 ? new Color32(216, 235, 136, tint.a) : new Color32(164, 202, 83, tint.a);
                        Stamp(mesh, Shape.Grass, point, new Vector2(10f + 20f * depth, 4f + 4f * depth),
                            -.26f + .36f * Mathf.Sin(phase + _elapsed * 5f), grass);
                    }
                    else if (index % 3 == 1)
                    {
                        Stamp(mesh, Shape.Seed, point, Vector2.one * (7f + 10f * depth), -.66f + .57f * Mathf.Sin(phase + _elapsed * 4f), tint);
                    }
                    else
                    {
                        Stamp(mesh, Shape.Speck, point, Vector2.one * 3f, 0f, tint);
                    }
                    break;
                case Habitat.Ocean:
                    if (index % 4 == 0)
                    {
                        Stamp(mesh, Shape.Bubble, point, Vector2.one * (3f + 11f * depth), 0f, tint);
                    }
                    else
                    {
                        Stamp(mesh, Shape.Drop, point, new Vector2(3f + 16f * depth, 2f + 6f * depth), -.43f + .26f * Mathf.Sin(phase), tint);
                    }
                    break;
                case Habitat.Desert:
                    Stamp(mesh, Shape.Streak, point, new Vector2(2f + depth * (index % 9 == 0 ? 16f : 4f), 2f), -.14f, tint);
                    break;
                case Habitat.Forest:
                    if (index % 3 == 0)
                    {
                        var leaf = new Color32((byte)(156 + depth * 42), (byte)(190 + depth * 23), 76, tint.a);
                        Stamp(mesh, Shape.Leaf, point, new Vector2(9f + 20f * depth, 4f + 8f * depth), phase + _elapsed * 3f, leaf);
                    }
                    else
                    {
                        Stamp(mesh, Shape.Speck, point, Vector2.one * (2f + 3f * depth), 0f, tint);
                    }
                    break;
                case Habitat.Polar:
                    if (index % 8 == 0)
                    {
                        Stamp(mesh, Shape.Snowflake, point, Vector2.one * (7f + 16f * depth), phase + _elapsed * .8f, tint);
                    }
                    else
                    {
                        Stamp(mesh, Shape.Streak, point, new Vector2(2f + depth * (index % 3 == 0 ? 14f : 4f), 2f), -.25f, tint);
                    }
                    break;
            }
        }

        private void AddGrassEdge(VertexHelper mesh, float front, float weight)
        {
            float direction = _opening ? -1f : 1f;
            for (int tuft = 0; tuft < 19; tuft++)
            {
                float y = (tuft + Mathf.Lerp(.12f, .92f, _grassTufts[tuft * 5].w)) / 19f;
                float edge = front + .26f * (y - .48f) + .028f * Mathf.Sin(17f * y - _elapsed * 6f) + .016f * Mathf.Sin(51f * y);
                for (int strand = 0; strand < 3 + tuft % 3; strand++)
                {
                    Vector4 seed = _grassTufts[tuft * 5 + strand];
                    float x = edge * ReferenceWidth - direction * Mathf.Lerp(10f, 26f, seed.x);
                    var start = new Vector2(x, y * ReferenceHeight + strand * Mathf.Lerp(1f, 4f, seed.w));
                    var end = start + new Vector2(direction * Mathf.Lerp(14f, 41f, seed.y), -Mathf.Lerp(5f, 27f, seed.z));
                    byte opacity = (byte)Mathf.RoundToInt(207f * weight);
                    Color32 color = strand % 3 == 0 ? new Color32(219, 237, 144, opacity) : new Color32(158, 202, 94, opacity);
                    Stroke(mesh, Shape.Grass, start, end, Mathf.Lerp(3.4f, 10f, seed.w), color);
                }
            }
        }

        private void AddCanopyEdge(VertexHelper mesh, float front, float weight)
        {
            float direction = _opening ? -1f : 1f;
            byte opacity = (byte)Mathf.RoundToInt(221f * weight);
            for (int branch = 0; branch < 9; branch++)
            {
                float y = .035f + branch * .111f;
                float edge = front + .20f * (y - .5f) + .064f * Mathf.Cos(24f * y + 1.25f * Mathf.Cos(15f * y));
                edge += .031f * Mathf.Cos(59f * y - 1.8f * _elapsed);
                float root = edge * ReferenceWidth - direction * (34 + branch % 2 * 12);
                float swing = branch % 2 == 0 ? 1f : -1f;
                float origin = y * ReferenceHeight;
                var branchColor = new Color32(38, 92, 51, opacity);
                var start = new Vector2(root, origin + 20f * swing);
                var middle = new Vector2(root + direction * 27f, origin + 3f * swing);
                var end = new Vector2(root + direction * 49f, origin - 17f * swing);
                Stroke(mesh, Shape.Streak, start, middle, 3f, branchColor);
                Stroke(mesh, Shape.Streak, middle, end, 3f, branchColor);
                for (int i = 0; i < 5; i++)
                {
                    var point = new Vector2(root + direction * (11f + i * 8.9f), origin + (14f - i * 6.4f) * swing);
                    float angle = (i % 2 == 0 ? .56f : -.69f) * swing;
                    float length = 2f * (12 - i + branch % 3);
                    var color = new Color32((byte)(84 + i * 12), (byte)(137 + i * 11), (byte)(63 + i * 4), opacity);
                    Stamp(mesh, Shape.Leaf, point, new Vector2(length, length * .46f), angle, color);
                }
            }
        }

        private void Stroke(VertexHelper mesh, Shape shape, Vector2 start, Vector2 end, float width, Color32 color)
        {
            Vector2 tangent = end - start;
            Stamp(mesh, shape, (start + end) * .5f, new Vector2(tangent.magnitude, width), Mathf.Atan2(tangent.y, tangent.x), color);
        }

        private void Stamp(VertexHelper mesh, Shape shape, Vector2 center, Vector2 size, float angle, Color32 color)
        {
            Rect rect = rectTransform.rect;
            float scale = Mathf.Min(rect.width / ReferenceWidth, rect.height / ReferenceHeight);
            float radiansX = Mathf.Cos(angle);
            float radiansY = Mathf.Sin(angle);
            Vector2 side = new Vector2(radiansX, -radiansY) * (.5f * size.x * scale);
            Vector2 rise = new Vector2(radiansY, radiansX) * (.5f * size.y * scale);
            center = new Vector2(rect.xMin + rect.width * center.x / ReferenceWidth, rect.yMax - rect.height * center.y / ReferenceHeight);
            float left = ((int)shape + .015625f) / AtlasColumns;
            float right = ((int)shape + .984375f) / AtlasColumns;
            int start = mesh.currentVertCount;
            mesh.AddVert(center - side - rise, color, new Vector2(left, .015625f));
            mesh.AddVert(center - side + rise, color, new Vector2(left, .984375f));
            mesh.AddVert(center + side + rise, color, new Vector2(right, .984375f));
            mesh.AddVert(center + side - rise, color, new Vector2(right, .015625f));
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start + 2, start + 3, start);
        }

        private static float Next(System.Random random)
        {
            return (float)random.NextDouble();
        }

        private static float Ease(float start, float end, float value)
        {
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, value));
        }
    }
}
