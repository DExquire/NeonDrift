using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonDrift.Rendering
{
    /// <summary>
    /// Accumulates simple primitives (quads, boxes, frustums, billboards) into one mesh.
    /// Used to bake whole city layers into a handful of draw calls and to model cars and props.
    /// </summary>
    public class MeshBuilder
    {
        readonly List<Vector3> _verts = new List<Vector3>();
        readonly List<Vector3> _normals = new List<Vector3>();
        readonly List<Vector2> _uvs = new List<Vector2>();
        readonly List<Color> _colors = new List<Color>();
        readonly List<int> _tris = new List<int>();
        Matrix4x4 _matrix = Matrix4x4.identity;

        public int VertexCount { get { return _verts.Count; } }

        /// <summary>Subsequent primitives are transformed by this local-to-mesh transform.</summary>
        public void SetTransform(Vector3 position, Quaternion rotation, Vector3 scale)
        {
            _matrix = Matrix4x4.TRS(position, rotation, scale);
        }

        public void ResetTransform()
        {
            _matrix = Matrix4x4.identity;
        }

        int Vert(Vector3 p, Vector3 n, Vector2 uv, Color c)
        {
            _verts.Add(_matrix.MultiplyPoint3x4(p));
            _normals.Add(_matrix.MultiplyVector(n).normalized);
            _uvs.Add(uv);
            _colors.Add(c);
            return _verts.Count - 1;
        }

        /// <summary>Quad given clockwise (as seen from the front): bottom-left, top-left, top-right, bottom-right.</summary>
        public void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Color color, Vector4 uvRect)
        {
            int i0 = Vert(a, normal, new Vector2(uvRect.x, uvRect.y), color);
            int i1 = Vert(b, normal, new Vector2(uvRect.x, uvRect.w), color);
            int i2 = Vert(c, normal, new Vector2(uvRect.z, uvRect.w), color);
            int i3 = Vert(d, normal, new Vector2(uvRect.z, uvRect.y), color);
            _tris.Add(i0); _tris.Add(i1); _tris.Add(i2);
            _tris.Add(i0); _tris.Add(i2); _tris.Add(i3);
        }

        /// <summary>Rectangle centred at <paramref name="center"/> facing <paramref name="normal"/>.</summary>
        public void AddFace(Vector3 center, Vector3 normal, Vector3 up, float halfWidth, float halfHeight, Color color, Vector4 uvRect)
        {
            Vector3 right = Vector3.Cross(normal, up) * halfWidth;
            Vector3 u = up * halfHeight;
            AddQuad(center - right - u, center - right + u, center + right + u, center + right - u, normal, color, uvRect);
        }

        public void AddFace(Vector3 center, Vector3 normal, Vector3 up, float halfWidth, float halfHeight, Color color)
        {
            AddFace(center, normal, up, halfWidth, halfHeight, color, new Vector4(0f, 0f, 1f, 1f));
        }

        /// <summary>Axis-aligned box. uvScale &gt; 0 maps side UVs in world units (for window textures).</summary>
        public void AddBox(Vector3 center, Vector3 size, Color color, float uvScale = 0f, bool bottom = false)
        {
            Vector3 h = size * 0.5f;
            Vector4 sideX = new Vector4(0f, 0f, 1f, 1f), sideZ = sideX, top = sideX;
            if (uvScale > 0f)
            {
                sideX = new Vector4(0f, 0f, size.z / uvScale, size.y / uvScale);
                sideZ = new Vector4(0f, 0f, size.x / uvScale, size.y / uvScale);
                Vector2 w = TexGen.FacadeWallUV;
                top = new Vector4(w.x, w.y, w.x, w.y);
            }
            AddFace(center + new Vector3(h.x, 0f, 0f), Vector3.right, Vector3.up, h.z, h.y, color, sideX);
            AddFace(center - new Vector3(h.x, 0f, 0f), Vector3.left, Vector3.up, h.z, h.y, color, sideX);
            AddFace(center + new Vector3(0f, 0f, h.z), Vector3.forward, Vector3.up, h.x, h.y, color, sideZ);
            AddFace(center - new Vector3(0f, 0f, h.z), Vector3.back, Vector3.up, h.x, h.y, color, sideZ);
            AddFace(center + new Vector3(0f, h.y, 0f), Vector3.up, Vector3.forward, h.x, h.z, color, top);
            if (bottom) AddFace(center - new Vector3(0f, h.y, 0f), Vector3.down, Vector3.back, h.x, h.z, color, top);
        }

        /// <summary>Box with a narrower top (car cabins, tapered bodies).</summary>
        public void AddTaperedBox(Vector3 center, Vector3 size, float topScaleX, float topScaleZ, float topOffsetZ, Color color)
        {
            Vector3 h = size * 0.5f;
            float tx = h.x * topScaleX, tz = h.z * topScaleZ;
            Vector3 b0 = center + new Vector3(-h.x, -h.y, -h.z), b1 = center + new Vector3(h.x, -h.y, -h.z);
            Vector3 b2 = center + new Vector3(h.x, -h.y, h.z), b3 = center + new Vector3(-h.x, -h.y, h.z);
            Vector3 t0 = center + new Vector3(-tx, h.y, -tz + topOffsetZ), t1 = center + new Vector3(tx, h.y, -tz + topOffsetZ);
            Vector3 t2 = center + new Vector3(tx, h.y, tz + topOffsetZ), t3 = center + new Vector3(-tx, h.y, tz + topOffsetZ);
            Vector4 uv = new Vector4(0f, 0f, 1f, 1f);
            AddQuad(b0, t0, t1, b1, FaceNormal(b0, t0, b1), color, uv);  // back
            AddQuad(b2, t2, t3, b3, FaceNormal(b2, t2, b3), color, uv);  // front
            AddQuad(b3, t3, t0, b0, FaceNormal(b3, t3, b0), color, uv);  // left
            AddQuad(b1, t1, t2, b2, FaceNormal(b1, t1, b2), color, uv);  // right
            AddQuad(t0, t3, t2, t1, Vector3.up, color, uv);              // top
        }

        static Vector3 FaceNormal(Vector3 a, Vector3 b, Vector3 d)
        {
            return Vector3.Cross(b - a, d - a).normalized;
        }

        /// <summary>Cylinder / cone frustum standing on <paramref name="baseCenter"/> along +Y.</summary>
        public void AddFrustum(Vector3 baseCenter, float radiusBottom, float radiusTop, float height, int segments, Color color, bool capTop = true)
        {
            float slope = (radiusBottom - radiusTop) / Mathf.Max(height, 0.001f);
            for (int s = 0; s < segments; s++)
            {
                float a0 = s * Mathf.PI * 2f / segments, a1 = (s + 1) * Mathf.PI * 2f / segments;
                Vector3 d0 = new Vector3(Mathf.Sin(a0), 0f, Mathf.Cos(a0)), d1 = new Vector3(Mathf.Sin(a1), 0f, Mathf.Cos(a1));
                Vector3 n = ((d0 + d1).normalized + Vector3.up * slope).normalized;
                Vector3 top = baseCenter + Vector3.up * height;
                AddQuad(baseCenter + d1 * radiusBottom, top + d1 * radiusTop, top + d0 * radiusTop, baseCenter + d0 * radiusBottom, n, color, new Vector4(0f, 0f, 1f, 1f));
                if (capTop && radiusTop > 0.001f)
                {
                    int c = Vert(top, Vector3.up, new Vector2(0.5f, 0.5f), color);
                    int i0 = Vert(top + d0 * radiusTop, Vector3.up, new Vector2(0.5f, 0.5f), color);
                    int i1 = Vert(top + d1 * radiusTop, Vector3.up, new Vector2(0.5f, 0.5f), color);
                    _tris.Add(c); _tris.Add(i0); _tris.Add(i1);
                }
            }
        }

        /// <summary>Wheel: cylinder lying along the X axis.</summary>
        public void AddWheel(Vector3 center, float radius, float width, int segments, Color tire, Color hub)
        {
            float hw = width * 0.5f;
            for (int s = 0; s < segments; s++)
            {
                float a0 = s * Mathf.PI * 2f / segments, a1 = (s + 1) * Mathf.PI * 2f / segments;
                Vector3 d0 = new Vector3(0f, Mathf.Cos(a0), Mathf.Sin(a0)), d1 = new Vector3(0f, Mathf.Cos(a1), Mathf.Sin(a1));
                Vector3 n = (d0 + d1).normalized;
                Vector3 l = Vector3.left * hw, r = Vector3.right * hw;
                AddQuad(center + l + d0 * radius, center + l + d1 * radius, center + r + d1 * radius, center + r + d0 * radius, n, tire, new Vector4(0f, 0f, 1f, 1f));
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 sn = Vector3.right * side;
                    int c = Vert(center + sn * hw, sn, Vector2.zero, hub);
                    int i0 = Vert(center + sn * hw + d0 * radius * 0.92f, sn, Vector2.zero, hub);
                    int i1 = Vert(center + sn * hw + d1 * radius * 0.92f, sn, Vector2.zero, hub);
                    if (side > 0) { _tris.Add(c); _tris.Add(i0); _tris.Add(i1); }
                    else { _tris.Add(c); _tris.Add(i1); _tris.Add(i0); }
                }
            }
        }

        /// <summary>Diamond (two pyramids) used for collectible tokens.</summary>
        public void AddOctahedron(Vector3 center, float radius, float halfHeight, Color color)
        {
            Vector3 top = center + Vector3.up * halfHeight, bottom = center - Vector3.up * halfHeight;
            for (int s = 0; s < 4; s++)
            {
                float a0 = s * Mathf.PI * 0.5f, a1 = (s + 1) * Mathf.PI * 0.5f;
                Vector3 p0 = center + new Vector3(Mathf.Sin(a0), 0f, Mathf.Cos(a0)) * radius;
                Vector3 p1 = center + new Vector3(Mathf.Sin(a1), 0f, Mathf.Cos(a1)) * radius;
                Tri(p1, top, p0, color);
                Tri(p0, bottom, p1, color);
            }
        }

        public void Tri(Vector3 a, Vector3 b, Vector3 c, Color color)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            int i0 = Vert(a, n, Vector2.zero, color), i1 = Vert(b, n, new Vector2(0.5f, 1f), color), i2 = Vert(c, n, Vector2.right, color);
            _tris.Add(i0); _tris.Add(i1); _tris.Add(i2);
        }

        /// <summary>Flat quad lying on the ground (normal up) with a yaw rotation.</summary>
        public void AddGroundQuad(Vector3 center, float width, float length, float yawDegrees, Color color, Vector4 uvRect)
        {
            Quaternion q = Quaternion.Euler(0f, yawDegrees, 0f);
            AddFace(center, Vector3.up, q * Vector3.forward, width * 0.5f, length * 0.5f, color, uvRect);
        }

        /// <summary>Camera-facing quad baked with a fixed view rotation (the game camera never rotates).</summary>
        public void AddBillboard(Vector3 center, Quaternion viewRotation, float width, float height, Color color, Vector4 uvRect)
        {
            Vector3 n = viewRotation * Vector3.back;
            Vector3 up = viewRotation * Vector3.up;
            AddFace(center, n, up, width * 0.5f, height * 0.5f, color, uvRect);
        }

        public Mesh ToMesh(string name)
        {
            Mesh mesh = new Mesh { name = name };
            if (_verts.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(_verts);
            mesh.SetNormals(_normals);
            mesh.SetUVs(0, _uvs);
            mesh.SetColors(_colors);
            mesh.SetTriangles(_tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        public void Clear()
        {
            _verts.Clear(); _normals.Clear(); _uvs.Clear(); _colors.Clear(); _tris.Clear();
            ResetTransform();
        }
    }
}
