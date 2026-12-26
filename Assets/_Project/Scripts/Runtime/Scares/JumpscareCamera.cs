using System.Collections;
using Raidou.Core;
using Raidou.Player;
using Raidou.Visuals;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Raidou.Scares
{
    /// <summary>
    /// Shoves an enemy's face right into the camera: when it catches the player, or as a scare of its own.
    /// Levels without one go straight to the game over screen.
    /// </summary>
    [DefaultExecutionOrder(1000)] // After the camera and the creature's bones have moved.
    public class JumpscareCamera : MonoBehaviour
    {
        private const float LungeTime = 0.1f;
        private const float StartDistance = 3.5f;
        private const float StartDrop = 0.8f;
        private const float ShakeSpeed = 31f;

        private static JumpscareCamera instance;

        [SerializeField] private Light faceLight;
        [Tooltip("Plays the scream at full volume, wherever the enemy is.")]
        [SerializeField] private AudioSource screamSource;
        [Tooltip("How long the face fills the screen before the game over screen.")]
        [SerializeField] private float killTime = 1.4f;
        [Tooltip("How much of the screen's height the face takes up.")]
        [SerializeField] private float screenFill = 1.05f;

        private JumpscareFace shown;
        private float shownTime;

        /// <summary>True from the moment the player is caught until the game over screen.</summary>
        public static bool IsPlayerCaught { get; private set; }

        private void Awake()
        {
            instance = this;
            IsPlayerCaught = false;
            faceLight.enabled = false;
        }

        private void OnDestroy()
        {
            IsPlayerCaught = false;
        }

        private void LateUpdate()
        {
            if (shown != null)
            {
                shownTime += Time.deltaTime;
                Place(shown);
            }
        }

        /// <summary>Ends the game with this enemy's face in the camera.</summary>
        public static void CatchPlayer(JumpscareFace face)
        {
            if (IsPlayerCaught)
            {
                return;
            }

            if (instance == null || face == null)
            {
                SceneManager.LoadScene(SceneNames.GameOver);
                return;
            }

            IsPlayerCaught = true;
            instance.StartCoroutine(instance.Kill(face));
        }

        public void Show(JumpscareFace face)
        {
            shown = face;
            shownTime = 0f;
            faceLight.enabled = true;
            screamSource.PlayOneShot(face.Scream);

            if (face.Rig != null)
            {
                face.Rig.JawOpen = 1f;
                face.Rig.Reach = face.ReachesOut ? 1f : 0f;
                face.Rig.Raise = 0f;
                face.Rig.LookTarget = null;
            }
        }

        public void Hide()
        {
            shown = null;
            faceLight.enabled = false;
        }

        private IEnumerator Kill(JumpscareFace face)
        {
            GameObject.FindGameObjectWithTag(GameTags.Player).GetComponent<PlayerController>().enabled = false;
            Freeze(face);
            Show(face);
            CameraShake.Shake(1f);

            yield return new WaitForSeconds(killTime);
            SceneManager.LoadScene(SceneNames.GameOver);
        }

        /// <summary>Hands the enemy over to the camera: nothing else may move it any more.</summary>
        private static void Freeze(JumpscareFace face)
        {
            foreach (MonoBehaviour script in face.GetComponents<MonoBehaviour>())
            {
                script.StopAllCoroutines();
                script.enabled = script == face;
            }

            foreach (Collider shape in face.GetComponentsInChildren<Collider>())
            {
                shape.enabled = false;
            }

            if (face.TryGetComponent(out NavMeshAgent agent))
            {
                agent.enabled = false;
            }

            if (face.TryGetComponent(out Rigidbody body))
            {
                body.isKinematic = true;
            }
        }

        private void Place(JumpscareFace face)
        {
            Transform view = Camera.main.transform;
            float halfHeight = Mathf.Tan(Camera.main.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float near = face.Size / (2f * halfHeight * screenFill);

            float lunge = Mathf.Clamp01(shownTime / LungeTime);
            lunge = 1f - (1f - lunge) * (1f - lunge);
            float distance = near * Mathf.Lerp(StartDistance, 1f, lunge) * (1f - 0.12f * Mathf.Clamp01(shownTime));
            float drop = face.Size * StartDrop * (1f - lunge);

            Vector3 rattle = new Vector3(Rattle(0f), Rattle(5f), 0f) * (face.Size * 0.05f);
            Vector3 target = view.position + view.forward * distance + view.rotation * (rattle + Vector3.down * drop);

            Transform enemy = face.transform;
            enemy.rotation = Quaternion.LookRotation(-view.forward, view.up) * Quaternion.Euler(0f, 0f, Rattle(9f) * 5f);
            enemy.position += target - face.Center;

            Vector3 lightOffset = new Vector3(-0.35f, 0.3f, 0f) * near;
            faceLight.transform.position = view.position + view.forward * (distance * 0.35f) + view.rotation * lightOffset;
            faceLight.range = near * 5f;
        }

        private static float Rattle(float seed)
        {
            return Mathf.PerlinNoise(Time.time * ShakeSpeed, seed) * 2f - 1f;
        }
    }
}
