using UnityEngine;

public class PersistentHideByFlag : MonoBehaviour
{
    [SerializeField] private string flagName;

    void Start()
    {
        if (GameFlag.Has(flagName))
        {
            gameObject.SetActive(false);
        }
    }
}