using System.Collections;
using System.ComponentModel.Design;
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
    private Rigidbody2D body2D;
    public Vector2 playerInput;

    [Header("Horizontal")]
    public float maxSpeed = 5f;
    public float accelerationTime = 0.25f;
    public float deccelerationTime = 0.15f;

    [Header("Vertical")]
    [SerializeField]private float apexHeight = 1f;
    [SerializeField]private float apexTime = 0.5f;
    private bool jump1 = true;
    private bool jump2 = false;
    private bool jump3 = false;

    [Header("Ground Checking")]
    public BoxCollider2D bCollider2D;
    public Vector2 groundCheckOffset = new(0f, -0.5f);
    public Vector2 groundCheckSize = new(0.5f, 0.1f);
    public LayerMask groundCheckMask;

    [Header("Misc Movement")]
    private float acceleration;
    private float decceleration;

    private float gravity;
    private float jumpVelocity;
    private float terminalVelocity;
    private bool groundcheckDelay = false;

    private Vector2 velocity;

    private bool isGrounded = false;
    private bool isJumping = false;
    private bool canJump = true;

    private FacingDirection facing = FacingDirection.right;

    private Keyboard keyboard;

    private void Awake()
    {
        moveAction = InputSystem.actions.FindAction("Move");
        jumpAction = InputSystem.actions.FindAction("Jump");

        animator2D = GetComponent<Animator>();
        body2D = GetComponent<Rigidbody2D>();
        bCollider2D = GetComponent<BoxCollider2D>();
    }

    void Start()
    {
        //turn on input map
        InputActions.FindActionMap("Player").Enable();

        body2D.gravityScale = 0f;
        acceleration = maxSpeed / accelerationTime; // a = delta V / delta T
        decceleration = maxSpeed / deccelerationTime;

        gravity = -1.985f * apexHeight / Mathf.Pow(apexTime, 1.985f);
        jumpVelocity = 1.985f * apexHeight / apexTime;
        terminalVelocity = gravity;

        keyboard = Keyboard.current;
    }

    void Update()
    {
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

        if (jumpAction.WasPressedThisFrame() && canJump)
        {
            StartCoroutine(isGroundedDelay());
            StopCoroutine(isGroundedDelay());
        }
        if (jumpAction.IsPressed() && canJump)
        {
            isJumping = true;
        }
        if (jumpAction.WasReleasedThisFrame()) 
        {
            isJumping = false;
        }


        // The input from the player needs to be determined and
        // then passed in the to the MovementUpdate which should
        // manage the actual movement of the character.


        MovementUpdate(playerInput);
        IsWalking();
        Debug.Log("is grounded " + isGrounded);
    }

    private void MovementUpdate(Vector2 playerInput)
    {
        if (playerInput.x != 0)
        {
            velocity.x += acceleration * playerInput.x * Time.deltaTime;
            velocity.x = Mathf.Clamp(velocity.x, -maxSpeed, maxSpeed);
        }
        else
        {
            velocity.x = Mathf.MoveTowards(velocity.x, 0, decceleration * Time.deltaTime);
        }
        transform.position += Time.deltaTime * (Vector3)velocity;

    }

    private void FixedUpdate() 
    {
        //COnditionals for changing jump height
        if (jump3 == true)
        {
            apexHeight = 3;
            jumpVelocity = 1.985f * apexHeight / apexTime;
        }
        else if (jump2 == true)
        {
            apexHeight = 1.5f;
            jumpVelocity = 1.985f * apexHeight / apexTime;
        }
        else if (jump1 == true) 
        {
            apexHeight = 1;
            jumpVelocity = 1.985f * apexHeight / apexTime;
        }
        

        if (!isGrounded && isJumping || groundcheckDelay)
        {
            velocity.y += gravity * Time.fixedDeltaTime;
            velocity.y = Mathf.Clamp(velocity.y, terminalVelocity, velocity.y);
            StartCoroutine(CoyoteTime());
            //canJump = false;
            StopCoroutine(CoyoteTime());
        }
        else if (!isGrounded) 
        {
            velocity.y += gravity * Time.fixedDeltaTime;
            velocity.y = Mathf.Clamp(velocity.y, terminalVelocity, velocity.y);
            StartCoroutine(CoyoteTime());
            //canJump = false;
            StopCoroutine(CoyoteTime());
        }
        else
        {
            velocity.y = 0;
        }

        if (isJumping)
        {
            StartCoroutine(growJumpHeight());
            velocity.y = jumpVelocity;
            canJump = false;
            if (isGrounded && groundcheckDelay == false)
            {
                isJumping = false;
            }
        }
        else if (isJumping == false && isGrounded == true)
        {
            canJump = true;
        }
        else
        {
            //stop coroutine
            StopCoroutine(growJumpHeight());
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

    IEnumerator growJumpHeight() 
    {
        jump1 = true;
        jump2 = false;
        jump3 = false;
        yield return new WaitForSeconds(0.5f);
        jump2 = true;
        jump1 = false;
        yield return new WaitForSeconds(0.98f);
        jump3 = true;
        jump2 = false;
        isJumping = false;
    }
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