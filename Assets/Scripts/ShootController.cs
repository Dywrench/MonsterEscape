using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using Ilumisoft.HealthSystem;
public class ShootController : MonoBehaviour
{
    private AudioSource[] audioCollected;
    private Health playerHealth;
    [SerializeField] private AudioClip dragonDeathSound;
    public TextMeshProUGUI textCounter;
    public TextMeshProUGUI textVaseCounter;
    private int vaseCounter; 
    public int VasesDestroyed => vaseCounter;
    public const int VasesRequiredForDoor = 5;
    private const int Level1DragonPoints = 25;
    private const int Level1VasePoints = 10;
    private int counter;
    public int DragonsDestroyed => counter;
    public int ObstaclesDestroyed { get; private set; }
    public GameObject Player; //El objeto que representa al jugador en la escena
    public float TimeBetweenShooting = 1.5f;// Tiempo entre disparos
    public float range = 100f; // Rango del disparo
    public GameObject door1;

    float timer; // Temporizador para controlar el tiempo entre disparos
    private float nextShotTime;
    Ray shootRay; // Rayo que representa la dirección del disparo
    RaycastHit shootHit; // Información sobre el objeto impactado por el rayo
    int shootableMask; // Máscara de capa para determinar qué objetos pueden ser disparados (unity lo asigna como int, por eso le ponemos int)
    LineRenderer gunLine; // Componente LineRenderer para dibujar la línea del disparo
    Light gunLight; // Componente Light para iluminar el disparo
    float effectsDisplayTime = 1.2f; // Tiempo que se muestran los efectos del disparo

    private PlayerController playerController;
    private InputSystem_Actions controls; // Variable para manejar los controles de entrada
    [SerializeField] private Transform LeftHandShootPoint;
    [Header("Aim Assist")]
    [SerializeField] private bool aimAssistEnabled = true;
    [SerializeField, Range(0f, 20f)] private float aimAssistAngle = 8f;
    [SerializeField, Min(0f)] private float aimAssistDistance = 15f;
    [SerializeField] private int wavePoints = 20;
    [SerializeField] private float waveAmplitude = 0.08f;
    [SerializeField] private float waveFrequency = 5f;
    private readonly HashSet<int> objectsPendingDestruction = new HashSet<int>();

    void Awake() // Se llama cuando el script se inicializa
    {
        audioCollected = GetComponents<AudioSource>();
        playerController = Player != null ? Player.GetComponent<PlayerController>() : GetComponentInParent<PlayerController>();
        playerHealth = Player != null ? Player.GetComponent<Health>() : GetComponentInParent<Health>();
        shootableMask = LayerMask.GetMask("Shootable"); // Se obtiene la máscara de capa para los objetos disparables
        gunLine = GetComponent<LineRenderer>(); // Se obtiene el componente LineRenderer del objeto
        gunLight = GetComponent<Light>(); // Se obtiene el componente Light del objeto
        if (controls == null){
        controls = new InputSystem_Actions();
        }
        if (textCounter != null)
            textCounter.text = "Dragones Eliminados: " + counter;
        if (textVaseCounter != null)
            textVaseCounter.text = "Jarrones Destruidos: " + vaseCounter;
    }

    void OnEnable()
    {
        if (controls == null) controls = new InputSystem_Actions();
        controls.Enable();
    }

    void OnDisable()
    {
        if (controls != null) controls.Disable();
    }

    void Update()
    {
        timer += Time.deltaTime; // Se incrementa el temporizador con el tiempo transcurrido desde el último frame

        if (timer >= effectsDisplayTime)
        {
            DisableEffects();
        }

        if (playerHealth != null && !playerHealth.IsAlive)
            return;

        if (controls.Player.Attack.WasPressedThisFrame() ||
            UnityEngine.InputSystem.Keyboard.current?.leftCtrlKey.wasPressedThisFrame == true)
        {
            Shoot();
            
        }
    }

