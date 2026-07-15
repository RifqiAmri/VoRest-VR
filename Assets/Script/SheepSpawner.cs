using UnityEngine;

public class SheepSpawner : MonoBehaviour
{
    [Header("Spawner Settings")]
    [Tooltip("Prefab domba (Sheep) yang ingin di-spawn.")]
    public GameObject sheepPrefab;

    [Tooltip("Maksimal domba yang boleh ada di area.")]
    public int maxSheep = 20;

    [Tooltip("Jarak radius dari spawner untuk memunculkan domba.")]
    public float spawnRadius = 25f;

    [Tooltip("Waktu jeda (detik) antar memunculkan domba.")]
    public float spawnInterval = 3f;

    [Header("Ground Detection")]
    [Tooltip("Layer tanah agar domba tidak spawn melayang.")]
    public LayerMask groundLayer = ~0;

    private int totalSpawned = 0;

    void Start()
    {
        // Mulai memunculkan domba secara berkala
        InvokeRepeating(nameof(SpawnSheep), 1f, spawnInterval);
    }

    void SpawnSheep()
    {
        // Hitung berapa banyak domba (yang punya komponen Huntable atau SheepAI) yang masih hidup
        int currentAlive = FindObjectsByType<Ursaanimation.CubicFarmAnimals.SheepAI>(FindObjectsSortMode.None).Length;

        if (currentAlive >= maxSheep)
        {
            // Jangan spawn jika sudah mencapai batas
            return;
        }

        // Tentukan posisi acak di dalam radius (sumbu X dan Z)
        Vector2 randomCircle = Random.insideUnitCircle * spawnRadius;
        Vector3 spawnPos = transform.position + new Vector3(randomCircle.x, 10f, randomCircle.y);

        // Tembakkan raycast ke bawah untuk mendeteksi tanah agar posisi Y akurat
        if (Physics.Raycast(spawnPos, Vector3.down, out RaycastHit hit, 50f, groundLayer))
        {
            spawnPos.y = hit.point.y;
        }
        else
        {
            // Kalau tidak terdeteksi tanah, pakai tinggi spawner
            spawnPos.y = transform.position.y;
        }

        // Spawn domba dengan rotasi acak
        Instantiate(sheepPrefab, spawnPos, Quaternion.Euler(0, Random.Range(0, 360), 0));
        totalSpawned++;
    }

    private void OnDrawGizmosSelected()
    {
        // Gambar lingkaran radius di Scene View untuk mempermudah pengaturan
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, spawnRadius);
    }
}
