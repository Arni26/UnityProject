using UnityEngine;

public class Pickup : MonoBehaviour
{
    public char kind;
    public string id;
    float baseY;
    float phase;

    void Start() { baseY = transform.position.y; phase = Random.value * 6.28f; }

    void Update()
    {
        var p = transform.position;
        p.y = baseY + Mathf.Sin(Time.time * 3.5f + phase) * 0.06f;
        transform.position = p;
    }

    void OnTriggerEnter2D(Collider2D o)
    {
        if (o.GetComponent<Player>() == null) return;
        Game.I.Collect(kind, id);
        Destroy(gameObject);
    }
}
