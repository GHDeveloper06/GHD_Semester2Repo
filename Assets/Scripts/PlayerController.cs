using System;
using System.Collections;
using System.ComponentModel.Design;
using System.Runtime.CompilerServices;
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
    [SerializeField] private float maxSpeed = 6f;
    public float accelerationTime = 0.25f;
    public float deccelerationTime = 0.15f;

    [Header("Vertical")]
    public float apexHeight = 1f;
    public float apexTime = 0.2f;
    private float jStopWatch = 0;

    [Header("Ground Checking")]
    public BoxCollider2D bCollider2D;
    public Vector2 groundCheckOffset = new(0f, -0.5f);
    public Vector2 groundCheckSize = new(0.5f, 0.1f);
    public LayerMask groundCheckMask;

    [Header("Dashing")]
    public float dashVelocity;
    private int dashCount = 2;
    [SerializeField] private int dashAmount = 2;
    private float dashCooldownTimer = 0;
    private bool isDashing = false;

    [Header("Sliding")]
    private float slideAcceleration;
    private float slideSpeedtime = 0.12f;

    private float slideDecceleration;
    private float slideSlowtime = 0.4f;

    private bool isSliding = false;
    public float slideSpeed = 8f;
    private bool slideCancelWindow = false;

    private float sStopWatch = 0;
    private float slideCancelDuration = 0.5f;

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
    
    private FacingDirection facing = FacingDirection.right;

    private Keyboard keyboard;

    private void Awake()
    {
        moveAction = InputSystem.actions.FindAction("Move");
        jumpAction = InputSystem.actions.FindAction("Jump");
        dashAction = InputSystem.actions.FindAction("Sprint");
        slideAction = InputSystem.actions.FindAction("Crouch");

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

        //calculate slide acceleration
        slideAcceleration = slideSpeed / slideSpeedtime;
        slideDecceleration = slideSpeed / slideSlowtime;


        gravity = -1.985f * apexHeight / Mathf.Pow(apexTime, 1.985f);
        jumpVelocity = 1.985f * apexHeight / apexTime;
        terminalVelocity = gravity;

        keyboard = Keyboard.current;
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
        if (playerInput.x == -1f) 
        {
            facing = FacingDirection.left;
        }
        //player press right
        if (playerInput.x == 1f) 
        {
            facing = FacingDirection.right;
        }

        //Jumping Stuff --------------------------------------------
        isJumpingStopwatch();
        if (jumpAction.WasPressedThisFrame() && canJump)
        {
            StartCoroutine(isGroundedDelay());
            isJumping = true;
            if (slideCancelWindow == true) 
            {
                StartCoroutine(slideCancelCoroutine());
            }

            StopCoroutine(isGroundedDelay());
            //StartCoroutine(growJumpHeight());
        }
        if (jumpAction.WasReleasedThisFrame()) 
        {
            isJumping = false;
            jStopWatch = 0;
        }
        //------------------------------------------------------

        //Dashing Stuff -------------------------------------------
        if (dashAction.WasPressedThisFrame() && dashAmount > 0) 
        {
            StartCoroutine(dashCoroutine());
            dashAmount -= 1;
            Debug.Log("player pressed dash");
        }
        if (dashAction.WasReleasedThisFrame()) 
        {
            if (isDashing == false)
            {
                StopCoroutine(dashCoroutine());
            }
        }
        if (isDashing == false && dashAmount < dashCount) 
        {
            dashCooldownTimer += Time.deltaTime;
            if (dashCooldownTimer > 3.5f) 
            {
                dashAmount += 1;
                dashCooldownTimer = 0;
            }
        }
        //------------------------------------------------------

        //Sliding Stuff --------------------------------------------
        if (slideAction.WasPressedThisFrame() && velocity.x >= (maxSpeed - 0.1) || slideAction.WasPressedThisFrame() && velocity.x <= (-maxSpeed + 0.1))
        {
            //isSliding = true;
            StartCoroutine(slideCoroutine());
        }
        if (slideAction.WasReleasedThisFrame()) 
        {
            StopCoroutine(slideCoroutine());
            isSliding = false;
        }
        //encourage players to slide hop
        if (isGrounded == true)
        {
            SlidingStopwatch();
        }
        else 
        {
            isSliding = false;
        }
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
        }
    }
    #region Sliding
    private void SlidingStopwatch()
    {
        if (isSliding == true)
        {
            sStopWatch += Time.deltaTime;
        }
        else 
        {
            sStopWatch = 0;
        }

        if (sStopWatch >= 0.2f && sStopWatch <= 0.3f)
        {
            slideCancelWindow = true;
        }
        else if (sStopWatch > 0.3f) 
        {
            slideCancelWindow = false;
            maxSpeed = 6;
        }
    }

    IEnumerator slideCancelCoroutine() 
    {
        maxSpeed = 8f;
        yield return new WaitForSeconds(slideCancelDuration);
        maxSpeed = 6f;
        StopCoroutine(slideCancelCoroutine());
    }
    #endregion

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
                //make handling better in the air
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
                velocity.y += gravity * Time.fixedDeltaTime;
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
        /*if (playerInput.x != 0) 
        {
            return true;
        }
        else 
        {
            return false;
        }*/
        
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

        yield return new WaitForSeconds(0.1f);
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
    
    IEnumerator slideCoroutine() 
    {
        isSliding = true;
        float count = 0;
        while (count <= 0.12f) 
        {
            if (facing == FacingDirection.left)
            {
                velocity.x = -1 * slideSpeed;
            }
            if (facing == FacingDirection.right)
            {
                velocity.x = 1 * slideSpeed;
            }
            count += Time.deltaTime;
            yield return null;
        }
        
        velocity.x = Mathf.MoveTowards(velocity.x, 0, 0.4f * Time.deltaTime);
        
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