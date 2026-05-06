using UnityEngine;

public class RandomOffsetStartAnimation : MonoBehaviour
{
    Animator animator;

    void Awake()
    {
        animator = GetComponent<Animator>();
        animator.SetFloat("StartOffset", Random.Range(0f, 1f));
    }


}
