using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using System;
using System.Linq;

public static class ConformLakePolygontoMeshes

    
{


    static Mesh ThisMesh;
    static Vector3[] OldVerts;
    static Vector3[] WorldVerts;
    static Vector3[] NewVerts;

    [MenuItem("GameObject/Conform LakePolygon to Meshes", false, -11)]

    public static void YourMenuItem(MenuCommand menuCommand)
    {
        if (ShouldExecute(menuCommand))
        {
            

            GameObject activego = Selection.activeGameObject;

            int Layerorginal = activego.layer;
            int Layerignore = LayerMask.NameToLayer("500m Cull");
            activego.layer = Layerignore;

            Debug.Log(activego.name + " conformed to course meshes");


            ThisMesh = activego.GetComponent<MeshFilter>().sharedMesh;

            OldVerts = ThisMesh.vertices;
            WorldVerts = ThisMesh.vertices;
            NewVerts = ThisMesh.vertices;

            Vector3 Origtransform = activego.transform.position;
            Vector3 RaiseTransfrom = Origtransform + new Vector3(0, 10, 0);

            activego.transform.position = RaiseTransfrom;

            for (int i = 0; i < OldVerts.Length; i++)

            {
                WorldVerts[i] = activego.transform.TransformPoint(OldVerts[i]);

                float meshheight = ProbeDownToGround(WorldVerts[i]);

                NewVerts[i] = new Vector3(WorldVerts[i].x, WorldVerts[i].y - meshheight, WorldVerts[i].z);
            }

            ThisMesh.vertices = NewVerts;
            activego.layer = Layerorginal;
            activego.transform.position = Origtransform;

        }
    }


    private static float ProbeDownToGround(Vector3 point)
    {
        RaycastHit hitInfo;

        LayerMask hitthis;
        hitthis = LayerMask.GetMask("Default");
        if (Physics.Raycast(point + new Vector3(0f, 50f, 0f), Vector3.down, out hitInfo, 1000.0f, hitthis /*0x14093FF*/))
        {
            return hitInfo.distance - 50f;
        }
        else
        {
            return point.y;
        }

    }


    private static bool ShouldExecute(MenuCommand menuCommand)
    {
        if (menuCommand.context == null) return true;

        if (menuCommand.context == Selection.activeObject) return true;

        return false;
    }

   


 
}