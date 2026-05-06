using Unity.VisualScripting;
using UnityEngine;

public class NPC_MaterialTinter : MonoBehaviour
{
    [SerializeField] 
    GameObject skinMesh;
    [SerializeField]
    Color skinTintColor = Color.white;
    [SerializeField]
    GameObject hairMesh;
    [SerializeField]
    GameObject browMesh;
    [SerializeField]
    Color hairTintColor = Color.white;
    [SerializeField]
    GameObject shirtMesh;
    [SerializeField]
    Color shirtTintColor = Color.white;
    [SerializeField]
    GameObject pantsMesh;
    [SerializeField]        
    Color pantsTintColor = Color.white;
    [SerializeField]
    GameObject shoeMesh;
    [SerializeField]
    Color shoeTintColor = Color.white;
   
    void Awake()
    {
        skinMesh.GetComponent<Renderer>().material.color = skinTintColor;
        hairMesh.GetComponent<Renderer>().material.color = hairTintColor;
        browMesh.GetComponent<Renderer>().material.color = hairTintColor;
        shirtMesh.GetComponent<Renderer>().material.color = shirtTintColor;
        pantsMesh.GetComponent<Renderer>().material.color = pantsTintColor;
        shoeMesh.GetComponent<Renderer>().material.color = shoeTintColor;
    }

    
}
