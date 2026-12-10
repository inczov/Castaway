using System;
using UnityEngine;

namespace Castaway.World
{
    /// <summary>
    /// Bobbing ocean debris that the auto-net can catch.
    /// </summary>
    public class FloatingDebris : MonoBehaviour
    {
        [SerializeField] private float bobAmplitude = 0.18f;
        [SerializeField] private float bobSpeed = 1.4f;
        [SerializeField] private float rotationSpeed = 25f;

        public event Action<FloatingDebris> Caught;

        private float baseY;
        private float phase;
        private bool caught;

        public bool IsCaught
        {
            get { return caught; }
        }

        private void OnEnable()
        {
            baseY = transform.position.y;
            phase = UnityEngine.Random.Range(0f, 10f);
            caught = false;
        }

        private void Update()
        {
            if (caught)
            {
                return;
            }
            float y = baseY + Mathf.Sin(Time.time * bobSpeed + phase) * bobAmplitude;
            transform.position = new Vector3(transform.position.x, y, transform.position.z);
            transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.World);
        }

        public void Catch()
        {
            if (caught)
            {
                return;
            }
            caught = true;
            if (Caught != null)
            {
                Caught(this);
            }
        }

        public void ResetDebris()
        {
            caught = false;
            baseY = transform.position.y;
        }
    }
}
