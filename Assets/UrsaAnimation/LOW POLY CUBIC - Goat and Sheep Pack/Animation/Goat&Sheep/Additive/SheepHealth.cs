using UnityEngine;

public class SheepHealth : MonoBehaviour
{
    public int health = 100;

    public Animator animator;

    public string dieAnimation = "die";

    public void TakeDamage(int damage)
    {
        health -= damage;

        if (health <= 0)
        {
            Die();
        }
    }

    void Die()
    {
        if(animator != null)
            animator.Play(dieAnimation);

        Destroy(gameObject,3f);
    }
}