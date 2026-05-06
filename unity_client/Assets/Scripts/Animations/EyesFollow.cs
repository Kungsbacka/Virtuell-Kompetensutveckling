using System.Collections;
using UnityEngine;

public class EyesFollow : MonoBehaviour
{
    public bool active = false;

    public GameObject eye_l;
    public GameObject eye_l_aim;

    public SkinnedMeshRenderer character;

    public Transform eyeTarget;
    bool messedUpEyeRRotation = false;

    private string Eye_L_Look_L = "Eye_Look_Left_L";
    private string Eye_L_Look_R = "Eye_Look_Right_L";
    private string Eye_L_Look_Up = "Eye_Look_Up_L";
    private string Eye_L_Look_Down = "Eye_Look_Down_L";

    int Eye_L_Look_L_MorphIndex;
    int Eye_L_Look_R_MorphIndex;
    int Eye_L_Look_Up_MorphIndex;
    int Eye_L_Look_Down_MorphIndex;

    private Vector3 eye_l_baseRotation;

    private Vector3 eye_L_RotMax = new(22, 30, 0);
    private Vector3 eye_L_RotMin = new(-20, -40, 0);

    //---------- R --------------------------------

    public GameObject eye_r;
    public GameObject eye_r_aim;

    private string Eye_R_Look_L = "Eye_Look_Left_R";
    private string Eye_R_Look_R = "Eye_Look_Right_R";
    private string Eye_R_Look_Up = "Eye_Look_Up_R";
    private string Eye_R_Look_Down = "Eye_Look_Down_R";

    int Eye_R_Look_L_MorphIndex;
    int Eye_R_Look_R_MorphIndex;
    int Eye_R_Look_Up_MorphIndex;
    int Eye_R_Look_Down_MorphIndex;

    private Vector3 eye_r_baseRotation;

    private Vector3 eye_R_RotMax = new(22, 40, 0);
    private Vector3 eye_R_RotMin = new(-20, -30, 0);

    private void Start()
    {
        messedUpEyeRRotation = transform.parent.name == "JazmineAvatarGfx";
        Debug.LogWarning("messed up: " + messedUpEyeRRotation);
        eye_l_baseRotation = eye_l.transform.localEulerAngles;

        //temp solution because of mismatching morph-names
        if (character.sharedMesh.GetBlendShapeIndex(Eye_L_Look_L) == -1)
        {
            Eye_L_Look_L = "Eye_L_Look_L";
            Eye_L_Look_R = "Eye_L_Look_R";
            Eye_L_Look_Up = "Eye_L_Look_Up";
            Eye_L_Look_Down = "Eye_L_Look_Down";

            Eye_R_Look_L = "Eye_R_Look_L";
            Eye_R_Look_R = "Eye_R_Look_R";
            Eye_R_Look_Up = "Eye_R_Look_Up";
            Eye_R_Look_Down = "Eye_R_Look_Down";
        }

        Eye_L_Look_L_MorphIndex = character.sharedMesh.GetBlendShapeIndex(Eye_L_Look_L);
        Eye_L_Look_R_MorphIndex = character.sharedMesh.GetBlendShapeIndex(Eye_L_Look_R);
        Eye_L_Look_Up_MorphIndex = character.sharedMesh.GetBlendShapeIndex(Eye_L_Look_Up);
        Eye_L_Look_Down_MorphIndex = character.sharedMesh.GetBlendShapeIndex(Eye_L_Look_Down);


        eye_r_baseRotation = eye_r.transform.localEulerAngles;

        Eye_R_Look_L_MorphIndex = character.sharedMesh.GetBlendShapeIndex(Eye_R_Look_L);
        Eye_R_Look_R_MorphIndex = character.sharedMesh.GetBlendShapeIndex(Eye_R_Look_R);
        Eye_R_Look_Up_MorphIndex = character.sharedMesh.GetBlendShapeIndex(Eye_R_Look_Up);
        Eye_R_Look_Down_MorphIndex = character.sharedMesh.GetBlendShapeIndex(Eye_R_Look_Down);

        StartCoroutine(AnimateEyes());

    }

