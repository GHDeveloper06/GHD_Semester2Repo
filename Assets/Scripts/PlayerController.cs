using System.Collections;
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


    //public Vector2 hVelocity = Vector2.zero;
    //[SerializeField] private float maxSpeed = 5f;
    //public float movementSpeed = 5;
    //public float accelerationTime = 0.3f;


    //public float deccelerationTime = 0.25f;


    [Header("Vertical")]
    public float apexHeight = 3f;
    public float apexTime = 0.5f;

    //public float jumpSpeed = 5;
    //public Vector2 yVelocity = Vector2.zero;
    //public float jAccelerationTime = 0.05f;
    //private float jAcceleration;
    //public float jDeccelerationTime = 0.15f;
    //private float jDeccleration;

    [Header("Ground Checking")]
    public BoxCollider2D bCollider2D;
    public Vector2 groundCheckOffset = new(0f, -0.65f);
    public Vector2 groundCheckSize = new(0.5f, 0.1f);
    public LayerMask groundCheckMask;

    [Header("Misc Movement")]
    private float acceleration;
    private float decceleration;

    private float gravity;
    private float jumpVelocity;
    private float terminalVelocity;

    private Vector2 velocity;

    private bool isGrounded = false;
    private bool isJumping = false;
    private bool canJump = true;

    //[SerializeField] private Vector2 playerInput = new Vector2();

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
            isJumping = true;
        }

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



        // The input from the player needs to be determined and
        // then passed in the to the MovementUpdate which should
        // manage the actual movement of the character.


        MovementUpdate(playerInput);
        IsWalking();
    }

    private void MovementUpdate(Vector2 playerInput)
    {
        if (playerInput.x != 0)
        {
            velocity.x += acceleration * playerInput.x * Time.deltaTime;
            velocity.x = Mathf.Clamp(velocity.x, -maxSpeed, maxSpeed);

            //velocity = Vector2.ClampMagnitude(velocity, maxSpeed);
            //IsWalking();
            //hVelocity.x = Mathf.Clamp(hVelocity.x, -maxSpeed, maxSpeed);
        }
        else
        {
            velocity.x = Mathf.MoveTowards(velocity.x, 0, decceleration * Time.deltaTime);
        }
        transform.position += Time.deltaTime * (Vector3)velocity;

        //Debug.Log(playerInput.x);

        //transform.Translate(playerInput * new Vector2(1f, 0f) * Time.deltaTime * acceleration * movementSpeed * Time.deltaTime);
        //tdRigidBody.MovePosition(tdRigidBody.position + transform.playerInput.x)
        //transform.Translate(playerInput * Time.deltaTime);
        //velocity += Time.deltaTime * acceleration * playerInput;
        //if ((hVelocity * playerInput.normalized) > 1f) { }
        //Debug.Log(velocity);
    }

    private void FixedUpdate() 
    {
        if (!isGrounded)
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
            velocity.y = jumpVelocity;
            isJumping = false;
            canJump = false;
        }
        else if (isJumping == false && isGrounded == true)
        {
            canJump = true;
        }
        //Debug.Log("isGrounded = " + isGrounded);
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
        //return Physics2D.BoxCast(bCollider2D.bounds.center, bCollider2D.bounds.size, 0f, Vector3.down, 0.1f, TheGround);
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
        float timer = 0;
        while (timer < 1f)
        {
            timer += 1;
            //Debug.Log("timer is " + timer);
            yield return new WaitForSeconds(0.1f);
            canJump = false;
        }
        //Debug.Log("This delays I hope I hope");
    }
}
