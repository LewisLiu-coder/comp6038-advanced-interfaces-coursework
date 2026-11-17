using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
public class GeometricRecognizer : MonoBehaviour
{
    public enum RecognizedType
    {
        Unknown,
        // Basic Primitives
        Box,
        Sphere,
        Cylinder,
        PlaneOrRug,
        // Furniture Archetypes
        Chair,
        Table,
        CoffeeTable,
        Sofa,
        Bed,
        CabinetOrShelf
    }

    [Header("Classification Output")]
    public RecognizedType detectedType = RecognizedType.Unknown;
    public Vector3 obbDimensions; // X = Width (shorter horizontal), Y = Height, Z = Length (longer horizontal)
    public float fillRatio;
    public float primaryHorizontalPlaneHeight;

    [Header("Settings")]
    [Tooltip("Height of the floor plane in world space.")]
    public float floorY = 0f;
    [Tooltip("Vertical resolution for slicing horizontal surfaces (meters).")]
    public float sliceResolution = 0.05f;

    private Quaternion _obbRotation = Quaternion.identity;
    private Vector3 _obbCenter;
    private List<float> _detectedPlaneHeights = new List<float>();

    [ContextMenu("Analyze Geometry")]
    public RecognizedType AnalyzeGeometry()
    {
        MeshFilter mf = GetComponent<MeshFilter>();
        if (mf == null || mf.sharedMesh == null) return RecognizedType.Unknown;

        Mesh mesh = mf.sharedMesh;
        Vector3[] localVerts = mesh.vertices;
        int[] tris = mesh.triangles;

        if (localVerts.Length == 0 || tris.Length == 0) return RecognizedType.Unknown;

        // 1. Transform vertices to World Space
        Vector3[] worldVerts = new Vector3[localVerts.Length];
        for (int i = 0; i < localVerts.Length; i++)
        {
            worldVerts[i] = transform.TransformPoint(localVerts[i]);
        }

        // 2. Compute 2D PCA on XZ plane for rotation-invariant Oriented Bounding Box (OBB)
        ComputeHorizontalOBB(worldVerts, out _obbCenter, out obbDimensions, out _obbRotation);

        // Normalize so Width <= Length in horizontal plane
        float width = Mathf.Min(obbDimensions.x, obbDimensions.z);
        float length = Mathf.Max(obbDimensions.x, obbDimensions.z);
        float height = obbDimensions.y;
        float minElevation = (_obbCenter.y - height * 0.5f) - floorY;

        // 3. Surface Normal & Elevation Slice Analysis
        float totalArea = 0f;
        float upArea = 0f;
        float verticalArea = 0f;
        float signedVolume = 0f;

        int sliceCount = Mathf.Max(1, Mathf.CeilToInt(height / sliceResolution));
        float[] upAreaSlices = new float[sliceCount];
        float bottomY = _obbCenter.y - height * 0.5f;

        for (int i = 0; i < tris.Length; i += 3)
        {
            Vector3 v0 = worldVerts[tris[i]];
            Vector3 v1 = worldVerts[tris[i + 1]];
            Vector3 v2 = worldVerts[tris[i + 2]];

            Vector3 cross = Vector3.Cross(v1 - v0, v2 - v0);
            float area = cross.magnitude * 0.5f;
            if (area < 1e-6f) continue;

            Vector3 normal = cross.normalized;
            totalArea += area;

            // Signed volume relative to OBB center (for closed primitive ratios)
            signedVolume += Vector3.Dot(v0 - _obbCenter, Vector3.Cross(v1 - _obbCenter, v2 - _obbCenter)) / 6f;

            float upDot = Vector3.Dot(normal, Vector3.up);
            if (upDot > 0.85f)
            {
                upArea += area;
                float avgY = (v0.y + v1.y + v2.y) / 3f;
                int sliceIdx = Mathf.Clamp(Mathf.FloorToInt((avgY - bottomY) / sliceResolution), 0, sliceCount - 1);
                upAreaSlices[sliceIdx] += area;
            }
            else if (Mathf.Abs(upDot) < 0.25f)
            {
                verticalArea += area;
            }
        }

        float obbVolume = Mathf.Max(1e-5f, width * height * length);
        fillRatio = Mathf.Abs(signedVolume) / obbVolume;
        float footprintArea = width * length;

        // 4. Find Dominant Horizontal Planes (e.g., seat, tabletop, shelves)
        _detectedPlaneHeights.Clear();
        float maxSliceArea = 0f;
        primaryHorizontalPlaneHeight = 0f;

        for (int s = 0; s < sliceCount; s++)
        {
            float sliceWorldY = bottomY + (s + 0.5f) * sliceResolution;
            float heightFromFloor = sliceWorldY - floorY;

            // A significant horizontal surface covers at least 20% of the object's footprint
            if (upAreaSlices[s] > footprintArea * 0.20f)
            {
                _detectedPlaneHeights.Add(heightFromFloor);
            }

            if (upAreaSlices[s] > maxSliceArea)
            {
                maxSliceArea = upAreaSlices[s];
                primaryHorizontalPlaneHeight = heightFromFloor;
            }
        }

        // 5. Rule-Based Geometric Reasoning Engine
        detectedType = ClassifyRules(width, height, length, minElevation, footprintArea, upArea, verticalArea, fillRatio);
        return detectedType;
    }

