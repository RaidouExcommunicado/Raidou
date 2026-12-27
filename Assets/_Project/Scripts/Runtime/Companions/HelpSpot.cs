using System.Collections;
using System.Collections.Generic;
using Raidou.Player;
using UnityEngine;

namespace Raidou.Companions
{
    /// <summary>A place where the player cannot get on alone. The companion goes there by themself and helps.</summary>
    public abstract class HelpSpot : MonoBehaviour
    {
        private const float SameFloor = 5f;
        private const float LeaveFactor = 1.5f;

        private static readonly List<HelpSpot> Spots = new List<HelpSpot>();

        [Tooltip("The companion comes to help when the player is this close, in units.")]
        [SerializeField] private float noticeDistance = 20f;
        [Tooltip("Shown the first time the companion is ready to help. Leave empty for none.")]
        [SerializeField] private string message;

        private bool isExplained;

        /// <summary>True once nobody needs help here any more.</summary>
        public bool IsDone { get; protected set; }

        protected virtual void OnEnable()
        {
            Spots.Add(this);
        }

        protected virtual void OnDisable()
        {
            Spots.Remove(this);
        }

        /// <summary>The place that needs the companion now, or null.</summary>
        public static HelpSpot FindWanted(Companion companion)
        {
            foreach (HelpSpot spot in Spots)
            {
                if (!spot.IsDone && spot.IsWanted(companion))
                {
                    return spot;
                }
            }

            return null;
        }

        /// <summary>Everything the companion does here, from walking up to it until they follow the player again.</summary>
        public abstract IEnumerator Help(Companion companion);

        protected virtual bool IsWanted(Companion companion)
        {
            bool isOnSameFloor = Mathf.Abs(companion.transform.position.y - transform.position.y) < SameFloor;
            return isOnSameFloor && IsPlayerNear(companion, 1f);
        }

        /// <summary>True once the player has clearly gone somewhere else.</summary>
        protected bool HasLeft(Companion companion)
        {
            return !IsPlayerNear(companion, LeaveFactor);
        }

        protected void Explain(Companion companion)
        {
            if (!isExplained && !string.IsNullOrEmpty(message))
            {
                isExplained = true;
                companion.Player.GetComponent<Items.Inventory>().Notify(message);
            }
        }

        private bool IsPlayerNear(Companion companion, float factor)
        {
            Vector3 gap = companion.Player.transform.position - transform.position;
            return Mathf.Abs(gap.y) < SameFloor * factor && new Vector2(gap.x, gap.z).magnitude < noticeDistance * factor;
        }
    }
}