    private void LateUpdate()
    {
        if (!active || eyeTarget == null)
        {
            return;
        }
      
        eye_l_aim.transform.LookAt(eyeTarget.transform.position);

        var clampedRotation_l = eye_l_aim.transform.localEulerAngles;
        if (clampedRotation_l.x > 180)
        {
            clampedRotation_l.x -= 360;
        }
        if (clampedRotation_l.y > 180)
        {
            clampedRotation_l.y -= 360;
        }

        clampedRotation_l.x = Mathf.Clamp(clampedRotation_l.x, eye_L_RotMin.x, eye_L_RotMax.x);
        clampedRotation_l.y = Mathf.Clamp(clampedRotation_l.y, eye_L_RotMin.y, eye_L_RotMax.y);
        clampedRotation_l.z = 0;

        var wantedRot = new Vector3(eye_l_baseRotation.x + clampedRotation_l.x, eye_l_baseRotation.y + clampedRotation_l.z, eye_l_baseRotation.z + clampedRotation_l.y);

        eye_l.transform.localRotation = Quaternion.Euler(wantedRot);

        SetEyeLMorphValues(clampedRotation_l);


        //---------------- R -------------------------------

        eye_r_aim.transform.LookAt(eyeTarget.transform.position);

        var clampedRotation_r = eye_r_aim.transform.localEulerAngles;
        if (clampedRotation_r.x > 180)
        {
            clampedRotation_r.x -= 360;
        }
        if (clampedRotation_r.y > 180)
        {
            clampedRotation_r.y -= 360;
        }

        clampedRotation_r.x = Mathf.Clamp(clampedRotation_r.x, eye_R_RotMin.x, eye_R_RotMax.x);
        clampedRotation_r.y = Mathf.Clamp(clampedRotation_r.y, eye_R_RotMin.y, eye_R_RotMax.y);
        clampedRotation_r.z = 0;

        if (messedUpEyeRRotation)
        {
             wantedRot = new Vector3(eye_r_baseRotation.x - clampedRotation_r.x, eye_r_baseRotation.y + clampedRotation_r.z, eye_r_baseRotation.z + clampedRotation_r.y);
        }
        else
        {
            wantedRot = new Vector3(eye_r_baseRotation.x + clampedRotation_r.x, eye_r_baseRotation.y + clampedRotation_r.z, eye_r_baseRotation.z + clampedRotation_r.y);    
        }
        

        eye_r.transform.localRotation = Quaternion.Euler(wantedRot);

        SetEyeRMorphValues(clampedRotation_r);
    }

    
    public float maxMoveSpeed = 50f;
    public float maxMoveDistance = 100f;

   
    private void SetEyeLMorphValues(Vector3 eyeRotation)
    {
        float left = 0;
        float right = 0;
        float up = 0;
        float down = 0;

        if (eyeRotation.x > 0) // looking down
        {
            down = eyeRotation.x / eye_L_RotMax.x;
            down *= 100;
        }
        else if (eyeRotation.x < 0)
        {
            up = eyeRotation.x / eye_L_RotMin.x;
            up *= 100;
        }
        if (eyeRotation.y > 0) //looking right
        {
            right = eyeRotation.y / eye_L_RotMax.y;
            right *= 100;
        }
        else if (eyeRotation.y < 0) // looking left
        {
            left = eyeRotation.y / eye_L_RotMin.y;
            left *= 100;
        }

        character.SetBlendShapeWeight(Eye_L_Look_L_MorphIndex, left);
        character.SetBlendShapeWeight(Eye_L_Look_R_MorphIndex, right);
        character.SetBlendShapeWeight(Eye_L_Look_Up_MorphIndex, up);
        character.SetBlendShapeWeight(Eye_L_Look_Down_MorphIndex, down);
    }

    private void SetEyeRMorphValues(Vector3 eyeRotation)
    {
        float left = 0;
        float right = 0;
        float up = 0;
        float down = 0;

        if (eyeRotation.x > 0) // looking down
        {
            down = eyeRotation.x / eye_R_RotMax.x;
            down *= 100;
        }
        else if (eyeRotation.x < 0)
        {
            up = eyeRotation.x / eye_R_RotMin.x;
            up *= 100;
        }
        if (eyeRotation.y > 0) //looking right
        {
            right = eyeRotation.y / eye_R_RotMax.y;
            right *= 100;
        }
        else if (eyeRotation.y < 0) // looking left
        {
            left = eyeRotation.y / eye_R_RotMin.y;
            left *= 100;
        }

        character.SetBlendShapeWeight(Eye_R_Look_L_MorphIndex, left);
        character.SetBlendShapeWeight(Eye_R_Look_R_MorphIndex, right);
        character.SetBlendShapeWeight(Eye_R_Look_Up_MorphIndex, up);
        character.SetBlendShapeWeight(Eye_R_Look_Down_MorphIndex, down);
    }

   
   IEnumerator AnimateEyes()
    {      
       while(true)
        {
            float rotX = Random.Range(-10, 10);
            float rotY = Random.Range(-10, 10);
            float angle = Random.Range(0, 5f);
            eyeTarget.localPosition = Vector3.zero;
            eyeTarget.localEulerAngles = Vector3.zero;
            eyeTarget.RotateAround(eye_l.transform.position, new Vector3(rotX, rotY, 0), angle);
        
            yield return new WaitForSeconds(Random.Range(0.5f, 2f));
        }
            
    }
}
