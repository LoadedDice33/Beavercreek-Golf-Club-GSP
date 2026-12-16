using System.IO;
using UnityEditor;
using UnityEngine;

[ImageEffectAllowedInSceneView]
[DisallowMultipleComponent]
[ExecuteInEditMode]

public class GradientFogGameCamera : MonoBehaviour
{

    public Material material;
    public GameObject fogobject;

    private void Awake()
    {
        ResetToClear();
    }


    void OnValidate()
    {

        //Camera.main.depthTextureMode = DepthTextureMode.Depth;

        gameObject.GetComponent<Camera>().depthTextureMode = DepthTextureMode.Depth;
    }

    void Start()
    {
        Reload();
    }

    public void Reload()
    {
        fogobject = GameObject.Find("GradientFog");

        if (fogobject != null)

        {
            material = fogobject.GetComponent<GradientFogGO>().fogmaterial;

        }

        Camera.main.depthTextureMode = DepthTextureMode.Depth;
    }

    public void ResetToClear()
    {
        material = Resources.Load("GradientFog/GradientFogClear", typeof(Material)) as Material;
    }

    void OnRenderImage(RenderTexture src, RenderTexture dest)
    {
        //only call this if we actually have proper params
        //dest will be full as that is screen
        if (src != null && material != null)
        {
            Graphics.Blit(src, dest, material);
        }
    }
}