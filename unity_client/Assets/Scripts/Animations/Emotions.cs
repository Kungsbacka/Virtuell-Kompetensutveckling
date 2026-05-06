using System.Collections;
using Unity.Mathematics;
using UnityEngine;

public class Emotions : MonoBehaviour
{
    Animator animator;
    int angryLayerIndex;
    float startWeight = 0f;
    float wantedWeight  = 0f;
    float t = 0;
    float changeTime = 3f;

    void Awake()
    {
        animator = GetComponent<Animator>();
        angryLayerIndex = animator.GetLayerIndex("Angry");
    }


    IEnumerator AnimateAngryWeight(){
        t = 0;

        while(t <= 1)
        {
            t += Time.deltaTime * changeTime;
            Mathf.Clamp(t, 0, 1);
            float weight = math.lerp(startWeight, wantedWeight, t);
            animator.SetLayerWeight(angryLayerIndex, weight);    
        
            yield return null;
        }        
    }

    public void SetAngryWeight(float weight){
        wantedWeight = weight;
        startWeight = animator.GetLayerWeight(angryLayerIndex);
        if(startWeight != wantedWeight)
        {
            StopAllCoroutines();
            StartCoroutine(AnimateAngryWeight());
        }
    }
}
