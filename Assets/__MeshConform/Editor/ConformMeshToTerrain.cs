using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using System;
using System.Reflection;
using System.Linq;
using UnityEditor.Formats.Fbx.Exporter;
using VertPaintRuntimeDLL;
using VertPaintEditorDLL;

public static class ConformMeshToTerrain

    
{



    //static int SelectedObjectsLegnth;

    [MenuItem("GameObject/Conform Mesh To Terrain", false, -9)]


    public static void YourMenuItem(MenuCommand menuCommand)
    {
        if (ShouldExecute(menuCommand))
        {

            GameObject[] activegos = Selection.gameObjects;
            List<GameObject> MeshSizeList;

            MeshSizeList = activegos.OrderByDescending(x => x.GetComponent<MeshConform>().boundx).ToList();

            Debug.Log(activegos.Length + " meshes Conformed to Terrain");


            foreach (GameObject activego in activegos)
            {
                if (activego.GetComponent<MeshConform>().ConformingTarget.gameObject.activeInHierarchy == true)
                {

                    string Origpath = AssetDatabase.GetAssetPath(activego.GetComponent<MeshFilter>().sharedMesh);

                    if (activego.name == MeshSizeList[0].name)
                    {

                        Debug.Log(activego.name + " Outermost Mesh - Conformed with Outer Edges Locked");
                        activego.GetComponent<MeshConform>().ConformMeshToTerrainOuter();
                        //ModelExporter.ExportObject(Origpath, activego.gameObject);
                        ExportBinaryFBX(Origpath, activego.gameObject);
                        activego.GetComponent<MeshConform>().RefreshMesh();
                        if (activego.GetComponent<VertexInstanceStream>() != null)
                        {
                            activego.GetComponent<VertexInstanceStream>().positions = activego.GetComponent<MeshFilter>().sharedMesh.vertices;
                        }

                        
                    }

                    else
                    {
                        Debug.Log(activego.name + " Inner Mesh - All Verts Conformed to Terrain");
                        activego.GetComponent<MeshConform>().ConformMeshToTerrainInner();
                        //ModelExporter.ExportObject(Origpath, activego.gameObject);
                        ExportBinaryFBX(Origpath, activego.gameObject);
                        activego.GetComponent<MeshConform>().RefreshMesh();
                        if (activego.GetComponent<VertexInstanceStream>() != null)
                        {
                            activego.GetComponent<VertexInstanceStream>().positions = activego.GetComponent<MeshFilter>().sharedMesh.vertices;
                        }
                    }

                    activego.GetComponent<VertexInstanceStream>().UpdateMesh();
                    MeshCollider thiscollider = activego.GetComponent<MeshCollider>();
                    thiscollider.sharedMesh = activego.GetComponent<MeshFilter>().sharedMesh;

                    activego.GetComponent<MeshConform>().FindOuterEdges();
                }
                else
                {
                    Debug.Log("No Terrain to Conform to Enabled -  Please Enable Terrain before conforming");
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


    private static void ExportBinaryFBX(string filePath, UnityEngine.Object singleObject)
    {
        // Find relevant internal types in Unity.Formats.Fbx.Editor assembly
        Type[] types = AppDomain.CurrentDomain.GetAssemblies().First(x => x.FullName == "Unity.Formats.Fbx.Editor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null").GetTypes();
        Type optionsInterfaceType = types.First(x => x.Name == "IExportOptions");
        Type optionsType = types.First(x => x.Name == "ExportOptionsSettingsSerializeBase");

        // Instantiate a settings object instance
        MethodInfo optionsProperty = typeof(ModelExporter).GetProperty("DefaultOptions", BindingFlags.Static | BindingFlags.NonPublic).GetGetMethod(true);
        object optionsInstance = optionsProperty.Invoke(null, null);

        // Change the export setting from ASCII to binary
        FieldInfo exportFormatField = optionsType.GetField("exportFormat", BindingFlags.Instance | BindingFlags.NonPublic);
        exportFormatField.SetValue(optionsInstance, 1);

        // Invoke the ExportObject method with the settings param
        MethodInfo exportObjectMethod = typeof(ModelExporter).GetMethod("ExportObject", BindingFlags.Static | BindingFlags.NonPublic, Type.DefaultBinder, new Type[] { typeof(string), typeof(UnityEngine.Object), optionsInterfaceType }, null);
        exportObjectMethod.Invoke(null, new object[] { filePath, singleObject, optionsInstance });
    }




    //public static void ConformStart(MenuCommand menuCommand)

    //{
    //    GameObject[] activegos = Selection.gameObjects;
    //    List<GameObject> MeshSizeList;

    //    MeshSizeList = activegos.OrderByDescending(x => x.GetComponent<MeshConform>().boundx).ToList();

    //    Debug.Log(activegos.Length);


    //    foreach (GameObject activego in activegos)
    //    {

    //        if (activego.name == MeshSizeList[0].name)
    //        {

    //            activego.GetComponent<MeshConform>().ConformMeshToTerrainOuter();
    //            Debug.Log(activego.name + " ConformOuter (EdgesLocked)");
    //        }

    //        else
    //        {
    //            activego.GetComponent<MeshConform>().ConformMeshToTerrainInner();
    //            Debug.Log(activego.name + " ConformInner (All Verts)");
    //        }


    //    }


    //}



}