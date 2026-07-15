using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using System.Collections;

namespace Ursaanimation.CubicFarmAnimals
{
    /// <summary>
    /// Script senjata untuk fitur berburu di VR.
    /// Pasang script ini di GameObject controller (biasanya Right Controller),
    /// atau di GameObject model gun yang jadi child dari controller.
    /// </summary>
    public class VRGun : MonoBehaviour
    {
        [Header("Referensi Wajib")]
        [Tooltip("Titik asal tembakan & arah. Biasanya ujung laras gun. Kalau kosong, pakai transform ini sendiri.")]
        public Transform muzzlePoint;

        [Tooltip("Input Action untuk menembak (misal: XRI RightHand Interaction/Activate atau Select). " +
                 "Drag dari XRI Default Input Actions.")]
        public InputActionReference fireAction;

        [Header("Pengaturan Tembakan")]
        [Tooltip("Jarak maksimum tembakan (meter)")]
        public float range = 100f;

        [Tooltip("Jeda minimum antar tembakan (detik), mencegah spam tembak tiap frame")]
        public float fireRate = 0.4f;

        [Tooltip("Layer yang bisa kena tembak. Kosongkan / set 'Everything' kalau tidak yakin.")]
        public LayerMask hittableLayers = ~0;

        [Header("Efek (Opsional, boleh dikosongkan)")]
        [Tooltip("Prefab efek percikan/asap saat tembakan kena sesuatu")]
        public GameObject hitEffectPrefab;

        [Tooltip("Prefab efek muncul di ujung laras saat menembak (muzzle flash)")]
        public GameObject muzzleFlashPrefab;

        [Tooltip("Suara tembakan")]
        public AudioClip fireSound;

        [Tooltip("Line Renderer opsional untuk garis tembakan (tracer). Boleh dikosongkan.")]
        public LineRenderer tracerLine;
        public float tracerDuration = 0.05f;

        [Header("Debug")]
        [Tooltip("Aktifkan untuk melihat log di Console setiap kali menembak, dan garis kuning/merah di Scene view")]
        public bool debugMode = true;
        [Tooltip("Berapa lama garis debug muncul di Scene view (detik)")]
        public float debugLineDuration = 2f;

        private AudioSource audioSource;
        private float lastFireTime = -999f;

        private XRGrabInteractable grabInteractable;

        void Awake()
        {
            // Kalau muzzlePoint tidak di-set, pakai transform gun ini sendiri.
            if (muzzlePoint == null)
                muzzlePoint = transform;

            // Auto-add AudioSource kalau ada fireSound tapi belum ada AudioSource.
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null && fireSound != null)
                audioSource = gameObject.AddComponent<AudioSource>();

            if (tracerLine != null)
                tracerLine.enabled = false;
                
            // Cek apakah ada XRGrabInteractable untuk support grab & release
            grabInteractable = GetComponent<XRGrabInteractable>();
            if (grabInteractable != null)
            {
                grabInteractable.activated.AddListener(OnGrabActivated);
            }
        }

        void OnDestroy()
        {
            if (grabInteractable != null)
            {
                grabInteractable.activated.RemoveListener(OnGrabActivated);
            }
        }

        private void OnGrabActivated(ActivateEventArgs args)
        {
            TryFire();
        }

        void OnEnable()
        {
            if (fireAction != null && fireAction.action != null)
            {
                fireAction.action.Enable();
                fireAction.action.performed += OnFirePerformed;
            }
        }

        void OnDisable()
        {
            if (fireAction != null && fireAction.action != null)
            {
                fireAction.action.performed -= OnFirePerformed;
            }
        }

        private void OnFirePerformed(InputAction.CallbackContext context)
        {
            TryFire();
        }

        void Update()
        {
            // Fallback untuk testing di Editor/keyboard tanpa VR device:
            // tekan tombol kiri mouse atau Space untuk menembak.
            if (Input.GetKeyDown(KeyCode.Mouse0) || Input.GetKeyDown(KeyCode.Space))
            {
                TryFire();
            }
        }

        public void TryFire()
        {
            // First trigger pull dismisses the start menu
            if (StartMenuManager.Instance != null && !StartMenuManager.Instance.IsGameStarted)
            {
                StartMenuManager.Instance.StartGame();
                return; // don't shoot on the same press that starts the game
            }

            if (Time.time - lastFireTime < fireRate)
                return;

            lastFireTime = Time.time;
            Fire();
        }

