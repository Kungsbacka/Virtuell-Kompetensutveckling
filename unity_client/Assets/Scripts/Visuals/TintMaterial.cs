using UnityEngine;

public class TintMaterial : MonoBehaviour
{
    [SerializeField]
    Color tintColor = Color.white;

    void Awake()
    {
        var renderer = GetComponent<Renderer>();
        foreach (var mat in renderer.materials){
            mat.color = tintColor;   
        }            
    }
}
