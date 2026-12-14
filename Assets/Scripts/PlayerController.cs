using System;
using System.Collections;
using System.ComponentModel.Design;
using System.Runtime.CompilerServices;
using System.Threading;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    // Debug.DrawRay(transform.position, Vector3.down * 1f, Color.red);

    public enum FacingDirection
    {
        left, right
    }
    [Header("Animation Stuff")]
    private Animator animator2D;

    [Header("AudioJungle")]//i know the way im doing sound is unoptimal but im feeling extra lazy rn
    public AudioSource AudioSource;
    public AudioClip jumpSound1;
    public AudioClip jumpSound2;
    public AudioClip jumpSound3;
    private int jumpAlternator = 3;
    public AudioClip gruntSound1;
    public AudioClip gruntSound2;
    public AudioClip gruntSound3;
    private int gruntAlternator = 3;
    public AudioClip jermaKartSound;
    public AudioClip AirDashRechargeSound;

    [Header("References")]
    //get access to input map
    public InputActionAsset InputActions;
    private InputAction moveAction;
    private InputAction jumpAction;
    private InputAction dashAction;
    private InputAction slideAction;
    private Rigidbody2D body2D;
    public Vector2 playerInput;

    [Header("Horizontal")]
    [SerializeField] private float maxSpeed = 5f;
    private float speedLimit = 9f;
    [SerializeField] private float accelerationTime = 0.25f;
    [SerializeField] private float deccelerationTime = 0.15f;

    [Header("Vertical")]
    public float apexHeight = 1f;
    public float apexTime = 0.2f;
    private float jStopWatch = 0;
    private float hasJumpedtracker = 2;

    [Header("Ground Checking")]
    public BoxCollider2D bCollider2D;
    public Vector2 groundCheckOffset = new(0f, -0.5f);
    public Vector2 groundCheckSize = new(0.5f, 0.1f);
    public LayerMask groundCheckMask;

    [Header("Dashing")]
    [SerializeField] private float dashVelocity = 15;
    private int dashCount = 2;
    [SerializeField] private int dashAmount = 2;
    private float dashCooldownTimer = 0;
    private bool isDashing = false;

    [Header("Sliding")]
    [SerializeField] private bool isSliding = false;
    [SerializeField] private float slideSpeed = 10f;

    [Header("Misc Movement")]
    private Vector2 velocity;
    private float acceleration;
    private float decceleration;

    private float gravity;
    private float jumpVelocity;
    private float terminalVelocity;
    private bool groundcheckDelay = false;

    private bool isGrounded = false;
    private bool isJumping = false;
    private bool canJump = true;

    private int bhopJump = 0;
    private int bhopSlide = 1;
    
    private FacingDirection facing = FacingDirection.right;

    private Keyboard keyboard;

    private void Awake()
    {
        moveAction = InputSystem.actions.FindAction("Move");
        jumpAction = InputSystem.actions.FindAction("Jump");
        dashAction = InputSystem.actions.FindAction("Crouch");
        slideAction = InputSystem.actions.FindAction("Sprint");

        animator2D = GetComponent<Animator>();
        body2D = GetComponent<Rigidbody2D>();
        bCollider2D = GetComponent<BoxCollider2D>();
    }

    void Start()
    {
        //turn on input map
        InputActions.FindActionMap("Player").Enable();

        //turn off gravity
        body2D.gravityScale = 0f;

        //calculate grounded acceleration
        acceleration = maxSpeed / accelerationTime; // a = delta V / delta T
        decceleration = maxSpeed / deccelerationTime;

        gravity = -1.985f * apexHeight / Mathf.Pow(apexTime, 1.985f);
        jumpVelocity = 1.985f * apexHeight / apexTime;
        terminalVelocity = gravity;

        //keyboard = Keyboard.current;
    }

    void Update()
    {
        Debug.Log("player velocity is " + velocity);
        /*if (groundcheckDelay == false) 
        {
            CheckForGround();
        }*/
        CheckForGround();

        playerInput = moveAction.ReadValue<Vector2>();

        //player press left
        if (playerInput.x == -1f && isSliding == false) 
        {
            facing = FacingDirection.left;
        }
        //player press right
        if (playerInput.x == 1f && isSliding == false) 
        {
            facing = FacingDirection.right;
        }

        //Jumping Stuff --------------------------------------------
        isJumpingStopwatch();
        if (jumpAction.WasPressedThisFrame() && canJump)
        {
            StartCoroutine(isGroundedDelay());

            hasJumpedtracker = 1;
            bhopJump++;
            isJumping = true;
            animator2D.SetBool("IsJumpingAnim", true);
            jumpAlternator++;
            if (jumpAlternator > 3) 
            {
                jumpAlternator = 1;
            }

            if (jumpAlternator == 1) 
            {
                AudioSource.clip = jumpSound1;
                AudioSource.Play();
            }
            else if (jumpAlternator == 2)
            {
                AudioSource.clip = jumpSound2;
                AudioSource.Play();
            }
            else if (jumpAlternator == 3)
            {
                AudioSource.clip = jumpSound3;
                AudioSource.Play();
            }

            StopCoroutine(isGroundedDelay());
            //StartCoroutine(growJumpHeight());
        }
        if (jumpAction.WasReleasedThisFrame()) 
        {
            isJumping = false;
            jStopWatch = 0;
            animator2D.SetBool("IsJumpingAnim", false);
           
        }
        //------------------------------------------------------

        //Dashing Stuff -------------------------------------------

        if (dashAction.WasPressedThisFrame() && dashAmount > 0 && !isGrounded) 
        {
            StartCoroutine(dashCoroutine());
            dashAmount -= 1;
            animator2D.SetBool("IsDashingAnim", true);
            //Debug.Log("player pressed dash");
        }
        if (dashAction.WasReleasedThisFrame()) 
        {
            if (isDashing == false)
            {
                StopCoroutine(dashCoroutine());
                animator2D.SetBool("IsDashingAnim", false);
                AudioSource.PlayOneShot(gruntSound1);
            }
        }
        if (isDashing == false && dashAmount < dashCount) 
        {
            dashCooldownTimer += Time.deltaTime;
            if (dashCooldownTimer > 3.5f) 
            {
                dashAmount += 1;
                dashCooldownTimer = 0;
                AudioSource.PlayOneShot(AirDashRechargeSound);
            }
            animator2D.SetBool("IsDashingAnim", false);
        }
        //------------------------------------------------------

        //Sliding Stuff --------------------------------------------
        if (slideAction.WasPressedThisFrame() && velocity.x >= (maxSpeed - 0.1) || slideAction.WasPressedThisFrame() && velocity.x <= (-maxSpeed + 0.1))
        {
            if (isGrounded) 
            {
                isSliding = true;
                startBhop = true;
                SlidingMethod();
                bhopSlide++;
                animator2D.SetBool("IsSlidingAnim", true);
                AudioSource.clip = jermaKartSound;
                AudioSource.Play();
            }
            //StartCoroutine(slideCoroutine());
            Debug.Log("player is sliding");
            
        }
        if (slideAction.WasReleasedThisFrame()) 
        {
            //StopCoroutine(slideCoroutine());
            isSliding = false;
            SlidingMethod();
            animator2D.SetBool("IsSlidingAnim", false);
            if (AudioSource.clip == jermaKartSound) 
            {
                AudioSource.Stop();
            }
            
        }
        bHop();
        
        //encourage players to slide hop

        //slideMethod();

        //----------------------------------------------------------

        // The input from the player needs to be determined and
        // then passed in the to the MovementUpdate which should
        // manage the actual movement of the character.

        MovementUpdate(playerInput);
        IsWalking();
        //Debug.Log("is grounded " + isGrounded);
    }

    private void isJumpingStopwatch() 
    {
        if (isJumping == true && jStopWatch < 0.25f)
        {
            jStopWatch += Time.deltaTime;
        }
        else if (isJumping == true && jStopWatch >= 0.25f)
        {
            isJumping = false;
            animator2D.SetBool("IsJumpingAnim", false);
        }
    }

    private float decayTimer = 0;
    private float graceTimer = 0;
    private bool startBhop = false;
    private void bHop() 
    {
        if (bhopSlide == (bhopJump))
        {
            if (maxSpeed < speedLimit && startBhop == true)
            {
                maxSpeed++;
            }
            if (startBhop == true) 
            {
                startBhop = false;
                graceTimer = 0;
                decayTimer = 0;
            }
        }
        else if (bhopSlide > (bhopJump + 1) || (bhopSlide + 1) < (bhopJump))
        {
            bhopSlide = 1;
            bhopJump = 0;
        }
        if (maxSpeed > 5)
        {
            graceTimer += Time.deltaTime;
            if (graceTimer >= 2.5f) 
            {
                decayTimer += 0.5f * Time.deltaTime;
            }
            maxSpeed -= decayTimer * 0.5f;
        }
        if (maxSpeed < 5) 
        {
            maxSpeed = 5;
        }
    }

    #region MoveGroundJump
    private void MovementUpdate(Vector2 playerInput)
    {
        if (playerInput.x != 0 && isDashing == false && isSliding == false)
        {
            if (isGrounded == true)
            {
                velocity.x += acceleration * playerInput.x * Time.deltaTime;
            }
            else 
            {
                //improve handling slightly in the air
                velocity.x += acceleration * 2 * playerInput.x * Time.deltaTime;
            }
            velocity.x = Mathf.Clamp(velocity.x, -maxSpeed, maxSpeed);
        }
        else
        {
            if (isSliding == false) 
            {
                velocity.x = Mathf.MoveTowards(velocity.x, 0, decceleration * Time.deltaTime);
            }
        }
        transform.position += Time.deltaTime * (Vector3)velocity;
    }

    private void FixedUpdate() 
    {

        if (!isGrounded && isJumping || groundcheckDelay)
        {
            if (isDashing == false)
            {
                velocity.y += gravity * Time.fixedDeltaTime;
                velocity.y = Mathf.Clamp(velocity.y, terminalVelocity, velocity.y);
                StartCoroutine(CoyoteTime());
                //canJump = false;
                StopCoroutine(CoyoteTime());
            }
        }
        else if (!isGrounded)
        {
            if (isDashing == false) 
            {
                velocity.y += (gravity/hasJumpedtracker) * Time.fixedDeltaTime;
                velocity.y = Mathf.Clamp(velocity.y, terminalVelocity, velocity.y);
                StartCoroutine(CoyoteTime());
            //canJump = false;
                StopCoroutine(CoyoteTime()); 
            }
        }
        else
        {
            if (isDashing == false)
            {
                velocity.y = 0;
                canJump = true;
                hasJumpedtracker = 1.5f;
            }
        }

        if (isJumping && isDashing == false)
        {
            velocity.y = jumpVelocity;
            canJump = false;
        }
        else if (isJumping == false && isGrounded == true && isDashing == false)
        {
            canJump = true;
        }
    }

    private void CheckForGround() 
    {
        isGrounded = Physics2D.OverlapBox
        (
            transform.position + (Vector3)groundCheckOffset,
            groundCheckSize,
            0,
            groundCheckMask
        );
    }

    public bool IsWalking()
    {
        return velocity.x != 0;
    }
    public bool IsGrounded()
    {
        return isGrounded;
        //return Physics2D.BoxCast(bCollider2D.bounds.center, bCollider2D.bounds.size, 0f, Vector3.down, 0.65f, groundCheckMask);
    }
    #endregion

    
    public FacingDirection GetFacingDirection()
    {
        return facing;
    }

    public void OnDrawGizmos() 
    {
        Gizmos.DrawWireCube(transform.position + (Vector3)groundCheckOffset, groundCheckSize);
    }

    IEnumerator CoyoteTime() 
    {
        //float timer = 0;

        yield return new WaitForSeconds(0.05f);
        canJump = false;

        //Debug.Log("This delays I hope I hope");
    }

    IEnumerator isGroundedDelay() 
    {
        groundcheckDelay = true;
        yield return new WaitForSeconds(0.1f);
        groundcheckDelay = false;
    }

    IEnumerator dashCoroutine()
    {
        isDashing = true;
        float timer = 0;
        while (timer < 0.15) 
        {
            //if player not pressing direction, default to last pressed direction
            if (playerInput == new Vector2(0, 0)) 
            {
                if (facing == FacingDirection.left) 
                {
                    velocity.x = -1 * dashVelocity;
                }
                if (facing == FacingDirection.right) 
                {
                    velocity.x = 1 * dashVelocity;
                }
            }
            else 
            {
                velocity = playerInput * dashVelocity;
            }
            
            timer += 1 * Time.deltaTime;
            //Debug.Log(timer);
            yield return null;
        }
        isDashing = false;
        //velocity = playerInput * dashVelocity;
    }

    IEnumerator slideAcceleration() 
    {
        float increase = 0;
        while(increase < 0.05)
        {
            if (facing == FacingDirection.left)
            {
                velocity.x = -1 * slideSpeed + maxSpeed - 5f;
            }
            if (facing == FacingDirection.right)
            {
                velocity.x = 1 * slideSpeed + maxSpeed - 5f;
            }
            increase += Time.deltaTime;
            yield return null;
        }
    }

    IEnumerator slideDecceleration() 
    {
        float decrease = 0;
        while (decrease < 3) 
        {
            velocity.x = Mathf.MoveTowards(velocity.x, 0, (12f - (maxSpeed/2)) * Time.deltaTime);
            decrease += Time.deltaTime;
            yield return null;
        }
    }

    IEnumerator slideCoroutine() 
    {
        yield return StartCoroutine(slideAcceleration());
        yield return StartCoroutine(slideDecceleration());
    }

    private void SlidingMethod() 
    {
        if (isSliding == true) 
        {
            StartCoroutine(slideCoroutine());
        }
        if (isSliding == false) 
        {
            StopCoroutine(slideCoroutine());
            StopCoroutine(slideAcceleration());
            StopCoroutine(slideDecceleration());
        }
    }
    /*private void slideMethod()
    {
        if (isSliding == true)
        {
            if (facing == FacingDirection.right)
            {
                velocity.x = Mathf.MoveTowards(velocity.x, slideSpeed, slideAcceleration * Time.deltaTime);
            }
            if (facing == FacingDirection.left)
            {
                velocity.x = Mathf.MoveTowards(velocity.x, -slideSpeed, slideAcceleration * Time.deltaTime);
            }

        }
    }*/

    //private void dashMethod()
    //{
      //  velocity = playerInput * dashVelocity;
    //}
}

