using System.Collections;
using System.Collections.Generic;
using UnityEngine;


[ExecuteInEditMode]
public class TeePreviewLeft : MonoBehaviour {

    GameObject tee;
    CourseOverrides overrides;
    Vector3 Adjust;
    GameObject defaultmarker;
    

    // Use this for initialization
    void Start()

    {
        
        
        Adjust = this.transform.parent.position;
        overrides = FindObjectOfType<CourseOverrides>();
        if (overrides != null)
        {
           
            tee = Instantiate<GameObject>(overrides.ExampleTee);
            tee.transform.parent = this.transform;
            tee.transform.Translate(Adjust);
            tee.transform.Translate(-2, 0, 0);


        }

       

    }
}
