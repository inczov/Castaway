using Castaway.Enemies;
using UnityEngine;

namespace Castaway.Raft
{
    /// <summary>
    /// Runtime marker for a building placed on the raft grid. Owns its grid
    /// cell, health subscription and optional serialised state.
    /// </summary>
    public class RaftStructure : MonoBehaviour
    {
        [SerializeField] private HealthComponent health;

        public BuildingData Data { get; private set; }
        public RaftGridSystem Grid { get; private set; }
        public Vector2Int Cell { get; private set; }

        private void Awake()
        {
            if (health == null)
            {
                health = GetComponent<HealthComponent>();
            }
        }

        public void Initialize(BuildingData data, RaftGridSystem grid, Vector2Int cell)
        {
            Data = data;
            Grid = grid;
            Cell = cell;

            if (health == null)
            {
                health = GetComponent<HealthComponent>();
            }
            if (health != null)
            {
                health.OnDied -= HandleDied;
                health.OnDied += HandleDied;
            }
        }

        private void OnDestroy()
        {
            if (health != null)
            {
                health.OnDied -= HandleDied;
            }
        }

        private void HandleDied(HealthComponent source, GameObject killer)
        {
            if (Grid != null)
            {
                Grid.RemoveStructure(Cell);
            }
        }

        public virtual string CaptureState()
        {
            IStructureState provider = GetComponent<IStructureState>();
            return provider != null ? provider.CaptureState() : string.Empty;
        }

        public virtual void ApplyState(string state)
        {
            IStructureState provider = GetComponent<IStructureState>();
            if (provider != null && !string.IsNullOrEmpty(state))
            {
                provider.ApplyState(state);
            }
        }
    }
}
