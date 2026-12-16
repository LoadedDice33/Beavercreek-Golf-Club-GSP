using System.IO;
using UnityEditor;
using UnityEngine;



[ExecuteInEditMode]
public class GradientFogGO : MonoBehaviour
{

    public Material fogmaterial;
    public Texture2D gradTex;
    public Color fogtint = Color.white;
    public float fogIntensity = 1;
    public float fogStart = 1000;
    public float fogEnd = 2000;
    
   
 

    void OnValidate()
    {
        
        
        fogmaterial.SetColor("_FogTint", fogtint);
        fogmaterial.SetFloat("_FogIntensity", fogIntensity);
        fogmaterial.SetFloat("_FogStart", fogStart);
        fogmaterial.SetFloat("_FogEnd", fogEnd);
        

    }

    
}
