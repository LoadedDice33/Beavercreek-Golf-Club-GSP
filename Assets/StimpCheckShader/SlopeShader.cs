using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[ExecuteInEditMode]
public class SlopeShader : MonoBehaviour {


   
    public float MaxAngle = 2.0f ;
     Material HeighColorMaterial;
     Material[] OriginalMaterial;
     Material[] CurrentMaterial;
     Material[] HeighColorMaterials;

     Shader HeightColorShader;

   

    // Use this for initialization
    void Start () {

        

       

        
        HeightColorShader = Shader.Find("ShimonTools/SlopeHeatmap");
        OriginalMaterial = GetComponent<MeshRenderer>().sharedMaterials;
        HeighColorMaterial = new Material(HeightColorShader);

        var mats = new Material[OriginalMaterial.Length];
        for (var j = 0; j < OriginalMaterial.Length; j++)
        {
            mats[j] = HeighColorMaterial;
        }

        HeighColorMaterials = mats;

        this.HeighColorMaterial.SetFloat("_maxAngle", 2.0f);
    }

    public void ReStart()
    {





        
        HeightColorShader = Shader.Find("ShimonTools/SlopeHeatmap");
        OriginalMaterial = GetComponent<MeshRenderer>().sharedMaterials;
        HeighColorMaterial = new Material(HeightColorShader);

        var mats = new Material[OriginalMaterial.Length];
        for (var j = 0; j < OriginalMaterial.Length; j++)
        {
            mats[j] = HeighColorMaterial;
        }

        HeighColorMaterials = mats;

        this.HeighColorMaterial.SetFloat("_maxAngle", 2.0f);
    }

    private void Update()
    {
        //CurrentMaterial = GetComponent<MeshRenderer>().sharedMaterials;

        //if (Input.GetKeyDown(KeyCode.Y)) // > Key but no need to shift with it
        //{
        //    if (CurrentMaterial[0] == OriginalMaterial[0])
        //    {
        //        enablegreenheighcolor();
        //    }
        //    else 
        //    { 
        //        GetComponent<MeshRenderer>().sharedMaterials = OriginalMaterial;

               
        //    }

        //}
            
        
    }

    public void DisableHeightMap()
    {
        CurrentMaterial = GetComponent<MeshRenderer>().sharedMaterials;

        if (CurrentMaterial[0] != OriginalMaterial[0])
        {
            GetComponent<MeshRenderer>().sharedMaterials = OriginalMaterial;
        }
        
    }

    public void enablegreenheighcolor()
    {

        GetComponent<MeshFilter>().sharedMesh.RecalculateNormals();
        GetComponent<MeshFilter>().sharedMesh.RecalculateTangents();
        GetComponent<Renderer>().sharedMaterials = HeighColorMaterials;

        
        HeighColorMaterial.SetFloat("_maxAngle", MaxAngle);

      
    }
	

}
