using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class FpsMovement : MonoBehaviour
{
    [Header("Speeds")]
    [SerializeField] private float walkSpeed = 5f;
    [SerializeField] private float runSpeed = 8f;
    [SerializeField] private float crouchSpeed = 2f;

    [Header("Crouching")]
    [SerializeField] private float standingHeight = 2f;
    [SerializeField] private float crouchingHeight = 1f;
    [SerializeField] private float crouchTransitionSpeed = 10f;
    [SerializeField] private float cameraOffset = 0.4f;

    [Header("Jump and Fall")]
    [SerializeField] private float jumpForce = 7f;
    [SerializeField] private float gravity = -12f;
    [SerializeField] private float initialFallVelocity = -2f;

    [Header("Ladders")]
    [SerializeField] private string ladderTag = "Ladder";
    [SerializeField] private float climbSpeed = 3f;

    [Header("References")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private InputActionReference moveAction;
    [SerializeField] private InputActionReference jumpAction;
    [SerializeField] private InputActionReference sprintAction;
    [SerializeField] private InputActionReference crouchAction;

    private CharacterController _characterController;
    private Vector2 _moveInput;

    private bool _isGrounded;
    private float targetHeight;
    private bool _isRunning;
    private bool _isCrouching;

    private float _verticalVelocity;

    private Collider _ladder;          // ladder zone we are inside, if any
    private bool _isClimbing;
    private float _ladderBlockedUntil; // lets us jump off without re-grabbing

    private void Awake()
    {
        _characterController = GetComponent<CharacterController>();
        targetHeight = standingHeight;
    }

    private void OnEnable()
    {
        moveAction.action.performed += StoreMovementInput;
        moveAction.action.canceled += StoreMovementInput;
        jumpAction.action.performed += Jump;
        sprintAction.action.performed += Sprint;
        sprintAction.action.canceled += Sprint;
        crouchAction.action.performed += Crouch;
    }

    private void OnDisable()
    {
        moveAction.action.performed -= StoreMovementInput;
        moveAction.action.canceled -= StoreMovementInput;
        jumpAction.action.performed -= Jump;
        sprintAction.action.performed -= Sprint;
        sprintAction.action.canceled -= Sprint;
        crouchAction.action.performed -= Crouch;
    }

    private void Sprint(InputAction.CallbackContext context)
    {
        _isRunning = context.performed;
    }

    private void Crouch(InputAction.CallbackContext context)
    {
        if (_isCrouching)
        {
            if (!CanStandUp()) return;
            targetHeight = standingHeight;
        }
        else
        {
            targetHeight = crouchingHeight;
        }
        _isCrouching = !_isCrouching;
    }

    private bool CanStandUp()
    {
        float radius = _characterController.radius;
        float height = _characterController.height;
        Vector3 centerWorld = transform.position + _characterController.center;

        Vector3 bottom = centerWorld - Vector3.up * (height * 0.5f - radius);
        Vector3 top = centerWorld + Vector3.up * (height * 0.5f - radius);

        float distance = standingHeight - height;

        return !Physics.CapsuleCast(
            bottom, top, radius * 0.95f, Vector3.up, distance,
            ~0, QueryTriggerInteraction.Ignore);
    }

    private void StoreMovementInput(InputAction.CallbackContext context)
    {
        _moveInput = context.ReadValue<Vector2>();
    }

    private void Jump(InputAction.CallbackContext context)
    {
        if (_isClimbing)
        {
            _isClimbing = false;
            _ladderBlockedUntil = Time.time + 0.4f;
            _verticalVelocity = 0f;
        }
        else if (_isGrounded)
        {
            _verticalVelocity = jumpForce;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(ladderTag)) _ladder = other;
    }

    private void OnTriggerExit(Collider other)
    {
        if (other == _ladder) _ladder = null;
    }

    private void Update()
    {
        _isGrounded = _characterController.isGrounded;

        // Flat direction from the camera's yaw, so looking up or down doesn't slow you
        Quaternion yaw = Quaternion.Euler(0f, cameraTransform.eulerAngles.y, 0f);
        Vector3 move = yaw * new Vector3(_moveInput.x, 0f, _moveInput.y).normalized;

        UpdateLadderState(move);
        if (!_isClimbing) HandleGravity();
        HandleMovement(move);
        HandleCrouchTransition();
    }

    private void UpdateLadderState(Vector3 move)
    {
        if (_ladder == null || Time.time < _ladderBlockedUntil)
        {
            _isClimbing = false;
            return;
        }

        if (_isClimbing)
        {
            // reached the floor while going down
            if (_isGrounded && _moveInput.y < 0f) _isClimbing = false;
            return;
        }

        Vector3 toLadder = _ladder.bounds.center - transform.TransformPoint(_characterController.center);
        toLadder.y = 0f;
        bool walkingIntoIt = _moveInput.y > 0f && Vector3.Dot(move, toLadder.normalized) > 0.5f;

        _isClimbing = walkingIntoIt || !_isGrounded;
    }

    private void HandleGravity()
    {
        if (_isGrounded && _verticalVelocity < 0)
            _verticalVelocity = initialFallVelocity;
        _verticalVelocity += gravity * Time.deltaTime;
    }

    private void HandleMovement(Vector3 move)
    {
        Vector3 finalMove;

        if (_isClimbing)
        {
            _verticalVelocity = _moveInput.y * climbSpeed;
            // a little forward push while going up, to step over the top
            finalMove = _moveInput.y > 0f ? move * (climbSpeed * 0.5f) : Vector3.zero;
        }
        else
        {
            float speed = _isCrouching ? crouchSpeed : (_isRunning ? runSpeed : walkSpeed);
            finalMove = move * speed;
        }

        finalMove.y = _verticalVelocity;

        var collisions = _characterController.Move(finalMove * Time.deltaTime);
        if ((collisions & CollisionFlags.Above) != 0 && !_isClimbing)
        {
            _verticalVelocity = initialFallVelocity;
        }
    }

    private void HandleCrouchTransition()
    {
        var currentHeight = _characterController.height;
        if (Math.Abs(currentHeight - targetHeight) == 0)
        {
            _characterController.height = targetHeight;
            return;
        }

        var newHeight = Mathf.Lerp(currentHeight, targetHeight, crouchTransitionSpeed * Time.deltaTime);
        _characterController.height = newHeight;
        _characterController.center = Vector3.up * (newHeight * 0.5f);

        var cameraTargetPosition = cameraTransform.localPosition;
        cameraTargetPosition.y = targetHeight - cameraOffset;
        cameraTransform.localPosition = Vector3.Lerp(cameraTransform.localPosition, cameraTargetPosition, crouchTransitionSpeed * Time.deltaTime);
    }
}