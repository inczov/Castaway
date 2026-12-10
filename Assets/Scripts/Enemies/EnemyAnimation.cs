using UnityEngine;

namespace Castaway.Enemies
{
    /// <summary>
    /// Feeds planar movement speed into the pirate animator so the fog shadow
    /// walks and idles instead of sliding around in its bind pose.
    /// </summary>
    public class EnemyAnimation : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private float speedSmoothing = 0.16f;

        private Vector3 lastPosition;

        private void Awake()
        {
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }
            lastPosition = transform.position;
        }

        private void Update()
        {
            if (animator == null)
            {
                return;
            }
            Vector3 delta = transform.position - lastPosition;
            delta.y = 0f;
            float speed = Time.deltaTime > 0.0001f ? delta.magnitude / Time.deltaTime : 0f;
            animator.SetFloat("Speed", speed, speedSmoothing, Time.deltaTime);
            lastPosition = transform.position;
        }
    }
}