//old grounded check stuff, keeping cuz may be useful in the future
/*if (IsGrounded())
        {
            //tdRigidBody.useGravity = true;
            if (jumpAction.IsPressed())
            {
                //do thing
                //JumpHandler(playerInput);
                //Debug.Log("Jumping my action");
            }
            //Vector2 playerInput = new (InputAction.ReadValue<TValue>, InputAction.GetAxisRaw("Vertical"));
        }
        else 
        {
            //yVelocity.y = Mathf.MoveTowards(yVelocity.x, -jumpSpeed, jDeccleration * Time.deltaTime);
            //transform.position += Time.deltaTime * (Vector3)yVelocity;
            Debug.Log(velocity);
        }*/

//old movement function stuff, keeping cuz may be useful in the future
//Debug.Log(playerInput.x);
//transform.Translate(playerInput * new Vector2(1f, 0f) * Time.deltaTime * acceleration * movementSpeed * Time.deltaTime);
//tdRigidBody.MovePosition(tdRigidBody.position + transform.playerInput.x)
//transform.Translate(playerInput * Time.deltaTime);
//velocity += Time.deltaTime * acceleration * playerInput;
//if ((hVelocity * playerInput.normalized) > 1f) { }
//Debug.Log(velocity);
//velocity = Vector2.ClampMagnitude(velocity, maxSpeed);
//IsWalking();
//hVelocity.x = Mathf.Clamp(hVelocity.x, -maxSpeed, maxSpeed);