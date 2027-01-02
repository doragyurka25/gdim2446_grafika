using Silk.NET.Maths;

namespace GrafikaSzemi
{
    internal class Swimmer
    {
        public Vector3D<float> Position;
        public float Direction;
        public float Phase;
        public float Heading;
    }

    internal record Obstacle(Vector3D<float> Position, bool IceCube, float Yaw);

    internal record Tree(Vector3D<float> Position, float Scale, float Yaw);
    internal class Segment
    {
        public int Index;
        public bool Ice;
        public List<Tree> Trees = new();
        public List<Obstacle> Obstacles = new();
        public List<Swimmer> Fish = new();
        public List<Vector3D<float>> Cracks = new();
        public List<Vector3D<float>> Collectibles = new();
        public float CenterZ => -(Index + 0.5f) * GameModel.SegmentLength;
    }

    internal class GameModel
    {
        public const float SegmentLength = 30;
        public const float HalfWidth = 8;
        public const int MaxHealth = 3;
        public const float HoleRadius = 1.3f;
        private readonly Random random = new();
        private float sidewaysSpeed;
         public const int WinScore = 15;

        private float sealCooldown = 1; 

        public Vector3D<float> Penguin { get; private set; }
        public float PenguinYaw { get; private set; }
        public float Speed { get; private set; } = 7;
        public int Health { get; private set; } = MaxHealth;
        public int Score { get; private set; }        
        public float Invulnerable { get; private set; }
        public double Time { get; private set; }
        public bool Paused { get; set; }
         public Swimmer Seal { get; private set; }
        public List<Segment> Segments { get; } = new();
        public string Result { get; private set; }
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

            foreach (int side in new[] { -1, 1 })
                for (int i = 0; i < 12; ++i)
                    segment.Trees.Add(new(new(side * ((i % 2 == 0 ? 11 : 15) + Between(0, 3)), 0, start - i * 2.5f - Between(0, 2)),
                        Between(0.8f, 1.5f), Between(0, 6.28f)));
            if (segment.Ice)
            {
                for (int i = 0; i < 2; ++i)
                    segment.Cracks.Add(new(Between(-6, 6), 0.02f, start - 9 - i * 12));
                for (int i = 0; i < 14; ++i)
                    segment.Fish.Add(new Swimmer
                    {
                        Position = new(Between(-HalfWidth, HalfWidth), -1.2f, start - Between(2, SegmentLength - 2)),
                        Direction = i % 2 == 0 ? 1 : -1,
                        Phase = Between(0, 6)
                    });
            }
            else if(index > 0)
            {
                for (int i = 0; i < 4; ++i)
                {
                    segment.Obstacles.Add(new(new(Between(-7, 7), 0, start - 4 - i * 7), random.Next(2) == 0, Between(0, 6.28f)));
                    if (i == 2)
                        segment.Collectibles.Add(new(Between(-6, 6), 0.6f, start - 7.5f - i * 7));
                }
            }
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
            if (Paused || Result != null)
                return;

            Time += deltaTime;
            Invulnerable = Math.Max(0, Invulnerable - deltaTime);
            var current = Segments.First(s => s.Index == (int)(-Penguin.Z / SegmentLength));

            // a jegen csuszik, a szarazon koveti a kontrollokat
            float grip = current.Ice ? 1.5f : 8;
            sidewaysSpeed += (steer * 7 - sidewaysSpeed) * Math.Min(1, grip * deltaTime);
            Speed = Math.Clamp(Speed + throttle * 5 * deltaTime, 4, 13);
            PenguinYaw = -sidewaysSpeed * 0.06f;

            float x = Math.Clamp(Penguin.X + sidewaysSpeed * deltaTime, -HalfWidth, HalfWidth);
            Penguin = new(x, 0, Penguin.Z - Speed * deltaTime);
            UpdateSegments();

            UpdateSeal(deltaTime);
            UpdateFish(deltaTime);
            CheckCollisions();
        }

        private void UpdateSeal(float deltaTime)
        {
            if (Seal != null)
            {
                Seal.Position.X += 6 * deltaTime;
                if (Seal.Position.X > 16)
                {
                    Seal = null;
                    sealCooldown = 2;
                }
                return;
            }

            sealCooldown -= deltaTime;
            var ice = Segments.FirstOrDefault(s => s.Ice && Math.Abs(s.CenterZ - Penguin.Z) < 35);
            if (sealCooldown <= 0 && ice != null)
                Seal = new Swimmer { Position = new(-16, -1.4f, ice.CenterZ + Between(-6, 6)) };
        }

        private void UpdateFish(float deltaTime)
        {
            foreach (var segment in Segments)
            {
             foreach (var fish in segment.Fish)
                {
                    var velocity = new Vector3D<float>(fish.Direction * 2, 0, (float)Math.Sin(Time * 2 + fish.Phase));

                    // a halak szetusznak a fokatol
                    if (Seal != null && Vector3D.Distance(fish.Position, Seal.Position) < 6)
                        velocity = Vector3D.Normalize(fish.Position - Seal.Position) * 8;

                    velocity.Y = 0;
                    fish.Position += velocity * deltaTime;
                    fish.Position.X = Math.Clamp(fish.Position.X, -HalfWidth - 1, HalfWidth + 1);
                    fish.Position.Z = Math.Clamp(fish.Position.Z, segment.CenterZ - 14, segment.CenterZ + 14);
                    if (Math.Abs(fish.Position.X) >= HalfWidth)
                        fish.Direction = -Math.Sign(fish.Position.X);
                    fish.Heading = (float)Math.Atan2(-velocity.Z, velocity.X);
                }
            }
        }
        private bool Touches(Vector3D<float> item, float rangeX, float rangeZ)
        {
            return Math.Abs(item.X - Penguin.X) < rangeX && Math.Abs(item.Z - Penguin.Z) < rangeZ;
        }

        private void CheckCollisions()
        {
            foreach (var segment in Segments)
            {
                if (segment.Cracks.Any(c => (c.X - Penguin.X) * (c.X - Penguin.X) + (c.Z - Penguin.Z) * (c.Z - Penguin.Z)
                    < HoleRadius * HoleRadius))
                Result = "Beleestel egy lekbe!";
                Score += segment.Collectibles.RemoveAll(c => Touches(c, 1f, 1.1f));

                if (Invulnerable <= 0 && segment.Obstacles.RemoveAll(o => Touches(o.Position, 1.4f, 1.4f)) > 0)
                {
                    --Health;
                    Invulnerable = 1.5f;
                    Speed = 4;
                }
            }

            if (Health <= 0)
                Result = "Elfogyott az eleted!";
            else if (Result == null && Score >= WinScore)
                Result = "Nyertel!";
        }
    }
}
