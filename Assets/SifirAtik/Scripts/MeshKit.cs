using System;
using System.Collections.Generic;
using UnityEngine;

namespace SifirAtik
{
    /// <summary>Basit şekilleri renklerine göre tek mesh'te birleştirir; az draw call ile bina, eşya ve karakter üretir.</summary>
    public class MeshKit
    {
        class Part { public Color color; public float smooth; public List<int> tris = new(); }
        readonly List<Vector3> v = new(), n = new();
        readonly Dictionary<string, Part> parts = new();
        public Matrix4x4 M = Matrix4x4.identity;
        public bool Empty => v.Count == 0;

        List<int> Tris(Color c, float s)
        {
            string k = ColorUtility.ToHtmlStringRGB(c) + s.ToString("0.0");
            if (!parts.TryGetValue(k, out var p)) parts[k] = p = new Part { color = c, smooth = s };
            return p.tris;
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, Color col, float s = .1f)
        {
            var nn = Vector3.Cross(b - a, c - a);
            if (nn.sqrMagnitude < 1e-10f) nn = Vector3.Cross(c - a, d - a);
            if (Vector3.Dot(nn, outward) < 0) { (b, d) = (d, b); nn = -nn; }
            nn = M.MultiplyVector(nn).normalized;
            int i = v.Count;
            v.Add(M.MultiplyPoint3x4(a)); v.Add(M.MultiplyPoint3x4(b)); v.Add(M.MultiplyPoint3x4(c)); v.Add(M.MultiplyPoint3x4(d));
            for (int k = 0; k < 4; k++) n.Add(nn);
            var t = Tris(col, s);
            t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
        }

        public void Box(Vector3 c, Vector3 size, Color col, float s = .1f, Quaternion? rot = null)
        {
            var r = rot ?? Quaternion.identity; var h = size * .5f;
            Vector3 X = r * Vector3.right * h.x, Y = r * Vector3.up * h.y, Z = r * Vector3.forward * h.z;
            void F(Vector3 o, Vector3 u, Vector3 w) => Quad(c + o - u - w, c + o - u + w, c + o + u + w, c + o + u - w, o, col, s);
            F(X, Y, Z); F(-X, Y, Z); F(Y, X, Z); F(-Y, X, Z); F(Z, X, Y); F(-Z, X, Y);
        }
        public void Box(float x, float y, float z, float sx, float sy, float sz, Color col, float s = .1f, Quaternion? rot = null) => Box(new Vector3(x, y, z), new Vector3(sx, sy, sz), col, s, rot);

        /// <summary>Tabanı c noktasında, rot'un Y ekseni boyunca uzanan silindir / koni.</summary>
        public void Cyl(Vector3 c, float r0, float r1, float h, Color col, float s = .1f, int seg = 12, Quaternion? rot = null)
        {
            var q = rot ?? Quaternion.identity; Vector3 up = q * Vector3.up * h;
            Vector3 D(int i) { float a = i * Mathf.PI * 2 / seg; return q * new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); }
            for (int i = 0; i < seg; i++)
            {
                Vector3 d0 = D(i), d1 = D(i + 1);
                Quad(c + d0 * r0, c + up + d0 * r1, c + up + d1 * r1, c + d1 * r0, d0 + d1, col, s);
                if (r1 > .001f) Quad(c + up, c + up + d0 * r1, c + up + d1 * r1, c + up, up, col, s);
                if (r0 > .001f) Quad(c, c + d0 * r0, c + d1 * r0, c, -up, col, s);
            }
        }

        public void Ball(Vector3 c, Vector3 r, Color col, float s = .1f, int lon = 12, int lat = 8)
        {
            var t = Tris(col, s); int b = v.Count;
            for (int j = 0; j <= lat; j++)
                for (int i = 0; i <= lon; i++)
                {
                    float th = j * Mathf.PI / lat, ph = i * Mathf.PI * 2 / lon;
                    var d = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                    v.Add(M.MultiplyPoint3x4(c + Vector3.Scale(d, r)));
                    n.Add(M.MultiplyVector(new Vector3(d.x / r.x, d.y / r.y, d.z / r.z)).normalized);
                }
            for (int j = 0; j < lat; j++)
                for (int i = 0; i < lon; i++)
                {
                    int a = b + j * (lon + 1) + i, e = a + lon + 1;
                    t.Add(a); t.Add(a + 1); t.Add(e); t.Add(a + 1); t.Add(e + 1); t.Add(e);
                }
        }

        public Mesh ToMesh(string name, Func<Color, float, Material> mat, out Material[] mats)
        {
            var m = new Mesh { name = name };
            if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v); m.SetNormals(n); m.subMeshCount = parts.Count;
            mats = new Material[parts.Count]; int i = 0;
            foreach (var p in parts.Values) { m.SetTriangles(p.tris, i); mats[i++] = mat(p.color, p.smooth); }
            m.RecalculateBounds();
            return m;
        }
    }
}
