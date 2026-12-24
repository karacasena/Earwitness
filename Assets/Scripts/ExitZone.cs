using UnityEngine;

/// Açılan kapıdan çıkınca oyun kazanılır.
public class ExitZone : MonoBehaviour
{
    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player")) GameManager.Instance.Win();
    }
}