        private void Fire()
        {
            PlayMuzzleEffects();

            Vector3 origin = muzzlePoint.position;
            Vector3 direction = muzzlePoint.forward;

            if (debugMode)
                Debug.Log($"[VRGun] Menembak dari {origin}, arah {direction}");

            if (Physics.Raycast(origin, direction, out RaycastHit hit, range, hittableLayers, QueryTriggerInteraction.Collide))
            {
                if (debugMode)
                {
                    Debug.Log($"[VRGun] KENA -> Objek: '{hit.collider.gameObject.name}' " +
                              $"(parent: '{(hit.collider.transform.parent != null ? hit.collider.transform.parent.name : "-")}') " +
                              $"Jarak: {hit.distance:F2}m");
                    Debug.DrawLine(origin, hit.point, Color.green, debugLineDuration);
                }

                HandleHit(hit, origin);
                ShowTracer(origin, hit.point);
            }
            else
            {
                if (debugMode)
                {
                    Debug.Log("[VRGun] MELESET -> Raycast tidak kena apapun dalam jangkauan " + range + "m. " +
                               "Cek arah MuzzlePoint atau apakah target punya Collider.");
                    Debug.DrawLine(origin, origin + direction * range, Color.red, debugLineDuration);
                }

                ShowTracer(origin, origin + direction * range);
            }
        }

        private void HandleHit(RaycastHit hit, Vector3 shooterPosition)
        {
            // Efek percikan di titik kena
            if (hitEffectPrefab != null)
            {
                GameObject fx = Instantiate(hitEffectPrefab, hit.point, Quaternion.LookRotation(hit.normal));
                Destroy(fx, 3f);
            }

            // Cek apakah objek yang kena punya komponen Huntable (domba/kambing)
            Huntable huntable = hit.collider.GetComponentInParent<Huntable>();
            if (huntable == null && hit.collider.transform.root != null)
            {
                huntable = hit.collider.transform.root.GetComponentInChildren<Huntable>();
            }

            if (huntable != null)
            {
                if (debugMode)
                    Debug.Log($"[VRGun] Objek '{hit.collider.gameObject.name}' PUNYA komponen Huntable -> OnHit() dipanggil");

                huntable.OnHit(hit.point, hit.normal, shooterPosition);
            }
            else if (debugMode)
            {
                Debug.LogWarning($"[VRGun] Objek '{hit.collider.gameObject.name}' TIDAK punya komponen Huntable " +
                                  "(atau Huntable ada di child, bukan di parent). Tembakan kena tapi tidak ada efek berburu.");
            }
        }

        private void PlayMuzzleEffects()
        {
            if (muzzleFlashPrefab != null)
            {
                GameObject flash = Instantiate(muzzleFlashPrefab, muzzlePoint.position, muzzlePoint.rotation, muzzlePoint);
                Destroy(flash, 0.15f);
            }

            if (fireSound != null && audioSource != null)
            {
                audioSource.PlayOneShot(fireSound);
            }
        }

        private void ShowTracer(Vector3 from, Vector3 to)
        {
            StartCoroutine(AnimateBullet(from, to));
        }

        private IEnumerator AnimateBullet(Vector3 from, Vector3 to)
        {
            float distance = Vector3.Distance(from, to);
            if (distance <= 0.001f)
            {
                yield break;
            }

            // Buat objek peluru sementara
            GameObject bulletObj = new GameObject("BulletTracer");
            bulletObj.transform.position = from;
            
            LineRenderer lr = bulletObj.AddComponent<LineRenderer>();
            
            // Pengaturan tampilan laser/peluru
            lr.startWidth = 0.05f;
            lr.endWidth = 0.01f;
            lr.useWorldSpace = true;
            
            // Coba gunakan material dari tracerLine bawaan jika ada
            if (tracerLine != null && tracerLine.material != null)
            {
                lr.material = tracerLine.material;
                lr.startColor = tracerLine.startColor;
                lr.endColor = tracerLine.endColor;
                lr.startWidth = tracerLine.startWidth;
                lr.endWidth = tracerLine.endWidth;
            }
            else
            {
                // Warna kuning keemasan menyala (default)
                Material mat = new Material(Shader.Find("Legacy Shaders/Particles/Alpha Blended Premultiply"));
                mat.SetColor("_TintColor", new Color(1f, 0.7f, 0.2f, 1f));
                lr.material = mat;
            }

            float speed = 150f; // Kecepatan efek peluru (m/s)
            float duration = distance / speed;
            float time = 0f;
            
            while (time < duration)
            {
                time += Time.deltaTime;
                float t = Mathf.Clamp01(time / duration);
                Vector3 currentPos = Vector3.Lerp(from, to, t);
                
                // Panjang ekor peluru sekitar 2 meter
                Vector3 tailDir = (from - to).normalized;
                Vector3 tailPos = currentPos + tailDir * Mathf.Min(2f, Vector3.Distance(from, currentPos));
                
                lr.SetPosition(0, tailPos);
                lr.SetPosition(1, currentPos);
                yield return null;
            }
            
            // Hancurkan objek peluru setelah sampai
            if (bulletObj != null)
            {
                Destroy(bulletObj);
            }
        }
    }
}