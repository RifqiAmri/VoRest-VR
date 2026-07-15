using UnityEngine;
using UnityEditor;

namespace Ursaanimation.CubicFarmAnimals.EditorTools
{
    /// <summary>
    /// Utility Editor untuk mengecek & memperbaiki Mesh Collider yang kosong/bermasalah
    /// di banyak object sekaligus (misal semua child di dalam Free_Forest).
    /// 
    /// CARA PAKAI:
    /// 1. Taruh file ini di dalam folder bernama "Editor" (buat folder baru kalau belum ada),
    ///    misal: Assets/Scripts/Editor/FixMeshColliders.cs
    /// 2. Di Hierarchy, select object induk (misal "Free_Forest") - TIDAK perlu select semua child manual.
    /// 3. Klik menu "Tools > Fix Mesh Colliders (Recursive)" di menu bar atas Unity.
    /// 4. Lihat hasil laporan di Console.
    /// </summary>
    public class FixMeshColliders : EditorWindow
    {
        [MenuItem("Tools/Cek %26 Perbaiki Mesh Collider (Recursive)")]
        private static void FixSelected()
        {
            if (Selection.activeGameObject == null)
            {
                Debug.LogWarning("[FixMeshColliders] Tidak ada object yang dipilih. Klik dulu object induk (misal 'Free_Forest') di Hierarchy.");
                return;
            }

            GameObject root = Selection.activeGameObject;
            MeshFilter[] allMeshFilters = root.GetComponentsInChildren<MeshFilter>(includeInactive: true);

            int totalChecked = 0;
            int alreadyOk = 0;
            int fixedMissingCollider = 0;
            int fixedEmptyMesh = 0;
            int skippedNoMesh = 0;

            foreach (MeshFilter mf in allMeshFilters)
            {
                totalChecked++;
                GameObject go = mf.gameObject;

                if (mf.sharedMesh == null)
                {
                    skippedNoMesh++;
                    Debug.LogWarning($"[FixMeshColliders] '{GetPath(go)}' -> Mesh Filter kosong, dilewati.", go);
                    continue;
                }

                MeshCollider collider = go.GetComponent<MeshCollider>();

                if (collider == null)
                {
                    collider = Undo.AddComponent<MeshCollider>(go);
                    collider.sharedMesh = mf.sharedMesh;
                    collider.convex = false;
                    fixedMissingCollider++;
                    Debug.Log($"[FixMeshColliders] '{GetPath(go)}' -> Mesh Collider DITAMBAHKAN (tadinya tidak ada sama sekali).", go);
                }
                else if (collider.sharedMesh == null)
                {
                    Undo.RecordObject(collider, "Fix Mesh Collider Mesh");
                    collider.sharedMesh = mf.sharedMesh;
                    fixedEmptyMesh++;
                    Debug.Log($"[FixMeshColliders] '{GetPath(go)}' -> Mesh Collider sudah ada tapi Mesh-nya KOSONG, sekarang sudah diisi.", go);
                }
                else if (collider.sharedMesh != mf.sharedMesh)
                {
                    Undo.RecordObject(collider, "Fix Mesh Collider Mesh Mismatch");
                    collider.sharedMesh = mf.sharedMesh;
                    fixedEmptyMesh++;
                    Debug.LogWarning($"[FixMeshColliders] '{GetPath(go)}' -> Mesh Collider mengarah ke mesh yang BEDA dari Mesh Filter-nya, sudah disamakan.", go);
                }
                else
                {
                    alreadyOk++;
                }

                // Pastikan tidak Trigger (kita mau collider solid, bukan sensor)
                if (collider != null && collider.isTrigger)
                {
                    Undo.RecordObject(collider, "Uncheck Is Trigger");
                    collider.isTrigger = false;
                    Debug.LogWarning($"[FixMeshColliders] '{GetPath(go)}' -> Is Trigger tadinya TERCENTANG (bikin tidak solid), sekarang sudah di-uncheck.", go);
                }
            }

            Debug.Log($"===== [FixMeshColliders] SELESAI =====\n" +
                      $"Total object dicek: {totalChecked}\n" +
                      $"Sudah OK dari awal: {alreadyOk}\n" +
                      $"Diperbaiki (collider ditambahkan baru): {fixedMissingCollider}\n" +
                      $"Diperbaiki (mesh kosong/salah diisi ulang): {fixedEmptyMesh}\n" +
                      $"Dilewati (Mesh Filter kosong, tidak bisa diperbaiki otomatis): {skippedNoMesh}\n" +
                      $"=======================================");
        }

        private static string GetPath(GameObject go)
        {
            string path = go.name;
            Transform t = go.transform;
            while (t.parent != null)
            {
                t = t.parent;
                path = t.name + "/" + path;
            }
            return path;
        }
    }
}
