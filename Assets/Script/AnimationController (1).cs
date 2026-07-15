using UnityEngine;

namespace Ursaanimation.CubicFarmAnimals
{
    public class AnimationController : MonoBehaviour
    {
        [Header("Animator")]
        public Animator animator;

        [Header("Nama Animasi")]
        public string walkForwardAnimation = "walk_forward";
        public string walkBackwardAnimation = "walk_backwards";
        public string runForwardAnimation = "run_forward";
        public string turn90LAnimation = "turn_90_L";
        public string turn90RAnimation = "turn_90_R";
        public string trotAnimation = "trot_forward";
        public string sittostandAnimation = "sit_to_stand";
        public string standtositAnimation = "stand_to_sit";

        [Header("Pengaturan Gerakan Otomatis")]
        [Tooltip("Kecepatan jalan domba")]
        public float moveSpeed = 0.8f;
        [Tooltip("Kecepatan berputar (derajat per detik)")]
        public float turnSpeed = 90f;
        [Tooltip("Radius area domba boleh berkeliaran, dihitung dari posisi awal")]
        public float wanderRadius = 8f;
        [Tooltip("Waktu minimum-maksimum (detik) domba diam/duduk sebelum jalan lagi")]
        public Vector2 idleDurationRange = new Vector2(2f, 5f);
        [Tooltip("Waktu minimum-maksimum (detik) domba jalan sebelum berhenti/ganti arah")]
        public Vector2 walkDurationRange = new Vector2(3f, 7f);
        [Tooltip("Kemungkinan domba duduk (sit) saat idle, dibanding cuma diam berdiri")]
        [Range(0f, 1f)]
        public float chanceToSit = 0.4f;

        [Header("Ground Snapping (Anti Terbang/Tembus Tanah)")]
        [Tooltip("Aktifkan supaya domba otomatis menempel mengikuti kontur tanah")]
        public bool snapToGround = true;
        [Tooltip("Layer yang dianggap sebagai tanah/terrain")]
        public LayerMask groundLayers = ~0;
        [Tooltip("Jarak raycast ke bawah untuk deteksi tanah")]
        public float groundCheckDistance = 5f;
        [Tooltip("Tinggi titik awal raycast di atas posisi domba (supaya raycast tidak mulai dari dalam tanah)")]
        public float groundCheckHeightOffset = 1f;
        [Tooltip("Seberapa cepat domba menyesuaikan ketinggian ke tanah (semakin besar semakin cepat/kaku)")]
        public float groundSnapSpeed = 10f;

        [Header("Lari Ketakutan (Flee saat kena hit)")]
        [Tooltip("Kecepatan lari saat ketakutan (biasanya lebih cepat dari moveSpeed biasa)")]
        public float fleeSpeed = 3f;
        [Tooltip("Berapa lama (detik) domba lari sebelum balik tenang/wander normal lagi")]
        public float fleeDuration = 4f;
        [Tooltip("Kecepatan berputar saat mulai lari (biasanya lebih cepat/panik dari turnSpeed biasa)")]
        public float fleeTurnSpeed = 360f;

        private enum SheepState { Idle, Turning, Walking, SittingDown, Sitting, StandingUp, Fleeing }
        private SheepState currentState = SheepState.Idle;

        private Vector3 startPosition;
        private Vector3 targetDirection;
        private float stateTimer;
        private bool isSitting;
        private float fleeTimer;
        private SheepState stateBeforeFlee;

        void Start()
        {
            if (animator == null)
                animator = GetComponent<Animator>();

            startPosition = transform.position;
            EnterIdleState();
        }

        void Update()
        {
            stateTimer -= Time.deltaTime;

            if (snapToGround)
                SnapToGround();

            switch (currentState)
            {
                case SheepState.Idle:
                    HandleIdleState();
                    break;

                case SheepState.Turning:
                    HandleTurningState();
                    break;

                case SheepState.Walking:
                    HandleWalkingState();
                    break;

                case SheepState.SittingDown:
                    if (stateTimer <= 0f)
                    {
                        isSitting = true;
                        EnterIdleState(forceSitting: true);
                    }
                    break;

                case SheepState.Sitting:
                    if (stateTimer <= 0f)
                    {
                        StandUp();
                    }
                    break;

                case SheepState.StandingUp:
                    if (stateTimer <= 0f)
                    {
                        isSitting = false;
                        EnterIdleState();
                    }
                    break;

                case SheepState.Fleeing:
                    HandleFleeingState();
                    break;
            }
        }

        // ---------- IDLE ----------
        private void EnterIdleState(bool forceSitting = false)
        {
            currentState = SheepState.Idle;
            stateTimer = Random.Range(idleDurationRange.x, idleDurationRange.y);

            if (!isSitting)
            {
                bool willSit = forceSitting || Random.value < chanceToSit;
                if (willSit)
                {
                    animator.Play(sittostandAnimation);
                    currentState = SheepState.SittingDown;
                    stateTimer = GetClipLength(sittostandAnimation, 1.5f);
                    return;
                }
            }

            // Idle diam biasa: mainkan animasi walk lalu langsung stop di frame awal,
            // atau kalau ada animasi "idle" khusus bisa dipakai di sini.
            if (isSitting)
            {
                currentState = SheepState.Sitting;
            }
        }

