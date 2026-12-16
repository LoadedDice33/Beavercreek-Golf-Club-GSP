using UnityEngine;
using System;
using System.Linq;
using System.Reflection;
using System.Collections;
using UnityEditor;
using UnityEditor.Formats.Fbx.Exporter;
using UnityEditor.Presets;
using VertPaintRuntimeDLL;

namespace VertPaintEditorDLL
{
    [CustomEditor(typeof(VertexInstanceStream))]
    [CanEditMultipleObjects]
    public class LevelScriptEditor : Editor
    {
        private bool RecalculateNormalstgl =  true;
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            
            
            GUILayout.Space(10);
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Update Paint and Geometry After Mesh Import", GUILayout.Width(300), GUILayout.Height(30))) //Update Mesh Geometry into instance streams
            {

                UpdatePaintandGeometry();
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUILayout.Space(10);
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();

            RecalculateNormalstgl = EditorGUILayout.Toggle("Recalculate Normals when Baking Vertex Painting", RecalculateNormalstgl);

            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUILayout.Space(10);
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();

            if (GUILayout.Button("Bake Vertex Painting to Mesh", GUILayout.Width(300), GUILayout.Height(30))) //Bake Vert Painting into Mesh FBX
            {


               BakePaintToFBX();

            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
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

        public void UpdatePaintandGeometry()
        {

            GameObject[] SelectedObjects = Selection.gameObjects;

            foreach (GameObject myobj in SelectedObjects)
            {
                VertexInstanceStream myvertstream = myobj.GetComponent<VertexInstanceStream>();
                if (myvertstream != null)
                {
                    myvertstream.UpdateMesh();
                    MeshCollider thiscollider = myvertstream.gameObject.GetComponent<MeshCollider>();
                    thiscollider.sharedMesh = myvertstream.gameObject.GetComponent<MeshFilter>().sharedMesh;

                }

            }
        }

            public void BakePaintToFBX()
        {
            GameObject[] SelectedObjects = Selection.gameObjects;

            foreach (GameObject myobj in SelectedObjects)
            {

                VertexInstanceStream myvertstream2 = myobj.GetComponent<VertexInstanceStream>();
                Mesh thismesh = myvertstream2.gameObject.GetComponent<MeshFilter>().sharedMesh;
                GameObject thisgo = myvertstream2.gameObject;
                int ChildObjCount = thisgo.transform.childCount;
                string Origpath = AssetDatabase.GetAssetPath(thismesh);

                if (ChildObjCount != 0)
                {
                    if (EditorUtility.DisplayDialog("UNABLE TO BAKE VERTEX PAINTING", "Unable to Bake Vertex Painting to Mesh for GameObjects that have nested Children" + System.Environment.NewLine + System.Environment.NewLine + "Please Select Unchild Objects to automatically un-nest any Child Objects from the Parent and complete baking" + System.Environment.NewLine + System.Environment.NewLine + "or" + System.Environment.NewLine + System.Environment.NewLine + "Select Cancel to exit and manually alter your Game Object structure", "UnChild Objects", "Cancel") == true)
                    {
                        thisgo.transform.DetachChildren();
                    }
                    else
                    { return; }



                }



                thismesh.vertices = myvertstream2.positions;
                thismesh.colors = myvertstream2.colors;

                if (RecalculateNormalstgl == true)
                {
                    thismesh.RecalculateNormals();
                    thismesh.RecalculateTangents();
                }
                myvertstream2.normals = thismesh.normals;


                //ModelExporter.ExportObject(Origpath, thisgo);
                ExportBinaryFBX(Origpath, thisgo);



#if STIX_GRASS_SHADER
            var NMFilter = thisgo.GetComponent<StixGames.NatureCore.NatureMeshFilter>();

            if (NMFilter != null)

            {
                thisgo.GetComponent<StixGames.NatureCore.NatureMeshFilter>().ResetCache();
            }

            EditorApplication.QueuePlayerLoopUpdate();
#endif

                MeshCollider thiscollider = thisgo.GetComponent<MeshCollider>();
                thiscollider.sharedMesh = thisgo.GetComponent<MeshFilter>().sharedMesh;
            }



        }
    }






}
