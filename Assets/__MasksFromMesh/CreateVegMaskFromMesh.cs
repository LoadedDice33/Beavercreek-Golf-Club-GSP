using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
#if VEGETATION_STUDIO_PRO
using AwesomeTechnologies;
using AwesomeTechnologies.VegetationSystem;
using AwesomeTechnologies.VegetationSystem.Biomes;
#endif

[ExecuteInEditMode]
public class CreateVegMaskFromMesh : MonoBehaviour
{
#if VEGETATION_STUDIO_PRO
    [HideInInspector]
    public float biomMaskResolution = 0.2f;
    [HideInInspector]
    public float vegetationBlendDistance = 1;
    [HideInInspector]
    public VegetationMaskArea biomeMaskArea;
    [HideInInspector]
    public bool refreshMask = false;
#endif
    [HideInInspector]
    public Mesh opcdmesh;
    [HideInInspector]
    public Vector3[] yourVectors;

    // Use this for initialization
    void Start()
    {
        //this.gameObject.layer = 12;
        opcdmesh = this.gameObject.GetComponent<MeshFilter>().sharedMesh;
        Vector3[] vertices = opcdmesh.vertices;
        var boundaryPath = EdgeHelpers.GetEdges(opcdmesh.triangles).FindBoundary().SortEdges();
        yourVectors = new Vector3[boundaryPath.Count];
        for (int i = 0; i < boundaryPath.Count; i++)
        {
            yourVectors[i] = vertices[boundaryPath[i].v1];
            yourVectors[i].y = 0;
        }





#if VEGETATION_STUDIO_PRO
        

        
       
          

        
            

            if (biomeMaskArea == null)
            {
                GameObject maskObject = new GameObject("VegetationMask From Mesh - " + this.gameObject.name);
            //maskObject.transform.SetParent(this.transform);
            maskObject.transform.localPosition = Vector3.zero;

                biomeMaskArea = maskObject.AddComponent<VegetationMaskArea>();
            }

            if (biomeMaskArea == null)
                return;

            RegenerateBiomMask(false);
        

#endif



    }

#if VEGETATION_STUDIO_PRO
    void RegenerateBiomMask(bool checkAuto = true)
    {
        if (checkAuto && !refreshMask)
            return;

        if (biomeMaskArea == null)
            return;

        

        List<Vector3> worldspacePointList = new List<Vector3>();
        for (int i = 0; i < yourVectors.Length; i += (int)(1 / (float)biomMaskResolution))
        {
            Vector3 position = this.transform.TransformPoint(yourVectors[i]);
   // + (this.transform.TransformPoint(yourVectors[i]) - this.transform.position).normalized;// * vegetationBlendDistance;

            worldspacePointList.Add(position);
        }


        biomeMaskArea.ClearNodes();

        int pointdensity = Mathf.RoundToInt(worldspacePointList.Count / 40f);


        for (var i = 0; i <= worldspacePointList.Count - 1; i++)
        {

            if (i % pointdensity == 0)
            {
                biomeMaskArea.AddNodeToEnd(worldspacePointList[i]);
            }

        }

        //these have default values but you can set them if you want a different default setting
        //biomeMaskArea.BlendDistance = vegetationBlendDistance * 0.1f;
        //biomeMaskArea.NoiseScale = 20;
        ///biomeMaskArea.UseNoise = true;
        biomeMaskArea.MaskName = this.gameObject.name + "Vegetation Mask";
        biomeMaskArea.ReductionTolerance = 0.2f;
        biomeMaskArea.AdditionalGrassPerimiter = 0.5f;
        biomeMaskArea.AdditionalGrassPerimiterMax = 0.5f;
        biomeMaskArea.AdditionalTreePerimiter = 0.5f;
        biomeMaskArea.AdditionalTreePerimiterMax = 0.5f;
      
        //These 3 curves holds the blend curves for vegetation and textures. they have default values;
        //biomeMaskArea.BlendCurve;
        //biomeMaskArea.InverseBlendCurve;
        //biomeMaskArea.TextureBlendCurve;


        //biomeMaskArea.BiomeType = BiomeType.Grassland;
        //biomeMaskArea.GroundLayerMask = 1;

        biomeMaskArea.UpdateVegetationMask();

        DestroyImmediate(this);

    }
#endif
}


public static class EdgeHelpers2
{
    public struct Edge
    {
        public int v1;
        public int v2;
        public int triangleIndex;
        public Edge(int aV1, int aV2, int aIndex)
        {
            v1 = aV1;
            v2 = aV2;
            triangleIndex = aIndex;
        }
    }

    public static List<Edge> GetEdges(int[] aIndices)
    {
        List<Edge> result = new List<Edge>();
        for (int i = 0; i < aIndices.Length; i += 3)
        {
            int v1 = aIndices[i];
            int v2 = aIndices[i + 1];
            int v3 = aIndices[i + 2];
            result.Add(new Edge(v1, v2, i));
            result.Add(new Edge(v2, v3, i));
            result.Add(new Edge(v3, v1, i));
        }
        return result;
    }

    public static List<Edge> FindBoundary(this List<Edge> aEdges)
    {
        List<Edge> result = new List<Edge>(aEdges);
        for (int i = result.Count - 1; i > 0; i--)
        {
            for (int n = i - 1; n >= 0; n--)
            {
                if (result[i].v1 == result[n].v2 && result[i].v2 == result[n].v1)
                {
                    // shared edge so remove both
                    result.RemoveAt(i);
                    result.RemoveAt(n);
                    i--;
                    break;
                }
            }
        }
        return result;
    }
    public static List<Edge> SortEdges(this List<Edge> aEdges)
    {
        List<Edge> result = new List<Edge>(aEdges);
        for (int i = 0; i < result.Count - 2; i++)
        {
            Edge E = result[i];
            for (int n = i + 1; n < result.Count; n++)
            {
                Edge a = result[n];
                if (E.v2 == a.v1)
                {
                    // in this case they are already in order so just continoue with the next one
                    if (n == i + 1)
                        break;
                    // if we found a match, swap them with the next one after "i"
                    result[n] = result[i + 1];
                    result[i + 1] = a;
                    break;
                }
            }
        }
        return result;
    }

    
}
