using UnityEngine;

namespace EvolveGames
{
    [RequireComponent(typeof(PlayerController))]
    public class PlayerSoundEmitter : MonoBehaviour
    {
        private PlayerController playerController;

        [Header("Sound Settings")]
        public float walkSoundRadius = 5f;
        public float walkAlertLevel = 1f;
        public float runSoundRadius = 10f;
        public float runAlertLevel = 2f;
        public float crouchSoundRadius = 2f;
        public float crouchAlertLevel = 0.5f;

        [SerializeField] private float soundEmitInterval = 0.5f; // Interval between sound emissions
        private float nextSoundEmitTime = 0f;
        private PlayerHide playerHide;
        public PowerOutageEventManager PowerOutageEventManager;

        void Start()
        {
            playerController = GetComponent<PlayerController>();
            playerHide = GetComponent<PlayerHide>();
        }

        void Update()
        {
            if (playerHide.IsHidden)
                return;

            if (Time.time >= nextSoundEmitTime)
            {
                GenerateMovementSound();
                nextSoundEmitTime = Time.time + soundEmitInterval;
            }
        }

        void GenerateMovementSound()
        {
            if (playerController.characterController.isGrounded)
            {
                if (playerController.isRunning)
                {
                    float radius = runSoundRadius;
                    if (PowerOutageEventManager.isPowerOutageActive) 
                        radius *= 1.5f;  // double during outage
                    SoundEventSystem.Instance.GenerateSound(transform.position, radius, runAlertLevel);
                }
                else if (playerController.isCrough)
                {
                    // Crouching
                    SoundEventSystem.Instance.GenerateSound(transform.position, crouchSoundRadius, crouchAlertLevel);
                }
                else if (playerController.Moving)
                {
                    float radius = walkSoundRadius;
                    if (PowerOutageEventManager.isPowerOutageActive) 
                        radius *= 1.1f;  // double during outage
                    SoundEventSystem.Instance.GenerateSound(transform.position, radius, walkAlertLevel);
                }
            }
        }
    }
}
