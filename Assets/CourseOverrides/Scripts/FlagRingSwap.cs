using System.Collections;
using System.Collections.Generic;
using UnityEngine;


[ExecuteInEditMode]
public class FlagRingSwap : MonoBehaviour {

    CourseOverrides overrides;


    void Start ()

    {
        overrides = FindObjectOfType<CourseOverrides>();

        if (overrides != null)

        {
            var ringrend = this.GetComponent<Renderer>();

            ringrend.sharedMaterial.SetColor("_Color", overrides.FlagPoleRingColor);
        }
    }
	
	
}
