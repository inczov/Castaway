namespace Castaway.Raft
{
    /// <summary>
    /// Implemented by structures that keep extra state (chest contents,
    /// campfire fuel) which is serialised into the raft grid save file.
    /// </summary>
    public interface IStructureState
    {
        string CaptureState();
        void ApplyState(string state);
    }
}
