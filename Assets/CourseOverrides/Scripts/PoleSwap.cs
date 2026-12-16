using System.Collections;
using System.Collections.Generic;
using UnityEngine;


[ExecuteInEditMode]
public class PoleSwap : MonoBehaviour {

    CourseOverrides overrides;


    void Start ()

    {
        overrides = FindObjectOfType<CourseOverrides>();

        if (overrides != null)

        {
            var polerend = this.GetComponent<Renderer>();

            polerend.sharedMaterial.SetTexture("_MainTex", overrides.FlagPoleTexture);
        }
    }
	
	
}
