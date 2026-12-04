using UnityEngine;

// Turns a flat mesh (e.g. Unity's Plane) into a mirror. Every frame the child camera moves to the viewer's
// position reflected through the mirror and looks through the mirror's outline as if it were a window,
// rendering into the render texture shown on the mirror's material. The near plane sits on the mirror,
// so whatever is behind it (the wall it hangs on) never shows up in the reflection.
[RequireComponent(typeof(MeshFilter), typeof(Renderer))]
public class PlanarMirror : MonoBehaviour
{
    [SerializeField] private Camera mirrorCamera;
    [SerializeField] private Camera viewer;

    private Vector3 corner00, corner10, corner01;
    private bool flipped;

    private void Awake()
    {
        if (mirrorCamera == null) mirrorCamera = GetComponentInChildren<Camera>();
        // a camera under the mirror's scaled transform would get skewed
        mirrorCamera.transform.SetParent(null);

        FindUVCorners(GetComponent<MeshFilter>().sharedMesh);

        // the camera's image runs one way across the mirror; flip the texture if the mesh's UVs run the other way
        GetCorners(true, out Vector3 pa, out Vector3 pb, out Vector3 pc);
        flipped = Vector3.Dot(Vector3.Cross(pb - pa, pc - pa), transform.up) > 0f;
        Material material = GetComponent<Renderer>().material;
        material.mainTextureScale = new Vector2(flipped ? -1f : 1f, 1f);
        material.mainTextureOffset = new Vector2(flipped ? 1f : 0f, 0f);
    }

    private void LateUpdate()
    {
        if (viewer == null) viewer = Camera.main;
        if (viewer == null) return;

        Vector3 normal = transform.up;
        Vector3 eye = viewer.transform.position;
        float side = Vector3.Dot(eye - transform.position, normal);
        // behind the mirror there is nothing to reflect
        mirrorCamera.enabled = side > 0f;
        if (side <= 0f) return;

        Vector3 reflectedEye = eye - 2f * side * normal;

        // the mirror's outline as seen from behind it: lower left, lower right, upper left
        GetCorners(flipped, out Vector3 pa, out Vector3 pb, out Vector3 pc);
        Vector3 right = (pb - pa).normalized;
        Vector3 up = (pc - pa).normalized;
        Vector3 forward = Vector3.Cross(right, up);

        mirrorCamera.transform.SetPositionAndRotation(reflectedEye, Quaternion.LookRotation(forward, up));

        // off-axis frustum that exactly fits the mirror (generalized perspective projection)
        Vector3 va = pa - reflectedEye;
        Vector3 vb = pb - reflectedEye;
        Vector3 vc = pc - reflectedEye;
        float distance = Vector3.Dot(va, forward);
        float near = distance + 0.01f; // just past the glass, so the mirror doesn't draw itself
        float scale = near / distance;
        mirrorCamera.projectionMatrix = Matrix4x4.Frustum(
            Vector3.Dot(right, va) * scale, Vector3.Dot(right, vb) * scale,
            Vector3.Dot(up, va) * scale, Vector3.Dot(up, vc) * scale,
            near, viewer.farClipPlane);
    }

    // world corners of the mirror, ordered so the camera's image lines up with the texture on the mesh
    private void GetCorners(bool flip, out Vector3 lowerLeft, out Vector3 lowerRight, out Vector3 upperLeft)
    {
        Vector3 c00 = transform.TransformPoint(corner00);
        Vector3 c10 = transform.TransformPoint(corner10);
        Vector3 c01 = transform.TransformPoint(corner01);
        if (flip)
        {
            lowerLeft = c10;
            lowerRight = c00;
            upperLeft = c10 + (c01 - c00);
        }
        else
        {
            lowerLeft = c00;
            lowerRight = c10;
            upperLeft = c01;
        }
    }

    // the mesh vertices at UV (0,0), (1,0) and (0,1)
    private void FindUVCorners(Mesh mesh)
    {
        Vector3[] vertices = mesh.vertices;
        Vector2[] uvs = mesh.uv;
        corner00 = Closest(vertices, uvs, new Vector2(0f, 0f));
        corner10 = Closest(vertices, uvs, new Vector2(1f, 0f));
        corner01 = Closest(vertices, uvs, new Vector2(0f, 1f));
    }

    private static Vector3 Closest(Vector3[] vertices, Vector2[] uvs, Vector2 target)
    {
        int best = 0;
        for (int i = 1; i < uvs.Length; i++)
            if ((uvs[i] - target).sqrMagnitude < (uvs[best] - target).sqrMagnitude)
                best = i;
        return vertices[best];
    }
}
