using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

public static class AddBiome7MasktoSelected


{
    #if VEGETATION_STUDIO_PRO

    [MenuItem("GameObject/Create Biome Mask From Mesh/Create Biome 7 Mask from Selected", false, 0)]
public static void Init()

{
        GameObject[] activegos = Selection.gameObjects;

        foreach (GameObject activego in activegos)
        {
            if (activego.GetComponent<CreateBiome7MaskFromMesh>() == null)
            {
                activego.AddComponent<CreateBiome7MaskFromMesh>();
            }
        }
         
}

#endif
 
}