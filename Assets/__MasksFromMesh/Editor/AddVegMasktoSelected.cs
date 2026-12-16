using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

public static class AddVegMasktoSelected


{
    #if VEGETATION_STUDIO_PRO

    [MenuItem("GameObject/Create Vegetation Mask From Mesh", false, 0)]
public static void Init()

{

        GameObject[] activegos = Selection.gameObjects;
        foreach (GameObject activego in activegos)
        {
            if (activego.GetComponent<CreateVegMaskFromMesh>() == null)
            {
                activego.AddComponent<CreateVegMaskFromMesh>();
            }
        }


}
#endif
}