        private void HandleIdleState()
        {
            if (stateTimer <= 0f)
            {
                PickNewWanderDirection();
                FaceTowardsTarget();
                currentState = SheepState.Turning;
            }
        }

        // ---------- TURNING ----------
        private void HandleTurningState()
        {
            Quaternion targetRotation = Quaternion.LookRotation(targetDirection);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);

            float angleDiff = Quaternion.Angle(transform.rotation, targetRotation);
            if (angleDiff < 2f)
            {
                animator.Play(walkForwardAnimation);
                currentState = SheepState.Walking;
                stateTimer = Random.Range(walkDurationRange.x, walkDurationRange.y);
            }
        }

        // ---------- WALKING ----------
        private void HandleWalkingState()
        {
            transform.position += transform.forward * moveSpeed * Time.deltaTime;

            bool outOfBounds = Vector3.Distance(startPosition, transform.position) > wanderRadius;
            if (outOfBounds)
            {
                targetDirection = (startPosition - transform.position).normalized;
                targetDirection.y = 0f;
                currentState = SheepState.Turning;
                return;
            }

            if (stateTimer <= 0f)
            {
                EnterIdleState();
            }
        }

        // ---------- FLEE (dipanggil dari luar, misal saat kena tembak) ----------
        /// <summary>
        /// Panggil ini dari script lain (misal Huntable.cs) untuk membuat domba
        /// lari ketakutan menjauhi sebuah titik (misal posisi penembak).
        /// </summary>
        /// <param name="threatPosition">Posisi ancaman/sumber tembakan, domba akan lari menjauhi titik ini</param>
        public void Flee(Vector3 threatPosition)
        {
            // Hitung arah menjauh dari ancaman, diproyeksikan ke bidang horizontal (abaikan tinggi Y)
            Vector3 awayDirection = transform.position - threatPosition;
            awayDirection.y = 0f;

            if (awayDirection.sqrMagnitude < 0.01f)
            {
                // Kalau posisi ancaman persis sama dengan posisi domba (kasus langka),
                // pakai arah random saja supaya tidak error/diam.
                PickNewWanderDirection();
            }
            else
            {
                targetDirection = awayDirection.normalized;
            }

            currentState = SheepState.Fleeing;
            fleeTimer = fleeDuration;
            animator.Play(runForwardAnimation);
        }

        private void HandleFleeingState()
        {
            // Berputar cepat menghadap arah lari (lebih responsif daripada turn biasa, kesan panik)
            Quaternion targetRotation = Quaternion.LookRotation(targetDirection);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, fleeTurnSpeed * Time.deltaTime);

            // Tetap lari ke depan sambil berputar menyesuaikan arah
            transform.position += transform.forward * fleeSpeed * Time.deltaTime;

            fleeTimer -= Time.deltaTime;
            if (fleeTimer <= 0f)
            {
                // Selesai lari, balik ke wander normal
                EnterIdleState();
            }
        }

        // ---------- GROUND SNAPPING ----------
        private void SnapToGround()
        {
            Vector3 rayOrigin = transform.position + Vector3.up * groundCheckHeightOffset;

            if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, groundCheckDistance + groundCheckHeightOffset, groundLayers, QueryTriggerInteraction.Ignore))
            {
                Vector3 targetPosition = transform.position;
                targetPosition.y = hit.point.y;

                // Interpolasi halus supaya tidak "patah-patah" saat naik-turun bukit
                transform.position = Vector3.Lerp(transform.position, targetPosition, groundSnapSpeed * Time.deltaTime);
            }
            // Kalau raycast tidak kena tanah sama sekali (misal domba keluar area/jatuh ke jurang),
            // posisi dibiarkan apa adanya - tidak dipaksa jatuh terus supaya tidak "terbang mundur" aneh.
        }

        // ---------- HELPERS ----------
        private void PickNewWanderDirection()
        {
            float randomAngle = Random.Range(0f, 360f);
            targetDirection = Quaternion.Euler(0f, randomAngle, 0f) * Vector3.forward;
        }

        private void FaceTowardsTarget()
        {
            // Rotasi target dihitung, actual rotate dilakukan bertahap di HandleTurningState
        }

        private void StandUp()
        {
            animator.Play(standtositAnimation);
            currentState = SheepState.StandingUp;
            stateTimer = GetClipLength(standtositAnimation, 1.5f);
        }

        private float GetClipLength(string clipName, float fallback)
        {
            if (animator == null || animator.runtimeAnimatorController == null)
                return fallback;

            foreach (var clip in animator.runtimeAnimatorController.animationClips)
            {
                if (clip != null && clip.name == clipName)
                    return clip.length;
            }
            return fallback;
        }
    }
}