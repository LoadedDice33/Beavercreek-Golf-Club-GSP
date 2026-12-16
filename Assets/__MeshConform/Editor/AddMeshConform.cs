using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using System;
using System.Linq;

public static class AddMeshConform

    
{


    static Terrain TerrainEnabled;

    [MenuItem("GameObject/Add Mesh Conform Tool", false, -10)]

    public static void YourMenuItem(MenuCommand menuCommand)
    {
        if (ShouldExecute(menuCommand))
        {
            Terrain[] AllTerrains;

            GameObject[] activegos = Selection.gameObjects;

            Debug.Log("Conform tool added to " + activegos.Length + " meshes");

            AllTerrains = GameObject.FindObjectsOfType<Terrain>();

            foreach (Terrain myterrain in AllTerrains)
            {
                if (myterrain.name.Contains("Terrain"))
                { TerrainEnabled = myterrain; }
            }


            //float meshsize;
            

            foreach (GameObject activego in activegos)
            {
                if (TerrainEnabled == null || TerrainEnabled.gameObject.activeInHierarchy == false)
                {
                    Debug.Log("No Terrain to Conform to Enabled");
                }
                else
                {

                    int vertcount = activego.gameObject.GetComponent<MeshFilter>().sharedMesh.vertexCount;
                    if (vertcount > 30000)
                    {
                        Debug.Log("Mesh Too Large to Conform");
                    }
                    else
                    {
                        if (activego.GetComponent<MeshConform>() == null)
                        {
                            activego.AddComponent<MeshConform>();
                            activego.GetComponent<MeshConform>().SaveOrignalVerts();
                        }

                        else
                        {
                            activego.GetComponent<MeshConform>();
                            activego.GetComponent<MeshConform>().SaveOrignalVerts();
                        }

                    }
                }
            }
        }
    }


    private static bool ShouldExecute(MenuCommand menuCommand)
    {
        if (menuCommand.context == null) return true;

        if (menuCommand.context == Selection.activeObject) return true;

        return false;
    }

   


 
}