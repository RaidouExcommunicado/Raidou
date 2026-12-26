using UnityEngine;
using UnityEngine.Serialization;

namespace Raidou.Interaction
{
    /// <summary>Removes the gate once every lever matches the solution.</summary>
    public class LeverPuzzle : MonoBehaviour
    {
        private static readonly bool[] Solution = { true, false, true, true };

        [FormerlySerializedAs("leverSys")]
        [SerializeField] private Lever[] levers;
        [SerializeField] private GameObject gate;

        private void Update()
        {
            if (IsSolved())
            {
                Destroy(gate);
                enabled = false;
            }
        }

        private bool IsSolved()
        {
            for (int i = 0; i < Solution.Length; i++)
            {
                if (levers[i].IsPulled != Solution[i])
                {
                    return false;
                }
            }

            return true;
        }
    }
}
