using System.Collections;
using Unity.VisualScripting;
using UnityEngine;

public class CharacterBlink : MonoBehaviour
{
    public SkinnedMeshRenderer character;
       
    private const string Eye_Blink_L = "Eye_Blink_L";
    private const string Eye_Blink_R = "Eye_Blink_R";

    int Eye_Blink_L_MorphIndex;
    int Eye_Blink_R_MorphIndex;

    float current_Blink_L = 0;
    float current_Blink_R = 0;

    public float blinkTimerMin = 1;
    public float blinkTimerMax = 5;
    

    private void Start()
    {
        Eye_Blink_L_MorphIndex = character.sharedMesh.GetBlendShapeIndex(Eye_Blink_L);
        Eye_Blink_R_MorphIndex = character.sharedMesh.GetBlendShapeIndex (Eye_Blink_R);

        StartCoroutine("Blink");
    }

    private void LateUpdate()
    {
        character.SetBlendShapeWeight(Eye_Blink_L_MorphIndex, current_Blink_L);
        character.SetBlendShapeWeight(Eye_Blink_R_MorphIndex, current_Blink_R);
    }

    IEnumerator Blink()
    {
        while (true)
        {
            float startTime = Time.time;
            float duration = 0.051f;
            
            while (current_Blink_L < 100)
            {
                float t = (Time.time - startTime) / duration;
                current_Blink_R = current_Blink_L = Mathf.SmoothStep(0, 100, t);                
                yield return null;
            }
            current_Blink_R = current_Blink_L = 100;

            startTime = Time.time;
            duration = 0.0714f;

            while (current_Blink_L > 0)
            {
                float t = (Time.time - startTime) / duration;
                current_Blink_R = current_Blink_L = Mathf.SmoothStep(100, 0, t);               
                yield return null;
            }

            current_Blink_R = current_Blink_L = 0;

            float newBlinkTimer = Random.Range(blinkTimerMin, blinkTimerMax);
            yield return new WaitForSeconds(newBlinkTimer);
        }
    }
}