    private static Camera GetAimCamera()
    {
        Camera aimCamera = Camera.main;
        return aimCamera != null ? aimCamera : FindFirstObjectByType<Camera>();
    }

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || Time.timeScale <= 0f)
            return;

        Camera aimCamera = GetAimCamera();
        if (aimCamera == null)
            return;

        Vector2 center = aimCamera.pixelRect.center;
        center.y = Screen.height - center.y;
        Color previousColor = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.8f);
        DrawReticle(center, 4f);
        GUI.color = new Color(1f, 1f, 1f, 0.95f);
        DrawReticle(center, 2f);
        GUI.color = previousColor;
    }

    private static void DrawReticle(Vector2 center, float thickness)
    {
        Texture2D pixel = Texture2D.whiteTexture;
        float half = thickness * 0.5f;
        GUI.DrawTexture(new Rect(center.x - 11f, center.y - half, 7f, thickness), pixel);
        GUI.DrawTexture(new Rect(center.x + 4f, center.y - half, 7f, thickness), pixel);
        GUI.DrawTexture(new Rect(center.x - half, center.y - 11f, thickness, 7f), pixel);
        GUI.DrawTexture(new Rect(center.x - half, center.y + 4f, thickness, 7f), pixel);
    }

    void Shoot()
{
    if (Time.time < nextShotTime) return;
    nextShotTime = Time.time + TimeBetweenShooting;
    playerController?.PlayAttackAnimation();

    if (audioCollected != null && audioCollected.Length > 0)
        audioCollected[0].Play();
    Vector3 location = LeftHandShootPoint != null ? LeftHandShootPoint.position : transform.position;

    timer = 0f;
    if (gunLine != null) gunLine.enabled = true;
    if (gunLight != null) gunLight.enabled = true;

    shootRay.origin = location;
    shootRay.direction = transform.forward;
    float shotDistance = range;
    Camera aimCamera = GetAimCamera();

    if (aimCamera != null)
    {
        Ray aimRay = aimCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        Vector3 aimPoint = TryFirstHit(aimRay, range, out RaycastHit aimHit)
            ? aimHit.point
            : aimRay.GetPoint(range);
        Vector3 fromHand = aimPoint - location;
        if (fromHand.sqrMagnitude > 0.001f && Vector3.Dot(fromHand, aimRay.direction) > 0f)
        {
            shootRay.direction = fromHand.normalized;
            shotDistance = Mathf.Min(range, fromHand.magnitude + 0.02f);
        }
    }

    if (aimAssistEnabled)
        AssistShot(ref shotDistance);

    bool hit = TryFirstHit(shootRay, shotDistance, out shootHit);
    DrawMagicBeam(location, hit ? shootHit.point : shootRay.GetPoint(shotDistance));
    if (!hit || (shootableMask & (1 << shootHit.collider.gameObject.layer)) == 0)
        return;

    Transform target = FindDamageTarget(shootHit.collider, out string targetTag);
    ObjectResistance resistance = shootHit.collider.GetComponentInParent<ObjectResistance>();
    if (resistance == null && (targetTag == "Enemy" || targetTag == "vase"))
        resistance = target.gameObject.AddComponent<ObjectResistance>();

    if (resistance != null)
        resistance.ReceiveHit(targetTag, this);
    else
        StartCoroutine(DestroyObjectWithDelay(target.gameObject, targetTag));
}

    private Transform FindDamageTarget(Collider collider, out string targetTag)
    {
        Transform target = collider.transform;
        targetTag = collider.tag;
        for (Transform current = collider.transform; current != null; current = current.parent)
        {
            if (!current.CompareTag("Enemy") && !current.CompareTag("vase") && !current.CompareTag("rock"))
                continue;
            target = current;
            targetTag = current.tag;
        }
        return target;
    }

    private bool TryFirstHit(Ray ray, float distance, out RaycastHit closest)
    {
        closest = default;
        float nearest = float.PositiveInfinity;
        Transform owner = Player != null ? Player.transform : transform.root;
        foreach (RaycastHit hit in Physics.RaycastAll(ray, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
        {
            Collider collider = hit.collider;
            bool shootable = (shootableMask & (1 << collider.gameObject.layer)) != 0;
            if (collider.transform.IsChildOf(owner) || (collider.isTrigger && !shootable) || hit.distance >= nearest)
                continue;
            closest = hit;
            nearest = hit.distance;
        }
        return closest.collider != null;
    }

    private void AssistShot(ref float shotDistance)
    {
        float limit = Mathf.Min(range, aimAssistDistance);
        if (limit <= 0f || aimAssistAngle <= 0f)
            return;

        if (TryFirstHit(shootRay, shotDistance, out RaycastHit direct) &&
            (shootableMask & (1 << direct.collider.gameObject.layer)) != 0)
            return;

        float bestAngle = aimAssistAngle;
        float bestDistance = float.PositiveInfinity;
        Vector3 bestDirection = shootRay.direction;
        foreach (Collider candidate in Physics.OverlapSphere(shootRay.origin, limit, shootableMask, QueryTriggerInteraction.Collide))
        {
            Transform target = FindDamageTarget(candidate, out string tag);
            if (tag != "Enemy" && tag != "vase")
                continue;

            Vector3 toTarget = candidate.bounds.center - shootRay.origin;
            float distance = toTarget.magnitude;
            if (distance <= 0.001f || distance > limit)
                continue;
            float angle = Vector3.Angle(shootRay.direction, toTarget);
            if (angle > bestAngle || (Mathf.Approximately(angle, bestAngle) && distance >= bestDistance))
                continue;

            Vector3 direction = toTarget / distance;
            if (!TryFirstHit(new Ray(shootRay.origin, direction), distance + 0.02f, out RaycastHit hit) ||
                (shootableMask & (1 << hit.collider.gameObject.layer)) == 0 ||
                FindDamageTarget(hit.collider, out _) != target)
                continue;

            bestAngle = angle;
            bestDistance = distance;
            bestDirection = direction;
        }

        if (!float.IsPositiveInfinity(bestDistance))
        {
            shootRay.direction = bestDirection;
            shotDistance = Mathf.Min(limit, bestDistance + 0.02f);
        }
    }

public void PlayDragonDeathSound(Vector3 position)
{
    if (dragonDeathSound != null)
        AudioSource.PlayClipAtPoint(dragonDeathSound, position, 0.85f);
}

public void PlayDestroyParticles(string objectTag, Vector3 position)
{
    PlayerController playerController =
        Player != null ? Player.GetComponent<PlayerController>() : null;

    if (playerController == null) return;

    GameObject particles = objectTag == "Enemy"
        ? playerController.enemyDestroyParticles
        : playerController.objectDestroyParticles;

    if (particles == null) return;

    GameObject effect = Instantiate(particles, position, Quaternion.identity);
    StartCoroutine(playerController.StopDestroyParticles(effect));
}

public void RegisterDestroyedObject(string objectTag)
{
    if (objectTag == "vase" || objectTag == "rock")
        ObstaclesDestroyed++;

    if (objectTag == "Enemy")
    {
        counter++;
        if (textCounter != null)
            textCounter.text = "Dragones Eliminados: " + counter;
        if (audioCollected != null && audioCollected.Length > 1)
            audioCollected[1].Play();
    }
    else if (objectTag == "vase")
    {
        
        vaseCounter++;
        if (textVaseCounter != null)
            textVaseCounter.text = "Jarrones Destruidos: " + vaseCounter;
        if (audioCollected != null && audioCollected.Length > 2)
            audioCollected[2].Play();
        if (vaseCounter >= VasesRequiredForDoor && door1 != null){
            Destroy(door1);
            door1 = null;
        }
       
    }
    else if (objectTag == "rock")
         {
        if (audioCollected != null && audioCollected.Length > 3)
            audioCollected[3].Play();
         }
         
    PlayerController playerController =
        Player != null ? Player.GetComponent<PlayerController>() : null;

    if (playerController != null)
    {
        bool inLevel2 = Player.TryGetComponent(out PlayerDeathAndContactDamage checkpoint) && checkpoint.IsInLevel2;
        if (objectTag == "Enemy")
            playerController.AddPoints(inLevel2 ? 10 : Level1DragonPoints);
        else if (objectTag == "vase")
            playerController.AddPoints(inLevel2 ? 5 : Level1VasePoints);
        else if (objectTag == "rock")
            playerController.AddPoints(5);
    }
}

public void CompleteObjectHit(GameObject obj, string objectTag)
{
    if (obj == null) return;

    PlayDestroyParticles(objectTag, obj.transform.position);
    RegisterDestroyedObject(objectTag);

    if (objectTag == "vase")
    {
        foreach (Transform child in obj.GetComponentsInChildren<Transform>(true))
        {
            if (child == obj.transform || !child.CompareTag("Collectable"))
                continue;

            child.SetParent(obj.transform.parent, true);
            child.gameObject.SetActive(true);
        }

        foreach (Renderer renderer in obj.GetComponentsInChildren<Renderer>())
            renderer.enabled = false;
        foreach (Collider objectCollider in obj.GetComponentsInChildren<Collider>())
            objectCollider.enabled = false;

        return;
    }

    Destroy(obj);
}

    IEnumerator DestroyObjectWithDelay(GameObject obj, string objectTag)
    {
        if (obj == null) yield break;

        int objectId = obj.GetInstanceID();
        if (!objectsPendingDestruction.Add(objectId)) yield break;

        Animator objectAnimator = obj.GetComponent<Animator>();

        if (objectAnimator != null)
        {
            objectAnimator.enabled = false;
        }

        yield return new WaitForSeconds(0.5f);

        if (obj == null)
        {
            objectsPendingDestruction.Remove(objectId);
            yield break;
        }

        CompleteObjectHit(obj, objectTag);
        objectsPendingDestruction.Remove(objectId);
    }
    
    void DrawMagicBeam(Vector3 start, Vector3 end)
    {
        if (gunLine == null) return;
        if (wavePoints < 2) wavePoints = 2;

        Vector3 direction = (end - start).normalized;
        Vector3 perpendicular = Vector3.Cross(direction, Vector3.up).normalized;

        gunLine.positionCount = wavePoints;

        for (int i = 0; i < wavePoints; i++)
        {
            float t = i / (float)(wavePoints - 1);

            Vector3 position = Vector3.Lerp(start, end, t);

            float wave = Mathf.Sin(t * waveFrequency * Mathf.PI * 2f)
                        * waveAmplitude;

            position += perpendicular * wave;

            gunLine.SetPosition(i, position);
        }
    }
    void DisableEffects() //desactiva los efectos visuales del disparo
    {
        if (gunLine != null) gunLine.enabled = false;  //se desactiva el componente LineRenderer para dejar de dibujar la línea del disparo
        if (gunLight != null) gunLight.enabled = false; //se desactiva el componente Light para dejar de iluminar el disparo
    }
}
