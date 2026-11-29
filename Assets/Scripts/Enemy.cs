using UnityEngine;

public class Enemy : MonoBehaviour
{
    [SerializeField] private int damage = 3;
    
    private void Impact(Vector3 point)
    {
        // เศษกระจายสีเทา-ส้มตรงจุดชน
        HitEffects.Burst(point, new Color(1f, 0.65f, 0.2f), 14, 7f, 0.2f);
        HitEffects.Burst(point, new Color(0.8f, 0.8f, 0.8f), 8, 4f, 0.25f);
    }

    public void HitPlayer()
    {
        Impact(transform.position);
        AudioManager.PlayBikeCrash();
        FindAnyObjectByType<PlayerHealth>().DamagePlayer(damage);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.TryGetComponent<PlayerHealth>(out var playerHealth))
        {
            AudioManager.PlayBikeCrash();
            Impact(collision.GetContact(0).point);
            playerHealth.DamagePlayer(damage);
        }
    }
}