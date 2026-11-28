using UnityEngine;

public class Singleton<T> : MonoBehaviour where T : Component
{
    private static T _instance;

    /// <summary>Finds an existing instance without creating objects during scene teardown.</summary>
    public static bool TryGetInstance(out T instance)
    {
        if (!_instance) _instance = FindFirstObjectByType<T>(FindObjectsInactive.Include);
        instance = _instance;
        return instance != null;
    }

    public static T Instance
    {
        get
        {
            // Player components require the bindings and references on the authored player prefab.
            TryGetInstance(out var instance);
            return instance;
        }
    }

    protected virtual void Awake()
    {
        if (_instance == null)
        {
            _instance = this as T;
            // Nested player components share the lifetime of their persistent parent.
            if (!transform.parent) DontDestroyOnLoad(gameObject);
        }
        else if (_instance != this)
        {
            Destroy(gameObject);
        }
    }
}
