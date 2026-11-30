using UnityEngine;
using UnityEngine.InputSystem;

public class AN_DoorScript : MonoBehaviour
{
    [Tooltip("If it is false door can't be used")]
    public bool Locked = false;
    [Tooltip("It is true for remote control only")]
    public bool Remote = false;
    [Space]
    [Tooltip("Door can be opened")]
    public bool CanOpen = true;
    [Tooltip("Door can be closed")]
    public bool CanClose = true;
    [Space]
    [Tooltip("Door locked by red key (use key script to declarate any object as key)")]
    public bool RedLocked = false;
    public bool BlueLocked = false;
    [Tooltip("It is used for key script working")]
    AN_HeroInteractive HeroInteractive;
    [Space]
    public bool isOpened = false;
    [Range(0f, 4f)]
    [Tooltip("Speed for door opening, degrees per sec")]
    public float OpenSpeed = 3f;

    [Header("Door collision")]
    [Tooltip("Colliders the moving door leaf should pass through, such as its doorway frame.")]
    public Collider[] CollidersToIgnore;
    [SerializeField] private bool useKinematicSwing;


    // Hinge
    [HideInInspector]
    public Rigidbody rbDoor;
    HingeJoint hinge;
    JointLimits hingeLim;
    float openDirection = 1f;
    Vector3 closedPosition;
    Quaternion closedRotation;
    Vector3 swingPivot;
    Vector3 swingAxis;
    Vector3 swingTangent;
    float swingAngle;

    void Start()
    {
        rbDoor = GetComponent<Rigidbody>();
        hinge = GetComponent<HingeJoint>();
        HeroInteractive = FindFirstObjectByType<AN_HeroInteractive>();

        Collider doorCollider = GetComponent<Collider>();
        if (useKinematicSwing && rbDoor != null && hinge != null)
        {
            closedPosition = rbDoor.position;
            closedRotation = rbDoor.rotation;
            swingPivot = transform.TransformPoint(hinge.anchor);
            swingAxis = transform.TransformDirection(hinge.axis);
            Vector3 center = doorCollider != null ? doorCollider.bounds.center : closedPosition;
            swingTangent = Vector3.Cross(swingAxis, center - swingPivot);
            rbDoor.isKinematic = true;
            hinge.useMotor = false;
            hinge.useSpring = false;
            hinge.useLimits = false;
        }

        if (doorCollider != null && CollidersToIgnore != null)
        {
            foreach (Collider other in CollidersToIgnore)
            {
                if (other != null && other != doorCollider)
                    Physics.IgnoreCollision(doorCollider, other, true);
            }
        }
    }

    void Update()
    {
        if (!Remote && Keyboard.current?.tKey.wasPressedThisFrame == true)
            Action();
        
    }

    public void UnlockWithKey(bool redKey)
    {
        if (redKey)
        {
            RedLocked = false;
            if (HeroInteractive != null) HeroInteractive.RedKey = false;
        }
        else
        {
            BlueLocked = false;
            if (HeroInteractive != null) HeroInteractive.BlueKey = false;
        }
    }
    public void Action() // void to open/close door
    {
        if (!Locked)
        {
            // key lock checking
            if (HeroInteractive != null && RedLocked && HeroInteractive.RedKey)
            {
                RedLocked = false;
                HeroInteractive.RedKey = false;
            }
            else if (HeroInteractive != null && BlueLocked && HeroInteractive.BlueKey)
            {
                BlueLocked = false;
                HeroInteractive.BlueKey = false;
            }
            
            // opening/closing
            if (isOpened && CanClose && !RedLocked && !BlueLocked)
            {
                isOpened = false;
            }
            else if (!isOpened && CanOpen && !RedLocked && !BlueLocked)
            {
                openDirection = GetOpenDirectionAwayFromPlayer();
                isOpened = true;
            }
        
        }
    }

    float GetOpenDirectionAwayFromPlayer()
    {
        if (HeroInteractive == null)
            HeroInteractive = FindFirstObjectByType<AN_HeroInteractive>();


        if (HeroInteractive == null) return 1f;

        if (useKinematicSwing)
        {
            float side = Vector3.Dot(HeroInteractive.transform.position - swingPivot, swingTangent);
            return side > 0f ? -1f : 1f;
        }

        Vector3 hingePoint = hinge != null
            ? hinge.transform.TransformPoint(hinge.anchor)
            : transform.position;
        float playerSide = Vector3.Dot(
            HeroInteractive.transform.position - hingePoint,
            transform.up);

        // The door swings away from whichever side the player approaches.
        return Mathf.Abs(playerSide) < 0.001f ? 1f : Mathf.Sign(playerSide);
    }
    private void FixedUpdate()
    {
        if (hinge == null || rbDoor == null) return;

        if (useKinematicSwing)
        {
            float target = isOpened ? 85f * openDirection : 0f;
            if (Mathf.Approximately(swingAngle, target))
                return;

            swingAngle = Mathf.MoveTowards(swingAngle, target, Mathf.Max(OpenSpeed, 0.5f) * 30f * Time.fixedDeltaTime);
            Quaternion swing = Quaternion.AngleAxis(swingAngle, swingAxis);
            rbDoor.MovePosition(swingPivot + swing * (closedPosition - swingPivot));
            rbDoor.MoveRotation(swing * closedRotation);
            return;
        }

        float currentAngle = hinge.angle;
        bool returningToClosed = !isOpened && Mathf.Abs(currentAngle) > 0.5f;
        bool allowSwing = isOpened || returningToClosed;

        hinge.useSpring = false;
        hinge.useLimits = true;
        // A closed door is physically held shut. It can only swing after Action()
        // sets isOpened to true; if it is closing, it can still return to zero.
        hingeLim.min = allowSwing ? -85f : -0.5f;
        hingeLim.max = allowSwing ? 85f : 0.5f;
        hinge.limits = hingeLim;

        if (!allowSwing)
        {
            hinge.useMotor = false;
            return;
        }

        float targetAngle = isOpened ? 85f * openDirection : 0f;
        float angleToTarget = Mathf.DeltaAngle(currentAngle, targetAngle);
        if (Mathf.Abs(angleToTarget) > 0.5f)
        {
            JointMotor motor = hinge.motor;
            motor.targetVelocity = Mathf.Sign(angleToTarget) * Mathf.Max(OpenSpeed, 0.5f) * 30f;
            motor.force = 100f;
            motor.freeSpin = false;
            hinge.motor = motor;
            hinge.useMotor = true;
        }
        else
        {
            hinge.useMotor = false;
        }
    }
}