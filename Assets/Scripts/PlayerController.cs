using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    
    public Vector2 hVelocity = Vector2.zero;
    [SerializeField] private float maxSpeed = 5f;
    public float accelerationTime = 0.3f;
    private float acceleration;

    public float deccelerationTime = 0.25f;

    private float decceleration;

    //get access to input map
    public InputActionAsset InputActions;

    private InputAction moveAction;
    private InputAction jumpAction;

    private Vector2 moverInput;
    private Animator tdAnimator;
    private Rigidbody tdRigidBody;

    public BoxCollider2D bCollider2d;

    [SerializeField] private LayerMask TheGround;

    public float movementSpeed = 5;
    public float jumpSpeed = 5;

    public Vector2 playerInput;

    //[SerializeField] private Vector2 playerInput = new Vector2();

    public enum FacingDirection
    {
        left, right
    }

    private FacingDirection facing = FacingDirection.right;

    private void Awake()
    {
        moveAction = InputSystem.actions.FindAction("Move");
        jumpAction = InputSystem.actions.FindAction("Jump");

        tdAnimator = GetComponent<Animator>();
        tdRigidBody = GetComponent<Rigidbody>();
    }

    void Start()
    {
        //turn on input map
        InputActions.FindActionMap("Player").Enable();
        acceleration = maxSpeed / accelerationTime; // a = delta V / delta T
        decceleration = maxSpeed / deccelerationTime;
    }



    void Update()
    {
        playerInput = moveAction.ReadValue<Vector2>();
        if (playerInput.x == -1f) 
        {
            facing = FacingDirection.left;
        }
        if (playerInput.x == 1f) 
        {
            facing = FacingDirection.right;
        }

        if (jumpAction.WasPressedThisFrame()) 
        { 
            //do thing
        }
        //Vector2 playerInput = new (InputAction.ReadValue<TValue>, InputAction.GetAxisRaw("Vertical"));


        // The input from the player needs to be determined and
        // then passed in the to the MovementUpdate which should
        // manage the actual movement of the character.

        IsGrounded();
        MovementUpdate(playerInput);
        IsWalking();


    }

    private void MovementUpdate(Vector2 playerInput)
    {
        if (playerInput.x != 0)
        {
            hVelocity.x += Time.deltaTime * acceleration * playerInput.x;

            hVelocity = Vector2.ClampMagnitude(hVelocity, maxSpeed);
            //IsWalking();
            //hVelocity.x = Mathf.Clamp(hVelocity.x, -maxSpeed, maxSpeed);
        }
        else
        {
            hVelocity.x = Mathf.MoveTowards(hVelocity.x, 0, decceleration * Time.deltaTime);
        }
        transform.position += Time.deltaTime * (Vector3)hVelocity;

        Debug.Log(playerInput.x);

        //transform.Translate(playerInput * new Vector2(1f, 0f) * Time.deltaTime * acceleration * movementSpeed * Time.deltaTime);
        //tdRigidBody.MovePosition(tdRigidBody.position + transform.playerInput.x)
        //transform.Translate(playerInput * Time.deltaTime);
        //velocity += Time.deltaTime * acceleration * playerInput;
        //if ((hVelocity * playerInput.normalized) > 1f) { }
        //Debug.Log(velocity);
    }

    public bool IsWalking()
    {
        if (playerInput.x != 0) 
        {
            return true;
        }
        else 
        {
            return false;
        }
        
    }
    public bool IsGrounded()
    {
        return Physics2D.BoxCast(bCollider2d.bounds.center, bCollider2d.bounds.size, 0f, Vector3.down, 0.1f, TheGround);
    }

    public FacingDirection GetFacingDirection()
    {
        return facing;
    }
}
