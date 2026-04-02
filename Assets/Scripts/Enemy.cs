using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class Enemy : MonoBehaviour
{
    // Start is called before the first frame update
    public Animator animator;
    public int HP;

    public PlayController pc;
    public NavMeshAgent agent;
    public float attackCD;
    private float attackTimer;
    public int attackValue;
    public AudioSource audioSource;
    public AudioClip attackAudio;
    private bool isdead;
    public AudioClip deadAudio;
    private bool hasTarget;
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if(isdead)
        {
            return;

        }
        if (Vector3.Distance(transform.position, pc.transform.position) >= 5)
        {
            return;
        }
        else
        {
            hasTarget = true;
        }
        if (hasTarget)
        {
            if (Vector3.Distance(transform.position, pc.transform.position) <= 1)
            {
                Attack();
            }
            else
            {
                if (!audioSource.isPlaying)
                {
                    audioSource.Play();
                }
                agent.isStopped = false;
                agent.SetDestination(pc.transform.position);
                animator.SetFloat("MoveState", 1);
            }
        }
    }
    public void TakeDamage(int attackValue)
    {
        animator.SetTrigger("Hit");
        HP -= attackValue;
        if (HP <= 0)
        {
            animator.SetBool("Die", true);
            agent.isStopped = true;
            isdead = true;
            audioSource.Stop();
            audioSource.PlayOneShot(deadAudio);
        }
    }
    private void Attack()
    {
        agent.isStopped = true;
        animator.SetFloat("MoveState", 0);
        if (Time.time - attackTimer >= attackCD)
        {
            animator.SetTrigger("Attack");
            attackTimer = Time.time;
            
            if (audioSource.isPlaying)
            {
                audioSource.Stop();
            }
            Invoke("DelayPlayAttackSound",1);
        }
    }
    private void DelayPlayAttackSound()
    {
        pc.TakeDamage(attackValue);
        audioSource.PlayOneShot(attackAudio);
    }
    
}
