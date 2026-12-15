using UnityEngine;
namespace PickaxeFall
{
    // One animation clock for both the painted marker and hit detection.
    public static class SealTrial
    {
        public const float Duration = 12f;
        public static float Period(int index) => index == 0 ? 2.4f : index == 1 ? 2f : 1.8f;
        public static float Width(int index) => index == 0 ? 54 : index == 1 ? 43.2f : 32;
        public static void SetTarget(SpawnerState s)
        {
            var random = new System.Random(s.layoutSeed ^ (s.hits * 1327));
            s.direction = random.Next(2)==0 ? -1 : 1;
            s.target = Mathf.Repeat(s.angle + s.direction*random.Next(115,285),360);
        }
        public static void Move(SpawnerState s,float dt)
        {
            s.angle = Mathf.Repeat(s.angle+360*dt*s.direction*s.speed/Period(s.hits),360);
        }
        public static bool Inside(SpawnerState s) =>
            Mathf.Abs(Mathf.DeltaAngle(s.angle,s.target)) <= Width(s.hits)*s.width*.5f;
        public static SpawnerState Practice() {
            var s=new SpawnerState{seals=true,practice=true,started=true,remaining=Duration};
            SetTarget(s);
            return s;
        }
    }
}
