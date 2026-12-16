using System.Collections;
using System.Collections.Generic;
using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using UnityEditor.Formats.Fbx.Exporter;
using VertPaintRuntimeDLL;
using VertPaintEditorDLL;

public static class RestoreMesh

    
{
    

    [MenuItem("GameObject/Restore to Original Mesh", false, -7)]

    public static void YourMenuItem(MenuCommand menuCommand)
    {
        if (ShouldExecute(menuCommand))
        {
            GameObject[] activegos = Selection.gameObjects;

            Debug.Log(activegos.Length + " meshes reverted to original");

            foreach (GameObject activego in activegos)
            {
                string Origpath = AssetDatabase.GetAssetPath(activego.GetComponent<MeshFilter>().sharedMesh);



                activego.GetComponent<MeshConform>().RestoreMesh();
                //ModelExporter.ExportObject(Origpath, activego.gameObject);
                ExportBinaryFBX(Origpath, activego.gameObject);
                activego.GetComponent<MeshConform>().RefreshMesh();
                if (activego.GetComponent<VertexInstanceStream>() != null)
                {
                    activego.GetComponent<VertexInstanceStream>().positions = activego.GetComponent<MeshFilter>().sharedMesh.vertices;
                    activego.GetComponent<VertexInstanceStream>().UpdateMesh();
                    MeshCollider thiscollider = activego.GetComponent<MeshCollider>();
                    thiscollider.sharedMesh = activego.GetComponent<MeshFilter>().sharedMesh;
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


}