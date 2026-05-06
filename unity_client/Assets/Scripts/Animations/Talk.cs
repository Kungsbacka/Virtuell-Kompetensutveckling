using System.Collections;
using UnityEngine;

public class Talk : MonoBehaviour {
    //public SkinnedMeshRenderer character;
    private Animator animator;
    //private int jawOpenIndex;
    private Transform jawBone;
    private Quaternion defaultJawRotation;
    private float jawCloseAngle = 0f;
    public bool isTalking = false;

    private float maxOpenJaw = 10f;
    private float openTime = 3f;

    [SerializeField]
    private AnimationCurve curve;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start() {
        animator = GetComponent<Animator>();
        jawBone = animator.GetBoneTransform(HumanBodyBones.Jaw);
        if (jawBone != null) {
            defaultJawRotation = jawBone.localRotation;
        }
    }
    private void LateUpdate() {
        if (isTalking && jawBone != null) {
            jawCloseAngle = maxOpenJaw * curve.Evaluate(Time.time * openTime);
            jawBone.localRotation = defaultJawRotation * Quaternion.Euler(0f, 0f, -jawCloseAngle);
        }
    }
}
