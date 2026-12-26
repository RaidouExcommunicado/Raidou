using System.Collections;
using Raidou.Core;
using Raidou.Enemies;
using Raidou.Interaction;
using Raidou.Visuals;
using UnityEngine;
using UnityEngine.Serialization;

namespace Raidou.Scares
{
    /// <summary>
    /// Directs the last part of the lower bunker: the Warden wakes up, has to be tricked into breaking the barricade,
    /// gives chase, takes a shortcut to get ahead of the player, and is finally shut out.
    /// </summary>
    public class WardenEncounter : MonoBehaviour
    {
        private const float ShutterReach = 4.5f;

        [SerializeField, FormerlySerializedAs("butcher")] private WardenAI warden;
        [SerializeField] private JumpscareCamera jumpscareCamera;
        [SerializeField] private AudioSource music;
        [SerializeField] private float musicVolume = 0.55f;

        [Header("Waking up")]
        [Tooltip("The covered shape on the workbench that turns out to be the Warden.")]
        [SerializeField] private GameObject sheet;
        [SerializeField] private SlidingDoor entrance;
        [SerializeField] private Light[] calmLights;
        [SerializeField] private Light[] dangerLights;
        [SerializeField] private Transform fightStart;
        [SerializeField] private float darkTime = 2.6f;
        [SerializeField] private float faceTime = 0.95f;

        [Header("Chase")]
        [SerializeField] private Breakable barricade;
        [Tooltip("Where the chase begins when the player retries from the barricade.")]
        [SerializeField] private Transform chaseStart;
        [SerializeField] private float headStart = 1.6f;

        [Header("Shortcut")]
        [SerializeField] private SlidingDoor shutterBehind;
        [SerializeField] private SlidingDoor doorAhead;
        [SerializeField] private float bangingTime = 3.2f;
        [SerializeField] private Breakable shortcutWall;
        [SerializeField] private Transform shortcutExit;

        [Header("Way out")]
        [SerializeField] private SlidingDoor lastShutter;
        [SerializeField] private float lastBangingTime = 4.2f;

        [Header("Sound")]
        [SerializeField] private AudioClip powerCut;
        [SerializeField] private AudioClip heartbeat;
        [SerializeField] private AudioClip pounding;
        [SerializeField] private AudioClip sting;

        private float musicTarget;
        private bool hasAwoken;

        private void Awake()
        {
            SetLights(dangerLights, false);
            music.volume = 0f;
        }

        private void Start()
        {
            // A checkpoint may already have put the chase in progress.
            if (!hasAwoken)
            {
                warden.Hide();
            }
        }

        private void Update()
        {
            bool isCaught = JumpscareCamera.IsPlayerCaught;
            music.volume = Mathf.MoveTowards(music.volume, isCaught ? 0f : musicTarget, Time.deltaTime * (isCaught ? 4f : 0.8f));
        }

        /// <summary>The player has walked past the table.</summary>
        public void WakeUp()
        {
            if (!hasAwoken)
            {
                hasAwoken = true;
                StartCoroutine(WakeUpRoutine());
            }
        }

        /// <summary>Starts the chase again for a player who retries from the barricade.</summary>
        public void RestoreChase()
        {
            hasAwoken = true;
            sheet.SetActive(false);
            barricade.RemoveSilently();
            SetLights(calmLights, false);
            SetLights(dangerLights, true);
            StartCoroutine(RestoreChaseRoutine());
        }

        /// <summary>The player has left the workshop or slipped past the Warden.</summary>
        public void BeginChase()
        {
            warden.Chase();
        }

        /// <summary>The player has pulled the switch that drops the shutter behind them.</summary>
        public void SealCorridor()
        {
            shutterBehind.Close();
            doorAhead.Open();
            StartCoroutine(FindShortcut());
        }

        /// <summary>The player has walked into the storeroom, and the Warden is on the other side of its wall.</summary>
        public void BurstThroughWall()
        {
            if (!warden.IsActive)
            {
                StartCoroutine(BurstThroughWallRoutine());
            }
        }

        public void LowerLastShutter()
        {
            lastShutter.CloseToGap();
        }

        /// <summary>The player is through. The shutter comes down for good.</summary>
        public void ShutOut()
        {
            lastShutter.Close();
            StartCoroutine(GiveUp());
        }

        private IEnumerator WakeUpRoutine()
        {
            entrance.Close();
            yield return new WaitForSeconds(0.9f);

            Sound.Play(powerCut, transform.position);
            SetLights(calmLights, false);
            sheet.SetActive(false);

            const int beats = 3;
            for (int i = 0; i < beats; i++)
            {
                yield return new WaitForSeconds(darkTime / beats);
                Sound.Play(heartbeat, Camera.main.transform.position);
            }

            warden.Appear(fightStart);
            jumpscareCamera.Show(warden.GetComponent<JumpscareFace>());
            CameraShake.Shake(1f);
            yield return new WaitForSeconds(faceTime);
            jumpscareCamera.Hide();

            warden.Appear(fightStart);
            SetLights(dangerLights, true);
            SetMusic(true);
            warden.Roar();
            yield return new WaitForSeconds(1.3f);
            warden.Hunt();
        }

        private IEnumerator RestoreChaseRoutine()
        {
            warden.Appear(chaseStart);
            SetMusic(true);
            yield return new WaitForSeconds(headStart * 0.4f);
            warden.Roar();
            yield return new WaitForSeconds(headStart * 0.6f);
            warden.Chase();
        }

        private IEnumerator FindShortcut()
        {
            yield return new WaitUntil(() => shutterBehind.IsClosed);
            float past = warden.transform.position.x - shutterBehind.transform.position.x;
            if (past > ShutterReach)
            {
                yield break; // It slipped under before the shutter came down, so the chase goes on.
            }

            if (past > -ShutterReach)
            {
                warden.KnockBack(warden.transform.position + Vector3.left * (past + ShutterReach));
            }

            yield return new WaitForSeconds(bangingTime);
            if (JumpscareCamera.IsPlayerCaught)
            {
                yield break;
            }

            // Sudden silence. It has not given up.
            warden.Hide();
            SetMusic(false);
        }

        private IEnumerator BurstThroughWallRoutine()
        {
            for (int i = 0; i < 3; i++)
            {
                Sound.Play(pounding, shortcutWall.transform.position, 0.6f + 0.2f * i);
                CameraShake.Shake(0.3f + 0.12f * i);
                yield return new WaitForSeconds(0.42f);
            }

            warden.Appear(shortcutExit);
            shortcutWall.Hit(shortcutExit.forward);
            Sound.Play(sting, Camera.main.transform.position);
            CameraShake.Shake(1f);
            SetMusic(true);
            warden.Roar();
            yield return new WaitForSeconds(0.7f);
            warden.Hunt();
        }

        private IEnumerator GiveUp()
        {
            SetMusic(false);
            yield return new WaitForSeconds(lastBangingTime);
            warden.Hide();
        }

        private void SetMusic(bool isOn)
        {
            musicTarget = isOn ? musicVolume : 0f;
            if (isOn && !music.isPlaying)
            {
                music.Play();
            }
        }

        private static void SetLights(Light[] lights, bool isOn)
        {
            foreach (Light item in lights)
            {
                item.gameObject.SetActive(isOn);
            }
        }
    }
}
