using UnityEngine;
using UnityEngine.Events;

namespace Raidou.Core
{
    /// <summary>Runs an event once it has been counted up enough times, for example when every breaker is on.</summary>
    public class EventCounter : MonoBehaviour
    {
        [SerializeField] private int needed = 2;
        [SerializeField] private UnityEvent onComplete;

        private int count;

        public void Add()
        {
            count++;
            if (count == needed)
            {
                onComplete.Invoke();
            }
        }
    }
}
