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
                    // Running
                    SoundEventSystem.Instance.GenerateSound(transform.position, runSoundRadius, runAlertLevel);
                }
                else if (playerController.isCrough)
                {
                    // Crouching
                    SoundEventSystem.Instance.GenerateSound(transform.position, crouchSoundRadius, crouchAlertLevel);
                }
                else if (playerController.Moving)
                {
                    // Walking
                    SoundEventSystem.Instance.GenerateSound(transform.position, walkSoundRadius, walkAlertLevel);
                }
            }
        }
    }
}
