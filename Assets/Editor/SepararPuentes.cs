using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using System.Collections.Generic;

public class SepararPuentes
{
    // Tolerancia para reconocer vertices coincidentes.
    const float TOLERANCIA = 0.0001f;

    struct PositionKey
    {
        public long x, y, z;

        public PositionKey(Vector3 v)
        {
            x = (long)System.Math.Round(v.x / TOLERANCIA);
            y = (long)System.Math.Round(v.y / TOLERANCIA);
            z = (long)System.Math.Round(v.z / TOLERANCIA);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int h = x.GetHashCode();
                h = h * 397 ^ y.GetHashCode();
                h = h * 397 ^ z.GetHashCode();
                return h;
            }
        }

        public override bool Equals(object obj)
        {
            if (!(obj is PositionKey)) return false;
            PositionKey other = (PositionKey)obj;
            return x == other.x && y == other.y && z == other.z;
        }
    }

    struct Triangle
    {
        public int a, b, c, submesh;

        public Triangle(int a, int b, int c, int s)
        {
            this.a = a;
            this.b = b;
            this.c = c;
            submesh = s;
        }
    }

    [MenuItem("Tools/Separar puentes de Cube.019")]
    static void Separar()
    {
        GameObject original = Selection.activeGameObject;

        if (original == null)
        {
            Debug.LogError("Selecciona Cube.019 primero.");
            return;
        }

        MeshFilter filter = original.GetComponent<MeshFilter>();
        MeshRenderer renderer = original.GetComponent<MeshRenderer>();

        if (filter == null || filter.sharedMesh == null || renderer == null)
        {
            Debug.LogError("El objeto necesita Mesh Filter y Mesh Renderer.");
            return;
        }

        Mesh source = filter.sharedMesh;

        if (source.vertexCount == 0)
        {
            Debug.LogError("La malla esta vacia.");
            return;
        }

        // Evitar ejecutar dos veces accidentalmente
        foreach (Transform child in original.transform)
        {
            if (child.name.StartsWith("Puente_"))
            {
                Debug.LogWarning("Ya existen objetos Puente_. No se ha ejecutado.");
                return;
            }
        }

        Vector3[] vertices = source.vertices;

        // Leer triangulos de todos los submeshes
        List<Triangle> triangles = new List<Triangle>();

        for (int s = 0; s < source.subMeshCount; s++)
        {
            int[] indices = source.GetTriangles(s);

            for (int i = 0; i < indices.Length; i += 3)
            {
                triangles.Add(new Triangle(
                    indices[i],
                    indices[i + 1],
                    indices[i + 2],
                    s
                ));
            }
        }

        if (triangles.Count == 0)
        {
            Debug.LogError("No se encontraron triangulos.");
            return;
        }

        // Relacionar triangulos por posicion de sus vertices
        Dictionary<PositionKey, List<int>> vertexMap =
            new Dictionary<PositionKey, List<int>>();

        for (int i = 0; i < triangles.Count; i++)
        {
            Triangle t = triangles[i];

            int[] ids = { t.a, t.b, t.c };

            foreach (int id in ids)
            {
                PositionKey key = new PositionKey(vertices[id]);

                if (!vertexMap.ContainsKey(key))
                    vertexMap[key] = new List<int>();

                vertexMap[key].Add(i);
            }
        }

        // Encontrar componentes independientes
        bool[] visited = new bool[triangles.Count];
        List<List<int>> groups = new List<List<int>>();

        for (int i = 0; i < triangles.Count; i++)
        {
            if (visited[i]) continue;

            List<int> group = new List<int>();
            Queue<int> queue = new Queue<int>();

            queue.Enqueue(i);
            visited[i] = true;

            while (queue.Count > 0)
            {
                int current = queue.Dequeue();
                group.Add(current);

                Triangle t = triangles[current];

                int[] ids = { t.a, t.b, t.c };

                foreach (int id in ids)
                {
                    PositionKey key = new PositionKey(vertices[id]);

                    foreach (int neighbor in vertexMap[key])
                    {
                        if (!visited[neighbor])
                        {
                            visited[neighbor] = true;
                            queue.Enqueue(neighbor);
                        }
                    }
                }
            }

            groups.Add(group);
        }

        if (groups.Count < 2)
        {
            Debug.LogWarning(
                "Solo se ha encontrado una pieza. " +
                "Puede que la geometria este conectada."
            );
            return;
        }

        // Crear carpeta de mallas
        string folder = "Assets/PuentesSeparados";

        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder("Assets", "PuentesSeparados");

        Vector3[] normals = source.normals;
        Vector4[] tangents = source.tangents;
        Color[] colors = source.colors;

        // Guardar los canales UV
        List<Vector4>[] uvChannels = new List<Vector4>[8];

        for (int channel = 0; channel < 8; channel++)
        {
            uvChannels[channel] = new List<Vector4>();
            source.GetUVs(channel, uvChannels[channel]);
        }

        int created = 0;

        try
        {
            for (int g = 0; g < groups.Count; g++)
            {
                Dictionary<int, int> remap = new Dictionary<int, int>();

                List<Vector3> newVertices = new List<Vector3>();
                List<Vector3> newNormals = new List<Vector3>();
                List<Vector4> newTangents = new List<Vector4>();
                List<Color> newColors = new List<Color>();

                List<Vector4>[] newUV = new List<Vector4>[8];

                for (int ch = 0; ch < 8; ch++)
                    newUV[ch] = new List<Vector4>();

                List<int>[] newTriangles =
                    new List<int>[source.subMeshCount];

                for (int s = 0; s < source.subMeshCount; s++)
                    newTriangles[s] = new List<int>();

                foreach (int ti in groups[g])
                {
                    Triangle t = triangles[ti];

                    int[] ids = { t.a, t.b, t.c };

                    foreach (int id in ids)
                    {
                        if (remap.ContainsKey(id)) continue;

                        int newId = newVertices.Count;
                        remap.Add(id, newId);

                        newVertices.Add(vertices[id]);

                        if (normals.Length == vertices.Length)
                            newNormals.Add(normals[id]);

                        if (tangents.Length == vertices.Length)
                            newTangents.Add(tangents[id]);

                        if (colors.Length == vertices.Length)
                            newColors.Add(colors[id]);

                        for (int ch = 0; ch < 8; ch++)
                        {
                            if (uvChannels[ch].Count == vertices.Length)
                                newUV[ch].Add(uvChannels[ch][id]);
                        }
                    }

                    newTriangles[t.submesh].Add(remap[t.a]);
                    newTriangles[t.submesh].Add(remap[t.b]);
                    newTriangles[t.submesh].Add(remap[t.c]);
                }

                Mesh mesh = new Mesh();
                mesh.name = "Puente_" + (g + 1);

                if (newVertices.Count > 65535)
                    mesh.indexFormat = IndexFormat.UInt32;

                mesh.SetVertices(newVertices);

                if (newNormals.Count == newVertices.Count)
                    mesh.SetNormals(newNormals);

                if (newTangents.Count == newVertices.Count)
                    mesh.SetTangents(newTangents);

                if (newColors.Count == newVertices.Count)
                    mesh.SetColors(newColors);

                for (int ch = 0; ch < 8; ch++)
                {
                    if (newUV[ch].Count == newVertices.Count)
                        mesh.SetUVs(ch, newUV[ch]);
                }

                mesh.subMeshCount = source.subMeshCount;

                for (int s = 0; s < source.subMeshCount; s++)
                    mesh.SetTriangles(newTriangles[s], s);

                if (newNormals.Count != newVertices.Count)
                    mesh.RecalculateNormals();

                mesh.RecalculateBounds();

                string path = AssetDatabase.GenerateUniqueAssetPath(
                    folder + "/Puente_" + (g + 1) + ".asset"
                );

                AssetDatabase.CreateAsset(mesh, path);

                GameObject child = new GameObject("Puente_" + (g + 1));

                Undo.RegisterCreatedObjectUndo(child, "Separar puentes");

                child.transform.SetParent(original.transform, false);

                MeshFilter newFilter = child.AddComponent<MeshFilter>();
                newFilter.sharedMesh = mesh;

                MeshRenderer newRenderer =
                    child.AddComponent<MeshRenderer>();

                EditorUtility.CopySerialized(renderer, newRenderer);
                newRenderer.sharedMaterials = renderer.sharedMaterials;
                newRenderer.enabled = renderer.enabled;

                GameObjectUtility.SetStaticEditorFlags(
                    child,
                    GameObjectUtility.GetStaticEditorFlags(original)
                );

                MeshCollider oldCollider =
                    original.GetComponent<MeshCollider>();

                if (oldCollider != null)
                {
                    MeshCollider newCollider =
                        child.AddComponent<MeshCollider>();

                    newCollider.sharedMesh = mesh;
                    newCollider.convex = oldCollider.convex;
                    newCollider.isTrigger = oldCollider.isTrigger;
                    newCollider.sharedMaterial = oldCollider.sharedMaterial;
                }

                created++;
            }

            // Ocultar el objeto original, sin borrarlo
            Undo.RecordObject(renderer, "Ocultar malla original");
            renderer.enabled = false;

            MeshCollider originalCollider =
                original.GetComponent<MeshCollider>();

            if (originalCollider != null)
            {
                Undo.RecordObject(originalCollider, "Ocultar collider original");
                originalCollider.enabled = false;
            }

            AssetDatabase.SaveAssets();

            Debug.Log(
                "Separacion terminada. Objetos creados: " + created
            );
        }
        catch (System.Exception e)
        {
            Debug.LogError("Error al separar: " + e.Message);
        }
    }
}
