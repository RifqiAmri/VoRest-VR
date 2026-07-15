using UnityEngine;

namespace Ursaanimation.CubicFarmAnimals
{
    /// <summary>
    /// Pasang script ini di root GameObject setiap hewan (domba/kambing)
    /// yang ingin bisa diburu. Objek ini butuh Collider (boleh dari child)
    /// supaya bisa kena Raycast dari VRGun.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Huntable : MonoBehaviour
    {
        [Header("Referensi")]
        [Tooltip("Kalau kosong, otomatis diambil dari AnimationController di objek ini")]
        public AnimationController animationController; 

        [Header("Pengaturan Berburu")]
        [Tooltip("Jumlah darah/nyawa hewan sebelum mati")]
        public int health = 1;

        [Tooltip("Animasi yang dimainkan saat kena tembak tapi belum mati (opsional, kosongkan kalau tidak ada)")]
        public string hitReactionAnimation = "";

        [Tooltip("Kalau dicentang, hewan akan LARI menjauh dari penembak saat kena hit tapi belum mati " +
                 "(memanggil AnimationController.Flee()). Kalau tidak dicentang, cuma mainkan hitReactionAnimation biasa.")]
        public bool fleeOnHit = true;

        [Tooltip("Nama animasi yang dimainkan saat hewan mati (misal 'die', 'death', dst sesuai nama clip di Animator)")]
        public string deathAnimation = "";

        [Tooltip("Kalau dicentang, delay penghancuran objek otomatis mengikuti durasi asli animasi mati. " +
                 "Kalau tidak, pakai nilai Destroy Delay di bawah secara manual.")]
        public bool useDeathAnimationLength = true;

        [Tooltip("Apakah hewan langsung dihancurkan (Destroy) setelah mati, atau dibiarkan (misal untuk animasi mati lalu di-disable)")]
        public bool destroyOnDeath = true;

        [Tooltip("Delay sebelum objek dihancurkan/dinonaktifkan setelah mati (detik), beri waktu untuk animasi/efek mati")]
        public float destroyDelay = 2f;

        [Header("Efek Kematian (Opsional)")]
        public GameObject deathEffectPrefab;
        public AudioClip deathSound;

        [Header("Events (Opsional, untuk scoring dsb)")]
        public UnityEngine.Events.UnityEvent onHit;
        public UnityEngine.Events.UnityEvent onDeath;

        private bool isDead = false;
        private AudioSource audioSource;

        void Awake()
        {
            if (animationController == null)
                animationController = GetComponent<AnimationController>();

            audioSource = GetComponent<AudioSource>();
            if (audioSource == null && deathSound != null)
                audioSource = gameObject.AddComponent<AudioSource>();
        }

        /// <summary>
        /// Dipanggil oleh VRGun saat raycast kena hewan ini.
        /// </summary>
        public void OnHit(Vector3 hitPoint, Vector3 hitNormal, Vector3 shooterPosition)
        {
            if (isDead) return;

            health -= 1;
            Debug.Log($"[Huntable] '{gameObject.name}' kena hit! Sisa health: {health}");
            onHit?.Invoke();

            if (health <= 0)
            {
                Die();
                return;
            }

            // Belum mati -> lari ketakutan menjauhi penembak
            if (fleeOnHit && animationController != null)
            {
                Debug.Log($"[Huntable] '{gameObject.name}' lari menjauh dari {shooterPosition}");
                animationController.Flee(shooterPosition);
            }
            else if (animationController != null && !string.IsNullOrEmpty(hitReactionAnimation))
            {
                animationController.animator.Play(hitReactionAnimation);
            }
        }

        private void Die()
        {
            isDead = true;
            Debug.Log($"[Huntable] '{gameObject.name}' MATI! Animasi: '{deathAnimation}'");
            onDeath?.Invoke();

            // Langsung tambah skor ke ScoreManager
            if (ScoreManager.Instance != null)
                ScoreManager.Instance.AddScore(1, 10);
            else
                Debug.LogWarning("[Huntable] ScoreManager.Instance tidak ditemukan! Skor tidak ter-update.");

            // Hentikan pergerakan otomatis domba (kalau ada AnimationController wandering)
            // supaya tidak menimpa animasi mati di frame berikutnya.
            if (animationController != null)
            {
                animationController.enabled = false;
            }

            float delay = destroyDelay;

            if (animationController != null && animationController.animator != null && !string.IsNullOrEmpty(deathAnimation))
            {
                bool played = animationController.animator.HasState(0, Animator.StringToHash(deathAnimation));
                Debug.Log($"[Huntable] Mencoba play state '{deathAnimation}' di layer 0. State ditemukan: {played}");

                animationController.animator.Play(deathAnimation, 0, 0f);

                if (useDeathAnimationLength)
                {
                    delay = GetClipLength(deathAnimation, destroyDelay);
                    Debug.Log($"[Huntable] Durasi animasi '{deathAnimation}' terdeteksi: {delay:F2} detik");
                }
            }
            else
            {
                Debug.LogWarning($"[Huntable] TIDAK bisa play animasi mati! " +
                    $"animationController null? {animationController == null} | " +
                    $"animator null? {(animationController != null ? (animationController.animator == null).ToString() : "-")} | " +
                    $"deathAnimation kosong? {string.IsNullOrEmpty(deathAnimation)}");
            }

            // Safeguard: jangan sampai delay terlalu singkat (mis. 0) yang bikin objek
            // kelihatan "langsung hilang" tanpa sempat animasi mati terlihat.
            if (delay < 0.3f)
            {
                Debug.LogWarning($"[Huntable] Delay terlalu singkat ({delay:F2}s), dipaksa jadi minimal 1 detik.");
                delay = 1f;
            }

            if (deathEffectPrefab != null)
            {
                Instantiate(deathEffectPrefab, transform.position, Quaternion.identity);
            }

            if (deathSound != null && audioSource != null)
            {
                audioSource.PlayOneShot(deathSound);
            }

            if (destroyOnDeath)
            {
                Destroy(gameObject, delay);
            }
            else
            {
                Invoke(nameof(DisableObject), delay);
            }
        }

        private float GetClipLength(string clipName, float fallback)
        {
            var animator = animationController.animator;
            if (animator == null || animator.runtimeAnimatorController == null)
                return fallback;

            foreach (var clip in animator.runtimeAnimatorController.animationClips)
            {
                if (clip != null && clip.name == clipName)
                    return clip.length;
            }

            // Tidak ketemu clip dengan nama persis - tampilkan semua nama clip yang ADA
            // supaya gampang dicocokkan.
            string availableNames = "";
            foreach (var clip in animator.runtimeAnimatorController.animationClips)
            {
                if (clip != null) availableNames += clip.name + ", ";
            }
            Debug.LogWarning($"[Huntable] Clip '{clipName}' TIDAK ditemukan di Animator Controller. " +
                              $"Clip yang tersedia: [{availableNames}]");

            return fallback;
        }

        private void DisableObject()
        {
            gameObject.SetActive(false);
        }

        public bool IsDead => isDead;
    }
}