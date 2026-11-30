using Player;
using UnityEngine;

public class Melee : MonoBehaviour
{
    public void Atk()
    {
        if (PlayerAttackController.Instance != null)
        {
            PlayerAttackController.Instance.OnSlashHitFrame();
        }
    }
}
