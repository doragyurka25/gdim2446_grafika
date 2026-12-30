using Silk.NET.Maths;

namespace GrafikaSzemi
{
    internal class Segment
    {
        public int Index;
        public bool Ice;

        public float CenterZ => -(Index + 0.5f) * GameModel.SegmentLength;
    }

    internal class GameModel
    {
        public const float SegmentLength = 30;
        public const float HalfWidth = 8;

        private readonly Random random = new();

        public Vector3D<float> Penguin { get; private set; }
        public List<Segment> Segments { get; } = new();

        public GameModel()
        {
            UpdateSegments();
        }

        private float Between(float min, float max) => min + (float)random.NextDouble() * (max - min);

        private Segment CreateSegment(int index)
        {
            // minden harmadik szegmens jeg, az elso szegmens egy nagyobb kezdo ter
            var segment = new Segment { Index = index, Ice = index % 3 == 2 };
            float start = -index * SegmentLength;

            return segment;
        }

        private void UpdateSegments()
        {
            int current = (int)(-Penguin.Z / SegmentLength);
            Segments.RemoveAll(s => s.Index < current - 1);
            for (int i = Math.Max(0, current - 1); i <= current + 4; ++i)
                if (!Segments.Any(s => s.Index == i))
                    Segments.Add(CreateSegment(i));
        }
    }
}
