using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

namespace EvolveGames
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("PlayerController")]
        [SerializeField] public Transform Camera;
        [SerializeField] public ItemChange Items;
        [SerializeField, Range(1, 10)] float walkingSpeed = 3.0f;
        [Range(0.1f, 5)] public float CroughSpeed = 1.0f;
        [SerializeField, Range(2, 20)] float RuningSpeed = 4.0f;
        [SerializeField, Range(0, 20)] float jumpSpeed = 6.0f;
        [SerializeField, Range(0.5f, 10)] float lookSpeed = 2.0f;
        [SerializeField, Range(10, 120)] float lookXLimit = 80.0f;
        [Space(20)]
        [Header("Advance")]
        [SerializeField] float RunningFOV = 65.0f;
        [SerializeField] float SpeedToFOV = 4.0f;
        [SerializeField] float CroughHeight = 1.0f;
        [SerializeField] float gravity = 20.0f;
        [SerializeField] float timeToRunning = 2.0f;
        [HideInInspector] public bool canMove = true;
        [HideInInspector] public bool CanRunning = true;
        [HideInInspector] public bool canWalk = true; // New boolean to control walking
        [SerializeField] public bool canJump = true; // New boolean to control jumping

        [Space(20)]
        [Header("Climbing")]
        [SerializeField] bool CanClimbing = true;
        [SerializeField, Range(1, 25)] float Speed = 2f;
        bool isClimbing = false;

        [Space(20)]
        [Header("HandsHide")]
        [SerializeField] bool CanHideDistanceWall = true;
        [SerializeField, Range(0.1f, 5)] float HideDistance = 1.5f;
        [SerializeField] int LayerMaskInt = 1;

        [Space(20)]
        [Header("Input")]
        [SerializeField] KeyCode CroughKey = KeyCode.LeftControl;

        [HideInInspector] public CharacterController characterController;
        [HideInInspector] public Vector3 moveDirection = Vector3.zero;
        public bool isCrough = false;
        float InstallCroughHeight;
        float rotationX = 0;
        [HideInInspector] public bool isRunning = false;
        Vector3 InstallCameraMovement;
        float InstallFOV;
        public Camera cam;
        public Camera wepCam;
        [HideInInspector] public bool Moving;
        [HideInInspector] public float vertical;
        [HideInInspector] public float horizontal;
        public float lookSensitivityX;
        public float lookSensitivityY;
        [HideInInspector] public float Lookvertical;
        [HideInInspector] public float Lookhorizontal;
        float RunningValue;
        float installGravity;
        bool WallDistance;
        [HideInInspector] public float WalkingValue;

        [SerializeField] AudioClip[] footstepSounds;
        [SerializeField] AudioSource audioSource;
        [SerializeField] float footstepInterval = 0.5f;
        [SerializeField] float sprintFootstepInterval = 0.3f;

        bool lastFootstepToggle = false;
        float accumulatedDistance = 0;
        [SerializeField] float minFootPitch = 0.95f;
        [SerializeField] float maxFootPitch = 1.05f;
        [SerializeField] float sprintMinFootPitch = 1.05f;
        [SerializeField] float sprintMaxFootPitch = 1.35f;
        Vector3 lastPosition;

        [SerializeField] AudioClip jumpSound;
        [SerializeField] float minJumpPitch = 0.9f;
        [SerializeField] float maxJumpPitch = 1.1f;

        [Header("Pushing")]
        [SerializeField] float pushForce = 5.0f;

        public Animator spongeBodyAnimator;

        public Vector3 PlayerVelocity { get; private set; }

        [HideInInspector] public float currentStamina;
        [SerializeField] public float maxStamina = 100f;   // maximum stamina
        [SerializeField] private float sprintDrain = 10f;   // stamina drain per second while sprinting
        [SerializeField] public float staminaRegen = 5f;   // stamina regen per second when not sprinting
        [SerializeField] private UnityEngine.UI.Slider staminaBar; // optional UI slider
        [SerializeField] private CanvasGroup staminaCanvasGroup;

        public AudioSource breathingAudioSource;
        private bool hasPlayedEmptyBreathing = false;

        private float currentTargetAlpha = 1f; // Initialize to default alpha



        void Start()
        {
            characterController = GetComponent<CharacterController>();
            if (Items == null && GetComponent<ItemChange>()) Items = GetComponent<ItemChange>();
            //cam = GetComponentInChildren<Camera>();
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            InstallCroughHeight = characterController.height;
            InstallCameraMovement = Camera.localPosition;
            InstallFOV = cam.fieldOfView;
            RunningValue = RuningSpeed;
            installGravity = gravity;
            WalkingValue = walkingSpeed;
            lastPosition = transform.position;

            currentStamina = maxStamina;

            if (staminaBar != null)
            {
                staminaBar.maxValue = maxStamina;
                staminaBar.value = maxStamina;
            }

            if (SettingsManager.Instance != null)
            {
                lookSensitivityX = SettingsManager.Instance.GetMouseSensitivityX();
                lookSensitivityY = SettingsManager.Instance.GetMouseSensitivityY();
            }
            else
            {
                lookSensitivityX = 1.0f;
                lookSensitivityY = 1.0f;
            }
        }

        void Update()
        {
            if (GameManager.gameover || PauseManager.GameIsPaused)
            {
                audioSource.Stop();
                breathingAudioSource.Stop();
                return;
            }
                

            RaycastHit CroughCheck;
            RaycastHit ObjectCheck;

            if (!characterController.isGrounded && !isClimbing)
            {
                moveDirection.y -= gravity * Time.deltaTime;
            }
            Vector3 forward = transform.TransformDirection(Vector3.forward);
            Vector3 right = transform.TransformDirection(Vector3.right);

            if (isCrough && CanRunning && Input.GetKey(KeyCode.LeftShift))
            {
                // Uncrouch the player when they start sprinting
                isCrough = false;
                characterController.height = InstallCroughHeight;
                WalkingValue = walkingSpeed;
            }

            // Decide if the player WANTS to run
            bool wantsToRun = Input.GetKey(KeyCode.LeftShift);
            // But only if they have > 0 stamina
            if (wantsToRun && currentStamina > 0.1f)
                isRunning = CanRunning; // from your existing logic
            else
                isRunning = false;

            // Drain or regen
            if (isRunning && Moving && characterController.isGrounded)
            {
                currentStamina -= sprintDrain * Time.deltaTime;
                if (currentStamina < 0f)
                    currentStamina = 0f;
            }
            else
            {
                currentStamina += staminaRegen * Time.deltaTime;
                if (currentStamina > maxStamina)
                    currentStamina = maxStamina;
            }

        // 1) If stamina is basically zero and we haven't played the empty-breathing clip yet:
        if (currentStamina <= 0.01f)
        {
            isRunning = false;

            if (!hasPlayedEmptyBreathing)
            {
                hasPlayedEmptyBreathing = true;

                // Play the sfx_pnormalbreathing if not null
                if (breathingAudioSource != null)
                {
                    // We can call an AudioManager or direct call:
                    AudioManager.Instance.PlaySFXOneShotFromSource("sfx_pnormalbreathing", breathingAudioSource, 1.0f);
                }
                else
                {
                    Debug.LogWarning("[PlayerController] BreathingAudioSource is null or sfx not found.");
                }
            }
        }
        else
        {
            // 2) If stamina is above 0.01 => we can reset the boolean so it can play again next time
            if (hasPlayedEmptyBreathing && currentStamina > 5f) 
            {
                // e.g. wait until stamina is > 5 so it won't spam
                hasPlayedEmptyBreathing = false;
            }
        }


        float desiredAlpha;

            if (Mathf.Approximately(currentStamina, maxStamina))
            {
                desiredAlpha = 0f;
            }
            else
            {
                if (isRunning)
                {
                    desiredAlpha = 1f;
                }
                else
                {
                    desiredAlpha = 0.3f;
                }
            }

            // Only trigger tween if desired alpha is different
            if (!Mathf.Approximately(currentTargetAlpha, desiredAlpha))
            {
                staminaCanvasGroup.DOFade(desiredAlpha, 0.3f);
                currentTargetAlpha = desiredAlpha;
            }

            // Update slider value
            if (staminaBar != null) 
                staminaBar.value = currentStamina;




            vertical = canMove && canWalk ? (isRunning ? RunningValue : WalkingValue) * Input.GetAxis("Vertical") : 0;
            horizontal = canMove && canWalk ? (isRunning ? RunningValue : WalkingValue) * Input.GetAxis("Horizontal") : 0;
            if (isRunning) RunningValue = Mathf.Lerp(RunningValue, RuningSpeed, timeToRunning * Time.deltaTime);
            else RunningValue = WalkingValue;
            float movementDirectionY = moveDirection.y;

            // Normalize the movement direction
            Vector3 moveDir = (forward * vertical) + (right * horizontal);
            if (moveDir.magnitude > 1)
            {
                moveDir.Normalize();
                moveDir *= (isRunning ? RunningValue : WalkingValue);
            }
            moveDirection = moveDir;

            if (Input.GetButton("Jump") && canMove && canWalk && canJump && characterController.isGrounded && !isClimbing)
            {
                moveDirection.y = jumpSpeed;
                PlayJumpSound();
            }
            else
            {
                moveDirection.y = movementDirectionY;
            }
            if (characterController.enabled)
            {
                characterController.Move(moveDirection * Time.deltaTime);
                Moving = horizontal < 0 || vertical < 0 || horizontal > 0 || vertical > 0 ? true : false;
            }
            // Calculate player velocity
            PlayerVelocity = (transform.position - lastPosition) / Time.deltaTime;
            // lastPosition = transform.position;

            if (Cursor.lockState == CursorLockMode.Locked && canMove)
            {
                // Apply sensitivity to camera movement
                Lookvertical = -Input.GetAxis("Mouse Y") * lookSensitivityY;
                Lookhorizontal = Input.GetAxis("Mouse X") * lookSensitivityX;

                rotationX += Lookvertical * lookSpeed;
                rotationX = Mathf.Clamp(rotationX, -lookXLimit, lookXLimit);
                Camera.transform.localRotation = Quaternion.Euler(rotationX, 0, 0);
                transform.rotation *= Quaternion.Euler(0, Lookhorizontal * lookSpeed, 0);

                if (isRunning && Moving) 
                {
                    cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, RunningFOV, SpeedToFOV * Time.deltaTime);
                    wepCam.fieldOfView = Mathf.Lerp(wepCam.fieldOfView, RunningFOV, SpeedToFOV * Time.deltaTime);
                }
                else 
                {
                    cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, InstallFOV, SpeedToFOV * Time.deltaTime);
                    wepCam.fieldOfView = Mathf.Lerp(wepCam.fieldOfView, InstallFOV, SpeedToFOV * Time.deltaTime);
                }
            }

            if (Input.GetKeyDown(CroughKey))
            {
                isCrough = !isCrough;
            }

            if (isCrough)
            {
                float Height = Mathf.Lerp(characterController.height, CroughHeight, 5 * Time.deltaTime);
                characterController.height = Height;
                WalkingValue = Mathf.Lerp(WalkingValue, CroughSpeed, 6 * Time.deltaTime);
            }
            else if (!Physics.Raycast(GetComponentInChildren<Camera>().transform.position, transform.TransformDirection(Vector3.up), out CroughCheck, 0.8f, 1))
            {
                if (characterController.height != InstallCroughHeight)
                {
                    float Height = Mathf.Lerp(characterController.height, InstallCroughHeight, 6 * Time.deltaTime);
                    characterController.height = Height;
                    WalkingValue = Mathf.Lerp(WalkingValue, walkingSpeed, 4 * Time.deltaTime);
                }
            }

            if (WallDistance != Physics.Raycast(GetComponentInChildren<Camera>().transform.position, transform.TransformDirection(Vector3.forward), out ObjectCheck, HideDistance, LayerMaskInt) && CanHideDistanceWall)
            {
                WallDistance = Physics.Raycast(GetComponentInChildren<Camera>().transform.position, transform.TransformDirection(Vector3.forward), out ObjectCheck, HideDistance, LayerMaskInt);
                Items.ani.SetBool("Hide", WallDistance);
                Items.DefiniteHide = WallDistance;
            }

            HandleFootsteps();

            float speed = new Vector3(characterController.velocity.x, 0, characterController.velocity.z).magnitude;
            spongeBodyAnimator.SetFloat("Speed", speed);
        }

        void HandleFootsteps()
        {
            if (Moving && characterController.isGrounded)
            {
                accumulatedDistance += (transform.position - lastPosition).magnitude;

                float currentInterval = isRunning ? sprintFootstepInterval : footstepInterval;

                if (accumulatedDistance >= currentInterval)
                {
                    PlayFootstepSound();
                    accumulatedDistance = 0;
                }
            }
            lastPosition = transform.position;
        }


        void PlayFootstepSound()
        {
            if (footstepSounds.Length == 2 && audioSource != null)
            {
                int clipIndex = lastFootstepToggle ? 1 : 0;
                lastFootstepToggle = !lastFootstepToggle;

                if (isRunning)
                {
                    audioSource.pitch = Random.Range(sprintMinFootPitch, sprintMaxFootPitch);
                }
                else
                {
                    audioSource.pitch = Random.Range(minFootPitch, maxFootPitch);
                }

                audioSource.PlayOneShot(footstepSounds[clipIndex]);
            }
        }

        void PlayJumpSound()
        {
            if (audioSource != null && jumpSound != null)
            {
                audioSource.pitch = Random.Range(minJumpPitch, maxJumpPitch);
                audioSource.PlayOneShot(jumpSound);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.tag == "Ladder" && CanClimbing)
            {
                CanRunning = false;
                isClimbing = true;
                WalkingValue /= 2;
                Items.Hide(true);
            }
        }
        private void OnTriggerStay(Collider other)
        {
            if (other.tag == "Ladder" && CanClimbing)
            {
                moveDirection = new Vector3(0, Input.GetAxis("Vertical") * Speed * (-Camera.localRotation.x / 1.7f), 0);
            }
        }
        private void OnTriggerExit(Collider other)
        {
            if (other.tag == "Ladder" && CanClimbing)
            {
                CanRunning = true;
                isClimbing = false;
                WalkingValue *= 2;
                Items.ani.SetBool("Hide", false);
                Items.Hide(false);
            }
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            // Check if the hit object has a Rigidbody and is not kinematic
            Rigidbody body = hit.collider.attachedRigidbody;

            if (body != null && !body.isKinematic)
            {
                // Calculate push direction from the player to the hit object
                Vector3 pushDirection = new Vector3(hit.moveDirection.x, 0, hit.moveDirection.z);

                // Apply the push force
                body.AddForce(pushDirection * pushForce, ForceMode.Impulse);
            }

            // Prevent the player from getting stuck by modifying the movement direction to slide along the surface
            if (characterController.isGrounded)
            {
                // Calculate the sliding direction
                Vector3 slideDirection = Vector3.ProjectOnPlane(moveDirection, hit.normal);

                // Update moveDirection to slide along the surface
                moveDirection.x = slideDirection.x;
                moveDirection.z = slideDirection.z;
            }
        }


        public void DisableMovement()
        {
            canMove = false;
            canWalk = false;
        }

        public void EnableMovement()
        {
            canMove = true;
            canWalk = true;
        }

        public void DisableJumping()
        {
            canJump = false;
        }

        public void EnableJumping()
        {
            canJump = true;
        }
    }
}