using System.Collections.Generic;
using UnityEngine;

namespace SifirAtik
{
    /// <summary>Bölge grafı üzerinde yürüyen her şeyin ortak tabanı.</summary>
    public class Agent : MonoBehaviour
    {
        public int zone; public float speed = 4;
        protected readonly List<PathPoint> path = new(); int idx;
        protected Art.Rig rig; protected Seat seat; Renderer[] rends; bool shown = true; float phase, faceYaw = float.NaN;
        public bool Arrived => idx >= path.Count; public static bool Duck;
        /// <summary>Kalan yol; rota katmanı çizer.</summary>
        public int PathLeft => path.Count - idx; public PathPoint PathAt(int i) => path[idx + i];
        protected static SchoolMap Map => Game.I.map;

        protected void Place(int z, Vector3 p) { zone = z; transform.position = p; path.Clear(); idx = 0; seat = null; }

        public void Go(int z, Vector3 p, float yaw = float.NaN)
        {
            // Sıradan kalkarken önce koridor tarafına çık; sıraya henüz varmadıysa bulunduğu yerden devam et
            int rem = path.Count - idx; path.Clear(); idx = 0; faceYaw = yaw; var from = transform.position; int fz = zone;
            if (seat != null && rem <= 2)
            {
                if (rem < 2) path.Add(new PathPoint { p = seat.via2, zone = zone });
                path.Add(new PathPoint { p = seat.via1, zone = zone }); from = seat.via1;
            }
            seat = null;
            Map.BuildPath(from, fz, p, z, path);
        }
        public void GoSeat(int z, Seat s)
        {
            if (seat == s) return;
            Go(z, s.via1, s.yaw);
            path.Add(new PathPoint { p = s.via2, zone = z }); path.Add(new PathPoint { p = s.pos, zone = z });
            seat = s;
        }

        protected virtual void Update()
        {
            if (Duck) { Crouch(); return; } if (ducked) { ducked = false; rig.root.localRotation = Quaternion.identity; }
            float left = speed * Time.deltaTime; var pos = transform.position; Vector3 dir = Vector3.zero;
            while (left > 0 && idx < path.Count)
            {
                var t = path[idx]; zone = t.zone; var d = t.p - pos; float m = d.magnitude;
                if (m > .001f) dir = d;
                if (m <= left) { pos = t.p; left -= m; idx++; } else { pos += d / m * left; left = 0; }
            }
            transform.position = pos; dir.y = 0;
            float turn = Time.deltaTime * 10;
            if (dir.sqrMagnitude > 1e-6f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), turn);
            else if (!float.IsNaN(faceYaw)) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0, faceYaw, 0), turn);

            bool vis = Map.Visible(zone);
            if (vis != shown || rends == null) { shown = vis; rends ??= GetComponentsInChildren<Renderer>(true); foreach (var r in rends) if (r) r.enabled = vis; }
            if (vis && rig != null)
            {
                bool walk = !Arrived; phase += Time.deltaTime * speed * 2.6f;
                float a = walk ? Mathf.Sin(phase) * 32 : 0;
                bool sit = !walk && seat != null && seat.pos.y - Map.zones[zone].Y > .01f;
                rig.legL.localRotation = Quaternion.Euler(sit ? -85 : a, 0, 0); rig.legR.localRotation = Quaternion.Euler(sit ? -85 : -a, 0, 0);
                float work = Working ? Mathf.Sin(Time.time * 9) * 25 - 55 : 0;
                rig.armL.localRotation = Quaternion.Euler(sit ? -40 : -a + work, 0, 0); rig.armR.localRotation = Quaternion.Euler(sit ? -40 : a - work + (Working ? -110 : 0), 0, 0);
                rig.root.localPosition = new Vector3(0, walk ? Mathf.Abs(Mathf.Cos(phase)) * .05f : 0, 0);
            }
        }
        /// <summary>Çök, kapan, tutun: diz çöker, kollarıyla başını korur.</summary>
        void Crouch()
        {
            if (rig == null) return; ducked = true; rig.root.localPosition = new Vector3(0, -.3f, -.1f); rig.root.localRotation = Quaternion.Euler(48, 0, 0); rig.legL.localRotation = rig.legR.localRotation = Quaternion.Euler(-128, 0, 0); rig.armL.localRotation = rig.armR.localRotation = Quaternion.Euler(-150, 0, 0);
        }
        bool ducked;
        protected virtual bool Working => false;
        protected void RefreshRenderers() => rends = null;
    }
}