    private RecognizedType ClassifyRules(
        float width, float height, float length, float minElevation,
        float footprintArea, float upArea, float verticalArea, float fill)
    {
        // Rule A: Flat Floor Coverings (Rugs, Mats)
        if (height < 0.06f && footprintArea > 0.5f && minElevation < 0.05f)
            return RecognizedType.PlaneOrRug;

        // Rule B: Basic Geometric Primitives (Closed, uniform objects)
        float aspectXZ = width / Mathf.Max(1e-4f, length);
        float aspectXY = width / Mathf.Max(1e-4f, height);

        if (aspectXZ > 0.85f && aspectXY > 0.85f && aspectXY < 1.15f)
        {
            if (Mathf.Abs(fill - 0.523f) < 0.08f) return RecognizedType.Sphere;
            if (Mathf.Abs(fill - 1.0f) < 0.08f) return RecognizedType.Box;
        }
        if (aspectXZ > 0.85f && Mathf.Abs(fill - 0.785f) < 0.08f)
        {
            return RecognizedType.Cylinder;
        }

        // Rule C: Furniture Reasoning (Grounded objects with structural signatures)
        if (minElevation < 0.15f)
        {
            // Tall, shallow objects with multiple horizontal shelves
            if (height >= 1.2f && width <= 0.65f && _detectedPlaneHeights.Count >= 3)
                return RecognizedType.CabinetOrShelf;

            // Bed: Large footprint, dominant horizontal surface around 0.40m - 0.70m, low profile
            if (width >= 1.2f && length >= 1.8f && height <= 1.1f &&
                primaryHorizontalPlaneHeight >= 0.35f && primaryHorizontalPlaneHeight <= 0.70f)
                return RecognizedType.Bed;

            // Sofa: Elongated footprint, seat height ~0.42m, backrest extending higher
            if (length >= 1.35f && width >= 0.70f && width <= 1.25f &&
                primaryHorizontalPlaneHeight >= 0.35f && primaryHorizontalPlaneHeight <= 0.55f &&
                height >= primaryHorizontalPlaneHeight + 0.25f)
                return RecognizedType.Sofa;

            // Chair: Compact footprint, seat around 0.45m, backrest extending above seat
            if (width >= 0.35f && width <= 0.80f && length >= 0.35f && length <= 0.85f &&
                primaryHorizontalPlaneHeight >= 0.35f && primaryHorizontalPlaneHeight <= 0.55f &&
                height >= primaryHorizontalPlaneHeight + 0.22f)
                return RecognizedType.Chair;

            // Dining / Work Table: Top surface is the highest major feature (~0.70m - 0.85m), open underneath (low fill)
            if (width >= 0.55f && length >= 0.65f &&
                primaryHorizontalPlaneHeight >= 0.68f && primaryHorizontalPlaneHeight <= 0.88f &&
                Mathf.Abs(height - primaryHorizontalPlaneHeight) < 0.12f && fill < 0.45f)
                return RecognizedType.Table;

            // Coffee Table: Low top surface (~0.32m - 0.52m), no backrest above it
            if (width >= 0.45f && length >= 0.60f &&
                primaryHorizontalPlaneHeight >= 0.30f && primaryHorizontalPlaneHeight <= 0.52f &&
                Mathf.Abs(height - primaryHorizontalPlaneHeight) < 0.10f && fill < 0.50f)
                return RecognizedType.CoffeeTable;
        }

        // Fallback for solid rectangular blocks
        if (fill > 0.88f) return RecognizedType.Box;

        return RecognizedType.Unknown;
    }

    private void ComputeHorizontalOBB(Vector3[] verts, out Vector3 center, out Vector3 size, out Quaternion rotation)
    {
        // Compute XZ centroid
        float meanX = 0f, meanZ = 0f;
        foreach (var v in verts)
        {
            meanX += v.x;
            meanZ += v.z;
        }
        meanX /= verts.Length;
        meanZ /= verts.Length;

        // Compute 2x2 covariance matrix on XZ
        float cxx = 0f, czz = 0f, cxz = 0f;
        foreach (var v in verts)
        {
            float dx = v.x - meanX;
            float dz = v.z - meanZ;
            cxx += dx * dx;
            czz += dz * dz;
            cxz += dx * dz;
        }

        // Principal angle in radians
        float theta = 0.5f * Mathf.Atan2(2f * cxz, cxx - czz);
        rotation = Quaternion.Euler(0f, -theta * Mathf.Rad2Deg, 0f);
        Quaternion invRot = Quaternion.Inverse(rotation);

        // Project vertices into PCA-aligned space to find tight bounds
        Vector3 min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
        Vector3 max = new Vector3(float.MinValue, float.MinValue, float.MinValue);

        foreach (var v in verts)
        {
            Vector3 p = invRot * v;
            min = Vector3.Min(min, p);
            max = Vector3.Max(max, p);
        }

        size = max - min;
        Vector3 localCenter = (min + max) * 0.5f;
        center = rotation * localCenter;
    }

    private void OnDrawGizmosSelected()
    {
        if (obbDimensions == Vector3.zero) return;

        // Draw Oriented Bounding Box
        Matrix4x4 oldMatrix = Gizmos.matrix;
        Gizmos.matrix = Matrix4x4.TRS(_obbCenter, _obbRotation, Vector3.one);
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(Vector3.zero, obbDimensions);

        // Draw detected horizontal planes (seats, tabletops, shelves)
        Gizmos.color = new Color(0f, 1f, 0.4f, 0.35f);
        foreach (float planeHeight in _detectedPlaneHeights)
        {
            float worldY = floorY + planeHeight;
            float localY = worldY - _obbCenter.y;
            Gizmos.DrawCube(new Vector3(0f, localY, 0f), new Vector3(obbDimensions.x, 0.015f, obbDimensions.z));
        }

        Gizmos.matrix = oldMatrix;
    }
}