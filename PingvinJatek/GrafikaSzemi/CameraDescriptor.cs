using Silk.NET.Maths;

namespace GrafikaSzemi
{
    internal class CameraDescriptor
    {
        const double AngleChangeStepSize = Math.PI / 180 * 5;

        public bool TopView { get; set; } = false;
        public double Distance { get; private set; } = 8;

        public double Pitch { get; private set; } = 5 * AngleChangeStepSize; // 25 fok

        public Vector3D<float> Target { get; private set; }

        public Vector3D<float> Position => Target + GetPoint(TopView ? Distance * 2 : Distance, CurrentPitch);

        public Vector3D<float> UpVector => Vector3D.Normalize(GetPoint(1, CurrentPitch + Math.PI / 2));

        private double CurrentPitch => TopView ? Math.PI / 2 : Pitch;

        public void Follow(Vector3D<float> player)
        {
            Target = new Vector3D<float>(player.X, 0, player.Z - (TopView ? 7 : 3));
        }

        public void ChangePitch(int direction)
        {
            Pitch = Math.Clamp(Pitch + direction * AngleChangeStepSize, 2 * AngleChangeStepSize, 12 * AngleChangeStepSize);
        }

        public void ChangeDistance(double factor)
        {
            Distance = Math.Clamp(Distance * factor, 4, 20);
        }

        private static Vector3D<float> GetPoint(double distance, double pitch)
        {
            return new Vector3D<float>(0, (float)(distance * Math.Sin(pitch)), (float)(distance * Math.Cos(pitch)));
        }
    }
}
