using UnityEngine;

public class Portal : MonoBehaviour
{
    public string target;
    void OnTriggerEnter2D(Collider2D o)
    {
        if (o.GetComponent<Player>() != null) Game.I.TryGo(target);
    }
}
