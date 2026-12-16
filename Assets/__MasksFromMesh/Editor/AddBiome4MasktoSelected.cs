using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

public static class AddBiome4MasktoSelected


{
    #if VEGETATION_STUDIO_PRO

    [MenuItem("GameObject/Create Biome Mask From Mesh/Create Biome 4 Mask from Selected", false, 0)]
public static void Init()

{
        GameObject[] activegos = Selection.gameObjects;

        foreach (GameObject activego in activegos)
        {
            if (activego.GetComponent<CreateBiome4MaskFromMesh>() == null)
            {
                activego.AddComponent<CreateBiome4MaskFromMesh>();
            }
        }
         
}

#endif
 
}