using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

public static class AddBiome1MasktoSelected


{
    #if VEGETATION_STUDIO_PRO

    [MenuItem("GameObject/Create Biome Mask From Mesh/Create Biome 1 Mask from Selected", false, 0)]
public static void Init()

{
        GameObject[] activegos = Selection.gameObjects;

        foreach (GameObject activego in activegos)
        {
            if (activego.GetComponent<CreateBiome1MaskFromMesh>() == null)
            {
                activego.AddComponent<CreateBiome1MaskFromMesh>();
            }
        }
         
}

#endif
 
}