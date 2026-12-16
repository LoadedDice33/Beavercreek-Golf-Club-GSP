using System.Collections;
using System.Collections.Generic;
using UnityEngine;


[ExecuteInEditMode]
public class FlagSwap : MonoBehaviour {

    CourseOverrides overrides;


    void Start ()

    {
        overrides = FindObjectOfType<CourseOverrides>();

        if (overrides != null)

        {
            var flagrend = this.GetComponent<Renderer>();

            flagrend.sharedMaterial.SetTexture("_MainTex", overrides.FlagTexture);
        }
    }
	
	
}
