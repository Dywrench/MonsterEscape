using UnityEngine;
using UnityEngine.InputSystem;

public class AN_DoorKey : MonoBehaviour
{
    [Tooltip("True - red key object, false - blue key")]
    public bool isRedKey = true;

    void Update()
    {
        // Press R to remove the key and unlock the door that contains it.
        if (Keyboard.current?.rKey.wasPressedThisFrame != true) return;

        AN_DoorScript door = transform.root.GetComponentInChildren<AN_DoorScript>();
        if (door != null)
        {
            door.UnlockWithKey(isRedKey);
        }
        else
        {
            // If this key is not inside a door prefab, keep the inventory fallback.
            AN_HeroInteractive hero = FindFirstObjectByType<AN_HeroInteractive>();
            if (hero != null)
            {
                if (isRedKey) hero.RedKey = true;
                else hero.BlueKey = true;
            }
        }

        Destroy(gameObject);
    }
}