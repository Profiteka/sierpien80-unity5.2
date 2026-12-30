// Budowanie siatek w kodzie: bryły z zaokrąglonymi krawędziami, bryły obrotowe, powłoki rozpięte
// na przekrojach. Każdy wierzchołek dostaje barwę, współrzędne tekstury w metrach, styczną
// (dla mapy normalnych) i numer warstwy tekstury proceduralnej.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Sierpien80
{
    public sealed class Mb
    {
        public readonly List<Vector3> V = new List<Vector3>(8192);
        public readonly List<Vector3> N = new List<Vector3>(8192);
        public readonly List<Vector4> T = new List<Vector4>(8192);
        public readonly List<Color> C = new List<Color>(8192);
        public readonly List<Vector2> U = new List<Vector2>(8192);
        public readonly List<Vector2> U2 = new List<Vector2>(8192);
        public readonly List<Vector4> U3 = new List<Vector4>();
        public readonly List<int> I = new List<int>(16384);

        public Matrix4x4 M = Matrix4x4.identity;
        public Color Col = Color.white;
        public float Ao = 1f;
        public float Layer;
        public float Emit;
        public Vector4 Limb;
        public bool Figure;
        readonly Stack<Matrix4x4> stack = new Stack<Matrix4x4>();

        public static Color Hex(int rgb)
        {
            var c = new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
            return c.linear;
        }

        /// <summary>Ustawia warstwę tekstury i barwę (sRGB zapisane szesnastkowo).</summary>
        public Mb Mat(int layer, int rgb, float emit = 0f)
        {
            Layer = layer;
            Col = Hex(rgb);
            Emit = emit;
            return this;
        }

        public Mb Mat(int layer, Color linear, float emit = 0f)
        {
            Layer = layer;
            Col = linear;
            Emit = emit;
            return this;
        }

        public void Push(Matrix4x4 local)
        {
            stack.Push(M);
            M = M * local;
        }

        public void Push(Vector3 pos, Quaternion rot)
        {
            Push(Matrix4x4.TRS(pos, rot, Vector3.one));
        }

        public void Push(Vector3 pos, float yawDeg = 0f)
        {
            Push(Matrix4x4.TRS(pos, Quaternion.Euler(0f, yawDeg, 0f), Vector3.one));
        }

        public void Pop()
        {
            M = stack.Pop();
        }

        int Add(Vector3 p, Vector3 n, Vector3 t, float u, float v, float ao)
        {
            V.Add(M.MultiplyPoint3x4(p));
            N.Add(M.MultiplyVector(n).normalized);
            Vector3 tt = M.MultiplyVector(t).normalized;
            T.Add(new Vector4(tt.x, tt.y, tt.z, 1f));
            C.Add(new Color(Col.r, Col.g, Col.b, Ao * ao));
            float s = 1f / Tex.TileSize[(int)Layer];
            U.Add(new Vector2(u * s, v * s));
            U2.Add(new Vector2(Layer, Emit));
            if (Figure)
            {
                U3.Add(Limb);
            }
            return V.Count - 1;
        }

        void Tri(int a, int b, int c)
        {
            I.Add(a);
            I.Add(b);
            I.Add(c);
        }

        void QuadIdx(int a, int b, int c, int d, bool flip)
        {
            if (flip)
            {
                Tri(a, c, b);
                Tri(a, d, c);
            }
            else
            {
                Tri(a, b, c);
                Tri(a, c, d);
            }
        }

        static Vector3 Axis(int i)
        {
            return i == 0 ? Vector3.right : (i == 1 ? Vector3.up : Vector3.forward);
        }

        /// <summary>Prostopadłościan; bevel &gt; 0 zaokrągla krawędzie i naroża.</summary>
        public void Box(Vector3 c, Vector3 size, float bevel = 0f)
        {
            Vector3 h = size * 0.5f;
            float b = Mathf.Min(bevel, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.98f);
            int steps = b > 0.0001f ? 4 : 2;
            for (int f = 0; f < 6; f++)
            {
                int an = f / 2;
                float sg = (f % 2 == 0) ? 1f : -1f;
                int au = (an + 1) % 3;
                int av = (an + 2) % 3;
                int start = V.Count;
                float hu = h[au];
                float hv = h[av];
                for (int iu = 0; iu < steps; iu++)
                {
                    for (int iv = 0; iv < steps; iv++)
                    {
                        float tu = steps == 2 ? (iu == 0 ? -hu : hu) : (iu == 0 ? -hu : (iu == 1 ? -hu + b : (iu == 2 ? hu - b : hu)));
                        float tv = steps == 2 ? (iv == 0 ? -hv : hv) : (iv == 0 ? -hv : (iv == 1 ? -hv + b : (iv == 2 ? hv - b : hv)));
                        Vector3 p = Vector3.zero;
                        p[an] = sg * h[an];
                        p[au] = tu;
                        p[av] = tv;
                        Vector3 n;
                        Vector3 pos;
                        if (steps == 2)
                        {
                            n = Axis(an) * sg;
                            pos = p;
                        }
                        else
                        {
                            Vector3 q = new Vector3(
                                Mathf.Clamp(p.x, -(h.x - b), h.x - b),
                                Mathf.Clamp(p.y, -(h.y - b), h.y - b),
                                Mathf.Clamp(p.z, -(h.z - b), h.z - b));
                            n = (p - q).normalized;
                            pos = q + n * b;
                        }
                        // Lekkie przyciemnienie przy dolnej krawędzi udaje brud i okluzję przy podłożu.
                        Add(c + pos, n, Axis(au), tu + c[au], tv + c[av], 1f);
                    }
                }
                for (int iu = 0; iu < steps - 1; iu++)
                {
                    for (int iv = 0; iv < steps - 1; iv++)
                    {
                        int a = start + iu * steps + iv;
                        int bb = start + (iu + 1) * steps + iv;
                        int cc = start + (iu + 1) * steps + iv + 1;
                        int d = start + iu * steps + iv + 1;
                        QuadIdx(a, bb, cc, d, sg < 0f);
                    }
                }
            }
        }

        /// <summary>Prostopadłościan podany narożnikami (min i max).</summary>
        public void BoxMM(Vector3 min, Vector3 max, float bevel = 0f)
        {
            Box((min + max) * 0.5f, new Vector3(Mathf.Abs(max.x - min.x), Mathf.Abs(max.y - min.y), Mathf.Abs(max.z - min.z)), bevel);
        }

        /// <summary>Czworokąt a-b-c-d (b w kierunku u, d w kierunku v), podzielony na siatkę.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int su = 1, int sv = 1, bool flip = false)
        {
            Vector3 n = Vector3.Cross(b - a, d - a).normalized;
            if (flip)
            {
                n = -n;
            }
            Vector3 tu = (b - a).normalized;
            float lu = (b - a).magnitude;
            float lv = (d - a).magnitude;
            int start = V.Count;
            for (int i = 0; i <= su; i++)
            {
                float fu = (float)i / su;
                for (int j = 0; j <= sv; j++)
                {
                    float fv = (float)j / sv;
                    Vector3 p = Vector3.Lerp(Vector3.Lerp(a, b, fu), Vector3.Lerp(d, c, fu), fv);
                    Add(p, n, tu, fu * lu, fv * lv, 1f);
                }
            }
            for (int i = 0; i < su; i++)
            {
                for (int j = 0; j < sv; j++)
                {
                    int a0 = start + i * (sv + 1) + j;
                    int b0 = start + (i + 1) * (sv + 1) + j;
                    QuadIdx(a0, b0, b0 + 1, a0 + 1, flip);
                }
            }
        }

        static void Basis(Vector3 dir, out Vector3 x, out Vector3 y)
        {
            Vector3 up = Mathf.Abs(dir.y) > 0.95f ? Vector3.right : Vector3.up;
            x = Vector3.Cross(up, dir).normalized;
            y = Vector3.Cross(dir, x);
        }

        /// <summary>Bryła obrotowa wokół odcinka a→b. Profil: odległość wzdłuż osi i promień.</summary>
        public void Revolve(Vector3 a, Vector3 dir, float[] dist, float[] rad, int segs, bool smooth = true, bool capStart = false, bool capEnd = false)
        {
            dir = dir.normalized;
            Vector3 x;
            Vector3 y;
            Basis(dir, out x, out y);
            int n = dist.Length;
            float vAcc = 0f;
            int ringCount = smooth ? n : (n - 1) * 2;
            int start = V.Count;
            for (int r = 0; r < ringCount; r++)
            {
                int k = smooth ? r : (r / 2 + (r % 2));
                int k0;
                int k1;
                if (smooth)
                {
                    k0 = Mathf.Max(k - 1, 0);
                    k1 = Mathf.Min(k + 1, n - 1);
                }
                else
                {
                    k0 = r / 2;
                    k1 = r / 2 + 1;
                }
                float dd = dist[k1] - dist[k0];
                float dr = rad[k1] - rad[k0];
                float len = Mathf.Sqrt(dd * dd + dr * dr);
                float nr = len > 1e-6f ? dd / len : 1f;
                float na = len > 1e-6f ? -dr / len : 0f;
                if (smooth && k > 0)
                {
                    float sd = dist[k] - dist[k - 1];
                    float sr = rad[k] - rad[k - 1];
                    vAcc += Mathf.Sqrt(sd * sd + sr * sr);
                }
                float vCoord = smooth ? vAcc : dist[k];
                float radius = rad[k];
                float uScale = Mathf.Max(radius, 0.02f);
                for (int s = 0; s <= segs; s++)
                {
                    float th = (float)s / segs * Mathf.PI * 2f;
                    float cs = Mathf.Cos(th);
                    float sn = Mathf.Sin(th);
                    Vector3 rr = x * cs + y * sn;
                    Vector3 tt = -x * sn + y * cs;
                    Add(a + dir * dist[k] + rr * radius, rr * nr + dir * na, tt, th * uScale, vCoord, 1f);
                }
            }
            int stride = segs + 1;
            if (smooth)
            {
                for (int r = 0; r < n - 1; r++)
                {
                    for (int s = 0; s < segs; s++)
                    {
                        int a0 = start + r * stride + s;
                        QuadIdx(a0, a0 + 1, a0 + stride + 1, a0 + stride, false);
                    }
                }
            }
            else
            {
                for (int r = 0; r < n - 1; r++)
                {
                    for (int s = 0; s < segs; s++)
                    {
                        int a0 = start + (r * 2) * stride + s;
                        QuadIdx(a0, a0 + 1, a0 + stride + 1, a0 + stride, false);
                    }
                }
            }
            if (capStart && rad[0] > 1e-5f)
            {
                Cap(a + dir * dist[0], -dir, x, y, rad[0], segs, true);
            }
            if (capEnd && rad[n - 1] > 1e-5f)
            {
                Cap(a + dir * dist[n - 1], dir, x, y, rad[n - 1], segs, false);
            }
        }

        void Cap(Vector3 c, Vector3 n, Vector3 x, Vector3 y, float r, int segs, bool flip)
        {
            int centre = Add(c, n, x, 0f, 0f, 1f);
            int start = V.Count;
            for (int s = 0; s <= segs; s++)
            {
                float th = (float)s / segs * Mathf.PI * 2f;
                Vector3 rr = x * Mathf.Cos(th) + y * Mathf.Sin(th);
                Add(c + rr * r, n, x, Mathf.Cos(th) * r, Mathf.Sin(th) * r, 1f);
            }
            for (int s = 0; s < segs; s++)
            {
                if (flip)
                {
                    Tri(centre, start + s + 1, start + s);
                }
                else
                {
                    Tri(centre, start + s, start + s + 1);
                }
            }
        }

        /// <summary>Walec albo stożek ścięty od a do b.</summary>
        public void Cyl(Vector3 a, Vector3 b, float ra, float rb, int segs = 12, bool caps = true)
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            if (len < 1e-6f)
            {
                return;
            }
            Revolve(a, d, new[] { 0f, len }, new[] { ra, rb }, segs, true, caps, caps);
        }

        public void Cyl(Vector3 a, Vector3 b, float r, int segs = 12, bool caps = true)
        {
            Cyl(a, b, r, r, segs, caps);
        }

        /// <summary>Kapsuła: walec z półkulami na końcach (kończyny, pręty, poręcze).</summary>
        public void Capsule(Vector3 a, Vector3 b, float ra, float rb, int segs = 10, int capSteps = 3)
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            if (len < 1e-6f)
            {
                Sphere(a, Vector3.one * ra, segs, capSteps * 2);
                return;
            }
            var dist = new List<float>();
            var rad = new List<float>();
            for (int i = 0; i <= capSteps; i++)
            {
                float t = (float)i / capSteps * Mathf.PI * 0.5f;
                dist.Add(-Mathf.Cos(t) * ra);
                rad.Add(Mathf.Sin(t) * ra);
            }
            for (int i = 0; i <= capSteps; i++)
            {
                float t = (float)i / capSteps * Mathf.PI * 0.5f;
                dist.Add(len + Mathf.Sin(t) * rb);
                rad.Add(Mathf.Cos(t) * rb);
            }
            Revolve(a, d, dist.ToArray(), rad.ToArray(), segs, true, false, false);
        }

        /// <summary>Elipsoida albo jej wycinek między szerokościami latMin i latMax (−1 dół, 1 góra).</summary>
        public void Sphere(Vector3 c, Vector3 radii, int segs = 14, int rings = 8, float latMin = -1f, float latMax = 1f)
        {
            int start = V.Count;
            for (int j = 0; j <= rings; j++)
            {
                float lat = Mathf.Lerp(latMin, latMax, (float)j / rings) * Mathf.PI * 0.5f;
                float cl = Mathf.Cos(lat);
                float sl = Mathf.Sin(lat);
                for (int i = 0; i <= segs; i++)
                {
                    float th = (float)i / segs * Mathf.PI * 2f;
                    Vector3 unit = new Vector3(cl * Mathf.Cos(th), sl, cl * Mathf.Sin(th));
                    Vector3 p = Vector3.Scale(unit, radii);
                    Vector3 n = new Vector3(unit.x / Mathf.Max(radii.x, 1e-5f), unit.y / Mathf.Max(radii.y, 1e-5f), unit.z / Mathf.Max(radii.z, 1e-5f)).normalized;
                    Vector3 t = new Vector3(-Mathf.Sin(th), 0f, Mathf.Cos(th));
                    float ao = 0.82f + 0.18f * Mathf.Clamp01(sl * 0.5f + 0.5f);
                    Add(c + p, n, t, th * radii.x, lat * radii.y, ao);
                }
            }
            int stride = segs + 1;
            for (int j = 0; j < rings; j++)
            {
                for (int i = 0; i < segs; i++)
                {
                    int a0 = start + j * stride + i;
                    QuadIdx(a0, a0 + stride, a0 + stride + 1, a0 + 1, false);
                }
            }
        }

        /// <summary>
        /// Powłoka rozpięta na kolejnych przekrojach (każdy to zamknięta pętla o tej samej liczbie punktów).
        /// Normalne wygładzone. Punkty pętli idą od osi X w stronę osi Z, przekroje rosną wzdłuż osi powłoki.
        /// </summary>
        public void Loft(List<Vector3[]> rings, bool capStart = false, bool capEnd = false, bool flip = false, float[] aoPerRing = null)
        {
            int rc = rings.Count;
            int n = rings[0].Length;
            int start = V.Count;
            float vAcc = 0f;
            for (int j = 0; j < rc; j++)
            {
                Vector3[] ring = rings[j];
                Vector3[] prev = rings[Mathf.Max(j - 1, 0)];
                Vector3[] next = rings[Mathf.Min(j + 1, rc - 1)];
                if (j > 0)
                {
                    vAcc += (ring[0] - prev[0]).magnitude;
                }
                float uAcc = 0f;
                for (int k = 0; k <= n; k++)
                {
                    int kk = k % n;
                    int kp = (kk + n - 1) % n;
                    int kn = (kk + 1) % n;
                    Vector3 around = ring[kn] - ring[kp];
                    Vector3 along = next[kk] - prev[kk];
                    Vector3 nn = Vector3.Cross(along, around);
                    if (nn.sqrMagnitude < 1e-12f)
                    {
                        nn = ring[kk] - Centroid(ring);
                    }
                    nn = nn.normalized;
                    if (flip)
                    {
                        nn = -nn;
                    }
                    if (k > 0)
                    {
                        uAcc += (ring[kk] - ring[(kk + n - 1) % n]).magnitude;
                    }
                    Add(ring[kk], nn, around.sqrMagnitude > 1e-12f ? around.normalized : Vector3.right, uAcc, vAcc, aoPerRing != null ? aoPerRing[j] : 1f);
                }
            }
            int stride = n + 1;
            for (int j = 0; j < rc - 1; j++)
            {
                for (int k = 0; k < n; k++)
                {
                    int a0 = start + j * stride + k;
                    QuadIdx(a0, a0 + stride, a0 + stride + 1, a0 + 1, flip);
                }
            }
            if (capStart)
            {
                Fan(rings[0], flip);
            }
            if (capEnd)
            {
                Fan(rings[rc - 1], !flip);
            }
        }

        static Vector3 Centroid(Vector3[] ring)
        {
            Vector3 c = Vector3.zero;
            for (int i = 0; i < ring.Length; i++)
            {
                c += ring[i];
            }
            return c / ring.Length;
        }

        /// <summary>Płaskie zamknięcie pętli wachlarzem trójkątów.</summary>
        public void Fan(Vector3[] ring, bool flip)
        {
            Vector3 c = Centroid(ring);
            Vector3 n = Vector3.zero;
            for (int i = 0; i < ring.Length; i++)
            {
                n += Vector3.Cross(ring[i] - c, ring[(i + 1) % ring.Length] - c);
            }
            n = n.normalized;
            if (flip)
            {
                n = -n;
            }
            Vector3 tu = (ring[0] - c).normalized;
            Vector3 tv = Vector3.Cross(n, tu);
            int centre = Add(c, n, tu, 0f, 0f, 1f);
            int start = V.Count;
            for (int i = 0; i <= ring.Length; i++)
            {
                Vector3 p = ring[i % ring.Length];
                Add(p, n, tu, Vector3.Dot(p - c, tu), Vector3.Dot(p - c, tv), 1f);
            }
            for (int i = 0; i < ring.Length; i++)
            {
                if (flip)
                {
                    Tri(centre, start + i + 1, start + i);
                }
                else
                {
                    Tri(centre, start + i, start + i + 1);
                }
            }
        }

        /// <summary>Pętla eliptyczna w płaszczyźnie XZ na wysokości y (do powłok: tułów, kadłub, kończyny).</summary>
        public static Vector3[] Ellipse(Vector3 c, float rx, float rz, int n, float squareness = 0f)
        {
            var ring = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float th = (float)i / n * Mathf.PI * 2f;
                float cs = Mathf.Cos(th);
                float sn = Mathf.Sin(th);
                if (squareness > 0f)
                {
                    float e = 1f - squareness * 0.6f;
                    cs = Mathf.Sign(cs) * Mathf.Pow(Mathf.Abs(cs), e);
                    sn = Mathf.Sign(sn) * Mathf.Pow(Mathf.Abs(sn), e);
                }
                ring[i] = c + new Vector3(cs * rx, 0f, sn * rz);
            }
            return ring;
        }

        /// <summary>Rura wzdłuż łamanej (liny, kable, poręcze).</summary>
        public void Tube(IList<Vector3> path, float r, int segs = 6)
        {
            for (int i = 0; i < path.Count - 1; i++)
            {
                Cyl(path[i], path[i + 1], r, r, segs, false);
            }
        }

        /// <summary>Dokłada zawartość innej siatki po przekształceniu macierzą.</summary>
        public void Append(Mb o, Matrix4x4 m)
        {
            int start = V.Count;
            Matrix4x4 mm = M * m;
            for (int i = 0; i < o.V.Count; i++)
            {
                V.Add(mm.MultiplyPoint3x4(o.V[i]));
                N.Add(mm.MultiplyVector(o.N[i]).normalized);
                Vector3 t = mm.MultiplyVector(new Vector3(o.T[i].x, o.T[i].y, o.T[i].z)).normalized;
                T.Add(new Vector4(t.x, t.y, t.z, o.T[i].w));
                C.Add(o.C[i]);
                U.Add(o.U[i]);
                U2.Add(o.U2[i]);
                if (Figure && o.U3.Count > i)
                {
                    U3.Add(o.U3[i]);
                }
            }
            for (int i = 0; i < o.I.Count; i++)
            {
                I.Add(start + o.I[i]);
            }
        }

        /// <summary>Przyciemnia wierzchołki nisko nad podłożem: brud i okluzja przy ziemi.</summary>
        public void GroundAo(int fromVertex, float y0, float height, float strength)
        {
            for (int i = fromVertex; i < V.Count; i++)
            {
                float f = Mathf.Clamp01((V[i].y - y0) / height);
                Color c = C[i];
                c.a *= Mathf.Lerp(1f - strength, 1f, f);
                C[i] = c;
            }
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh();
            mesh.name = name;
            if (V.Count > 65000)
            {
                mesh.indexFormat = IndexFormat.UInt32;
            }
            mesh.SetVertices(V);
            mesh.SetNormals(N);
            mesh.SetTangents(T);
            mesh.SetColors(C);
            mesh.SetUVs(0, U);
            mesh.SetUVs(1, U2);
            if (Figure)
            {
                mesh.SetUVs(2, U3);
            }
            mesh.SetTriangles(I, 0, true);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Tworzy obiekt z siatką i materiałem.</summary>
        public GameObject ToObject(string name, Material material, Transform parent, bool shadows = true)
        {
            var go = new GameObject(name);
            if (parent != null)
            {
                go.transform.SetParent(parent, false);
            }
            go.AddComponent<MeshFilter>().sharedMesh = ToMesh(name);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = true;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return go;
        }

        /// <summary>
        /// Dzieli siatkę na części według kratki w poziomie. Każda część jest osobnym obiektem,
        /// więc kamera i mapa cieni pomijają te, których nie widać.
        /// </summary>
        public GameObject ToChunks(string name, Material material, Transform parent, bool shadows, float cell)
        {
            var holder = new GameObject(name);
            if (parent != null)
            {
                holder.transform.SetParent(parent, false);
            }
            var groups = new Dictionary<long, List<int>>();
            for (int t = 0; t + 2 < I.Count; t += 3)
            {
                Vector3 c = (V[I[t]] + V[I[t + 1]] + V[I[t + 2]]) / 3f;
                long key = (long)Mathf.FloorToInt(c.x / cell) * 1000003L + Mathf.FloorToInt(c.z / cell);
                List<int> list;
                if (!groups.TryGetValue(key, out list))
                {
                    list = new List<int>();
                    groups[key] = list;
                }
                list.Add(t);
            }
            var stamp = new int[V.Count];
            var remap = new int[V.Count];
            int pass = 0;
            // Jedna robocza siatka dla wszystkich części: bez nowych dużych list przy każdej z nich.
            var part = new Mb();
            part.Figure = Figure;
            foreach (var pair in groups)
            {
                pass++;
                part.Clear();
                List<int> tris = pair.Value;
                for (int k = 0; k < tris.Count; k++)
                {
                    int t = tris[k];
                    for (int e = 0; e < 3; e++)
                    {
                        int vi = I[t + e];
                        if (stamp[vi] != pass)
                        {
                            stamp[vi] = pass;
                            remap[vi] = part.V.Count;
                            part.V.Add(V[vi]);
                            part.N.Add(N[vi]);
                            part.T.Add(T[vi]);
                            part.C.Add(C[vi]);
                            part.U.Add(U[vi]);
                            part.U2.Add(U2[vi]);
                            if (Figure)
                            {
                                part.U3.Add(U3[vi]);
                            }
                        }
                        part.I.Add(remap[vi]);
                    }
                }
                part.ToObject(name, material, holder.transform, shadows);
            }
            return holder;
        }

        public void Clear()
        {
            V.Clear();
            N.Clear();
            T.Clear();
            C.Clear();
            U.Clear();
            U2.Clear();
            U3.Clear();
            I.Clear();
            M = Matrix4x4.identity;
            stack.Clear();
        }
    }
}
