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
        private float sidewaysSpeed;

        public Vector3D<float> Penguin { get; private set; }
        public float PenguinYaw { get; private set; }
        public float Speed { get; private set; } = 7;
        public double Time { get; private set; }
        public bool Paused { get; set; }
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

                                     //bal/jobb      fekez, gyorsul
       internal void AdvanceTime(float deltaTime, int steer, int throttle)
        {
            if (Paused)
                return;

            Time += deltaTime;

            var current = Segments.First(s => s.Index == (int)(-Penguin.Z / SegmentLength));

            // a jegen csuszik, a szarazon koveti a kontrollokat
            float grip = current.Ice ? 1.5f : 8;
            sidewaysSpeed += (steer * 7 - sidewaysSpeed) * Math.Min(1, grip * deltaTime);
            Speed = Math.Clamp(Speed + throttle * 5 * deltaTime, 4, 13);
            PenguinYaw = -sidewaysSpeed * 0.06f;

            float x = Math.Clamp(Penguin.X + sidewaysSpeed * deltaTime, -HalfWidth, HalfWidth);
            Penguin = new(x, 0, Penguin.Z - Speed * deltaTime);
            UpdateSegments();
        }
    }
}
