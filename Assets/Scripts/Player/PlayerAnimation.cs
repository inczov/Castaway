using UnityEngine;

namespace Castaway.Player
{
    /// <summary>
    /// Drives the Quaternius pirate rig from CharacterController velocity.
    /// Idle, walk and run blend through an Animator state machine; the pirate
    /// also waves at the horizon after standing still for a while.
    /// </summary>
    public class PlayerAnimation : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private CharacterController controller;
        [SerializeField] private float idleWaveDelay = 9f;
        [SerializeField] private float waveCooldown = 22f;

        private float idleTimer;
        private float cooldownTimer;
        private bool hasWave;
        private bool hasDance;
        private bool hasPunch;

        private void Awake()
        {
            if (controller == null)
            {
                controller = GetComponent<CharacterController>();
            }
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                AnimatorControllerParameter[] parameters = animator.parameters;
                for (int i = 0; i < parameters.Length; i++)
                {
                    string name = parameters[i].name;
                    if (name == "Wave")
                    {
                        hasWave = true;
                    }
                    else if (name == "Dance")
                    {
                        hasDance = true;
                    }
                    else if (name == "Punch")
                    {
                        hasPunch = true;
                    }
                }
            }
        }

        private void Update()
        {
            if (animator == null)
            {
                return;
            }

            float planarSpeed = 0f;
            if (controller != null)
            {
                Vector3 velocity = controller.velocity;
                planarSpeed = new Vector2(velocity.x, velocity.z).magnitude;
            }

            animator.SetFloat("Speed", planarSpeed, 0.12f, Time.deltaTime);

            if (planarSpeed < 0.15f)
            {
                idleTimer += Time.deltaTime;
            }
            else
            {
                idleTimer = 0f;
            }

            if (Input.GetKeyDown(KeyCode.V) && cooldownTimer <= 0f && planarSpeed < 0.2f)
            {
                PlayRandomEmote();
                cooldownTimer = waveCooldown * 0.5f;
            }

            cooldownTimer -= Time.deltaTime;
            if (idleTimer > idleWaveDelay && cooldownTimer <= 0f)
            {
                PlayRandomEmote();
                idleTimer = 0f;
                cooldownTimer = waveCooldown;
            }
        }

        private void PlayRandomEmote()
        {
            int available = (hasWave ? 1 : 0) + (hasDance ? 1 : 0) + (hasPunch ? 1 : 0);
            if (available == 0)
            {
                return;
            }
            int choice = Random.Range(0, available);
            if (hasWave && choice == 0)
            {
                animator.SetTrigger("Wave");
            }
            else if (hasDance && (choice == 1 || !hasWave))
            {
                animator.SetTrigger("Dance");
            }
            else if (hasPunch)
            {
                animator.SetTrigger("Punch");
            }
        }
    }
}
