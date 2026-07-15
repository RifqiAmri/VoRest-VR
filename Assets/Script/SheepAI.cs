using System.Collections;
using UnityEngine;

namespace Ursaanimation.CubicFarmAnimals
{
    [RequireComponent(typeof(Animator))]
    public class SheepAI : MonoBehaviour
    {
        [Header("Animation Names")]
        public string idleAnimation = "idle";
        public string walkAnimation = "walk_forward";
        public string runAnimation = "run_forward";
        public string turnLeftAnimation = "turn_90_L";
        public string turnRightAnimation = "turn_90_R";

        [Header("Movement")]
        public float walkSpeed = 1.2f;
        public float runSpeed = 2.5f;
        public float turnSpeed = 120f;

        [Header("Behaviour Time")]
        public float minIdleTime = 1f;
        public float maxIdleTime = 3f;

        public float minWalkTime = 2f;
        public float maxWalkTime = 5f;

        [Header("Obstacle")]
        public float obstacleDistance = 1.5f;
        public LayerMask obstacleLayer = ~0;

        private Animator animator;

        private void Start()
        {
            animator = GetComponent<Animator>();

            StartCoroutine(AIBehaviour());
        }

        IEnumerator AIBehaviour()
        {
            while (true)
            {
                //-----------------------------
                // IDLE
                //-----------------------------
                if (!string.IsNullOrEmpty(idleAnimation))
                    animator.Play(idleAnimation);

                yield return new WaitForSeconds(Random.Range(minIdleTime, maxIdleTime));

                //-----------------------------
                // RANDOM TURN
                //-----------------------------
                bool left = Random.value > 0.5f;

                if (left)
                    animator.Play(turnLeftAnimation);
                else
                    animator.Play(turnRightAnimation);

                float targetAngle = Random.Range(30f, 180f);
                float rotated = 0;

                while (rotated < targetAngle)
                {
                    float step = turnSpeed * Time.deltaTime;

                    transform.Rotate(0, left ? -step : step, 0);

                    rotated += step;

                    yield return null;
                }

                //-----------------------------
                // WALK / RUN
                //-----------------------------
                bool running = Random.value < 0.2f;

                float speed = running ? runSpeed : walkSpeed;

                animator.Play(running ? runAnimation : walkAnimation);

                float walkDuration = Random.Range(minWalkTime, maxWalkTime);

                float timer = 0;

                while (timer < walkDuration)
                {
                    if (Physics.Raycast(transform.position + Vector3.up * 0.3f,
                                        transform.forward,
                                        obstacleDistance,
                                        obstacleLayer))
                    {
                        break;
                    }

                    transform.Translate(Vector3.forward * speed * Time.deltaTime);

                    timer += Time.deltaTime;

                    yield return null;
                }
            }
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;

            Gizmos.DrawLine(
                transform.position + Vector3.up * 0.3f,
                transform.position + Vector3.up * 0.3f + transform.forward * obstacleDistance);
        }
#endif
    }
}