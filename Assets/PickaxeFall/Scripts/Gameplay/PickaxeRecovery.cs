using UnityEngine;

namespace PickaxeFall
{
    // One watchdog per tool. Sleeping bodies may not receive collision callbacks.
    sealed class PickaxeRecovery
    {
        readonly ContactPoint2D[] contacts = new ContactPoint2D[12];
        readonly RaycastHit2D[] results = new RaycastHit2D[24];
        float elapsed;
        Vector2 anchor;
        int attempts, hits;
        bool touched, tracking;

        public bool WatchingLanding => attempts>0;
        public void Reset() { elapsed = 0; attempts = 0; tracking = false; }
        public void Tick(FallingPickaxe tool, float dt)
        {
            var body = tool.Body;
            // Small, repetitive bounces in a flooded shaft must not reset the timer.
            if (!tracking || tool.AbilityActive || hits != tool.TotalStrikes ||
                Mathf.Abs(body.position.y - anchor.y) > 1.5f || Mathf.Abs(body.position.x - anchor.x) > 1.25f)
            {
                tracking = true;
                touched = false;
                attempts = 0;
                hits = tool.TotalStrikes;
                anchor = body.position;
                elapsed = 0;
                return;
            }
            elapsed += dt;
            if(elapsed<1.6f)return;
            int count=body.GetContacts(contacts);
            touched |= count>0;
            if(elapsed<2f || !touched || body.linearVelocity.y>1.5f)return;
            elapsed=0;
            touched=false;
            int side=attempts%2==0?1:-1;
            if(++attempts>3)
            {
                float rise=1.15f;
                int n=body.Cast(Vector2.up,results,rise);
                for(int i=0;i<n;i++)
                    if(results[i].normal.y<-.01f)
                        rise=Mathf.Min(rise,results[i].distance-.02f);
                if(rise>.1f)body.position+=Vector2.up*rise;
                attempts=0;
            }
            body.WakeUp();
            body.linearVelocity=new Vector2(side*(1.1f+.55f*attempts),5.5f+attempts*1.25f);
            body.angularVelocity=side*(200+attempts*60);
        }
    }

    static class BounceSteering
    {
        public static Vector2 Apply(Vector2 v, Vector2 normal, int side, float degrees)
        {
            if (side == 0 || v.y <= 0) return v;
            float angle = Mathf.Atan2(v.x,v.y) * Mathf.Rad2Deg;
            float next = Mathf.MoveTowards(angle,side*76, degrees);
            Vector2 result = ImpactGate.Rotate(Vector2.up * v.magnitude, -next);
            return Vector2.Dot(result,normal) > 0 ? result : v;
        }
    }
}
