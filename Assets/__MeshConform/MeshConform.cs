using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;



[ExecuteInEditMode]

public class MeshConform : MonoBehaviour {
    [HideInInspector]
    public string Origpath;
    public Terrain ConformingTarget;
    public Mesh deformingMesh;
    public MeshCollider deformingCollider;
    [HideInInspector]
    public Terrain[] AllTerrains;
    [HideInInspector]
    public Vector3[] masterVertices;
    [HideInInspector]
    public Vector3[] currentVertices;
    [HideInInspector]
    public Vector3[] previousVertices;
    [HideInInspector]
    public List<Vector3> LockedVertsList;
    [HideInInspector]
    public List<Vector3> AllVertsList;
    [HideInInspector]
    public List<Vector3> DeformingVertsList;
    [HideInInspector]
    public List<Vector3> outerverts;
    [HideInInspector]
    public Vector3[] deformingverticesnoedges;
    [HideInInspector]
    public Vector3[] deformingverticesallverts;
    [HideInInspector]
    public Vector3[] EdgeVertices;
    [HideInInspector]
    public Vector3[] terrainyvalues;
    [HideInInspector]
    public float boundx;


    [HideInInspector]
    public int deformingLengthnoedges;
    [HideInInspector]
    public int deformingLengthallverts;
    [HideInInspector]
    public int OrigLength;
   
   
   int mylayerMask = 1 << 9;

    void Start()
    {
        AllTerrains = FindObjectsOfType<Terrain>();

        foreach (Terrain myterrain in AllTerrains)
        {
            if (myterrain.name.Contains("Terrain"))
            { ConformingTarget = myterrain; }
        }


        ConformingTarget.gameObject.layer = 9;

        
        deformingMesh = this.GetComponent<MeshFilter>().sharedMesh;
      
        deformingCollider = this.GetComponent<MeshCollider>();
        


        var boundaryPath = EdgeHelpers.GetEdges(deformingMesh.triangles).FindBoundary();
        EdgeVertices = new Vector3[boundaryPath.Count];
        for (int i = 0; i < boundaryPath.Count; i++)
        {
            EdgeVertices[i] = deformingMesh.vertices[boundaryPath[i].v1];

        }


        

        LockedVertsList = EdgeVertices.ToList();
        AllVertsList = deformingMesh.vertices.ToList();
        DeformingVertsList = AllVertsList.Except(LockedVertsList).ToList();

        deformingverticesnoedges = DeformingVertsList.ToArray();
        deformingverticesallverts = AllVertsList.ToArray();
 

        deformingLengthnoedges = deformingverticesnoedges.Length;
        deformingLengthallverts = deformingverticesallverts.Length;
        OrigLength = deformingMesh.vertices.Length;

        currentVertices = deformingMesh.vertices;
        previousVertices = deformingMesh.vertices;

        boundx = deformingMesh.bounds.size.x;


        //if (deformingMesh.vertices != masterVertices)
        //{

        //    if (terrainyvalues != null)

        //    {
        //        deformingMesh.vertices = terrainyvalues;
        //        deformingMesh.RecalculateNormals();
        //        deformingMesh.RecalculateTangents();
        //        deformingCollider.enabled = false;
        //        deformingCollider.enabled = true;
        //    }
        //    else
        //    {
        //        masterVertices = deformingMesh.vertices;
        //    }
        //}
        




        FindOuterEdges();






    }

    public void SaveOrignalVerts()
    {
        
        masterVertices = this.GetComponent<MeshFilter>().sharedMesh.vertices;
    }

    public void FindOuterEdges()
    {
        // Get mesh edges and vertices, etc
			
			Transform tf = this.gameObject.transform;
			
			//int c = 0;
			
			// Find boundary edges of mesh and sort so they're one right after the other
			var boundary = EdgeHelpers.GetEdges(deformingMesh.triangles).FindBoundary().SortEdges();
			
			// Boundaries returned above are just a list of edges of *all* boundary edges, not just the outer.
			// getloops will return a list of loops (a list of list of edges)
			List<List<EdgeHelpers.Edge>> loops = getloops(boundary);

			// Find which loop is outer loop
			List<EdgeHelpers.Edge> outerloop = findouter(loops, tf, currentVertices);
        outerverts = new List<Vector3>();
        foreach (EdgeHelpers.Edge e in outerloop)
        {
            outerverts.Add(currentVertices[e.v1]);
        }

    //    foreach (EdgeHelpers.Edge e in outerloop) {
				//Debug.Log(e.v1+", "+e.v2);
				//Debug.Log(currentVertices[e.v1]+", "+currentVertices[e.v2]);

           
    //    }

    }

    private List<EdgeHelpers.Edge> findouter(List<List<EdgeHelpers.Edge>> loops, Transform tf, Vector3[] vertexarray)
    {
        float largestarea = 0;
        int largestindex = 0;
        int c = 0;

        // For each loop, calculate the bounding box
        foreach (List<EdgeHelpers.Edge> loop in loops)
        {
            float xmin = 0, xmax = 0;
            float zmin = 0, zmax = 0;
            foreach (EdgeHelpers.Edge e in loop)
            {
                Vector3 P1 = tf.TransformPoint(vertexarray[e.v1]);
                //Vector3 P2 = tf.TransformPoint(vertexarray[e.v2]);
                if (P1.x > xmax)
                {
                    xmax = P1.x;
                }
                else if (P1.x < xmin)
                {
                    xmin = P1.x;
                }
                if (P1.z > zmax)
                {
                    zmax = P1.z;
                }
                else if (P1.z < zmin)
                {
                    zmin = P1.x;
                }
            }
            float area = ((xmax - xmin) * (zmax - zmin));

            // Largest area bounding box *should* be the outermost loop
            if (area > largestarea)
            {
                largestarea = area;
                largestindex = c;
            }
            c++;
        }
        return loops[largestindex];
    }

    // Return edge that contains vertex number 'index' from a list of edges 'edges', as long as it's not edge 'notedge'
    private EdgeHelpers.Edge edgecontains(int index, List<EdgeHelpers.Edge> edges, EdgeHelpers.Edge notedge)
    {
        foreach (EdgeHelpers.Edge e in edges)
        {
            if (e.v1 == index || e.v2 == index)
            {
                if (!sameedges(e, notedge))
                {
                    return e;
                }
            }
        }
        return new EdgeHelpers.Edge(0, 0, 0);
    }

    // Given edge 'edge' and one of its verts 'firstvert', return the other vert of 'edge'
    private int othervert(EdgeHelpers.Edge edge, int firstvert)
    {
        if (edge.v1 == firstvert)
        {
            return edge.v2;
        }
        else
        {
            return edge.v1;
        }
    }

    private bool sameedges(EdgeHelpers.Edge firstedge, EdgeHelpers.Edge secondedge)
    {
        if (((firstedge.v1 == secondedge.v1) || (firstedge.v1 == secondedge.v2)) && ((firstedge.v2 == secondedge.v1) || (firstedge.v2 == secondedge.v2)))
        {
            return true;
        }
        return false;
    }

    private List<List<EdgeHelpers.Edge>> getloops(List<EdgeHelpers.Edge> availedges)
    {
        List<int> availverts = new List<int>();
        List<List<EdgeHelpers.Edge>> loops = new List<List<EdgeHelpers.Edge>>();        // List of list of edges

        // Get available verts in all boundary edges
        foreach (EdgeHelpers.Edge e in availedges)
        {
            // Should only need to add first vert, 'cause second vert will be the first vert of another edge
            availverts.Add(e.v1);
        }
        int loopc = 0;
        while (availedges.Count != 0)
        {
            loopc++;
            List<int> loopverts = new List<int>();
            List<EdgeHelpers.Edge> loopedges = new List<EdgeHelpers.Edge>();
            EdgeHelpers.Edge firstedge = availedges[0];
            EdgeHelpers.Edge nextedge;
            int tempvert = firstedge.v1;
            loopverts.Add(tempvert);
            availverts.Remove(tempvert);
            nextedge = edgecontains(tempvert, availedges, firstedge);
            int nextvert;
            int innerloopc = 0;
            while (!sameedges(nextedge, firstedge))
            {
                innerloopc++;
                nextvert = othervert(nextedge, tempvert);
                loopverts.Add(nextvert);
                loopedges.Add(nextedge);

                availverts.Remove(nextvert);
                availedges.Remove(nextedge);
                nextedge = edgecontains(nextvert, availedges, nextedge);
                tempvert = nextvert;
            }
            availedges.Remove(nextedge);
            loopedges.Add(nextedge);

            // At this point we have 'loopverts' which contain this loops verts (index of), and loopedges
            loops.Add(loopedges);
        }
        //Debug.Log("Total Loops: " + loops.Count.ToString());
        return loops;
    }



public void ConformMeshToTerrainOuter()
    {
        if (ConformingTarget.gameObject.activeInHierarchy == true)
        {
            terrainyvalues = new Vector3[OrigLength];

            RaycastHit hitInfo;
            Vector3 Raypos;
            Vector3 TestPos;



            for (int i = 0; i < OrigLength; i++)
            {
                TestPos = new Vector3(currentVertices[i].x, currentVertices[i].y, currentVertices[i].z);
                Raypos = new Vector3(currentVertices[i].x, currentVertices[i].y + 10, currentVertices[i].z);



                if (outerverts.Contains(TestPos))
                {

                    terrainyvalues[i].x = currentVertices[i].x;
                    terrainyvalues[i].y = currentVertices[i].y;
                    terrainyvalues[i].z = currentVertices[i].z;
                }
                else
                {

                    Physics.Raycast(Raypos, Vector3.down, out hitInfo, Mathf.Infinity, mylayerMask);
                    terrainyvalues[i].x = hitInfo.point.x;
                    terrainyvalues[i].y = hitInfo.point.y;
                    terrainyvalues[i].z = hitInfo.point.z;
                }
            }




            deformingMesh.vertices = terrainyvalues;
            deformingMesh.RecalculateNormals();
            deformingMesh.RecalculateTangents();
            deformingCollider.enabled = false;
            deformingCollider.enabled = true;

            //FBXExporter.ExportGameObjToFBX(this.gameObject, Origpath, false, false);
            //ModelExporter.ExportObject(Origpath, this.gameObject);

            //deformingMesh = this.GetComponent<MeshFilter>().sharedMesh;
            //deformingCollider.sharedMesh = deformingMesh;

        }
        else
        {
            Debug.Log("No Terrain to Conform to Enabled");
        }



    }

    public void ConformMeshToTerrainInner()
    {
        if (ConformingTarget.gameObject.activeInHierarchy == true)
        {
            terrainyvalues = new Vector3[OrigLength];

        RaycastHit hitInfo;
        Vector3 Raypos;
        



        for (int i = 0; i < OrigLength; i++)
        {
            
            Raypos = new Vector3(currentVertices[i].x, currentVertices[i].y + 10, currentVertices[i].z);

            

                Physics.Raycast(Raypos, Vector3.down, out hitInfo, Mathf.Infinity, mylayerMask);
                terrainyvalues[i].x = hitInfo.point.x;
                terrainyvalues[i].y = hitInfo.point.y;
                terrainyvalues[i].z = hitInfo.point.z;
            
        }

        


        deformingMesh.vertices = terrainyvalues;
        deformingMesh.RecalculateNormals();
        deformingMesh.RecalculateTangents();
        deformingCollider.enabled = false;
        deformingCollider.enabled = true;


            //FBXExporter.ExportGameObjToFBX(this.gameObject, Origpath, false, false);
            //ModelExporter.ExportObject(Origpath, this.gameObject);
            //deformingMesh = this.GetComponent<MeshFilter>().sharedMesh;
            //deformingCollider.sharedMesh = deformingMesh;

        }
        else
        {
            Debug.Log("No Terrain to Conform to Enabled");
        }
    }

    public void RevertMesh()
    {


        if (deformingMesh.vertices == previousVertices)
        {
            Debug.Log("No Undo Available - Revert to Original Only");
        }
        else
        {
            deformingMesh.vertices = previousVertices;
            deformingMesh.RecalculateNormals();
            deformingMesh.RecalculateTangents();
            deformingCollider.enabled = false;
            deformingCollider.enabled = true;
        }
        //FBXExporter.ExportGameObjToFBX(this.gameObject, Origpath, false, false);

        //ModelExporter.ExportObject(Origpath, this.gameObject);
        //deformingMesh = this.GetComponent<MeshFilter>().sharedMesh;
        //deformingCollider.sharedMesh = deformingMesh;



    }

    public void RestoreMesh()
    {



        deformingMesh.vertices = masterVertices;
        deformingMesh.RecalculateNormals();
        deformingMesh.RecalculateTangents();
        deformingCollider.enabled = false;
        deformingCollider.enabled = true;

        //FBXExporter.ExportGameObjToFBX(this.gameObject, Origpath, false, false);
        //ModelExporter.ExportObject(Origpath, this.gameObject);
        //deformingMesh = this.GetComponent<MeshFilter>().sharedMesh;
        //deformingCollider.sharedMesh = deformingMesh;

    }

    public void RefreshMesh()
    {
        deformingMesh = this.GetComponent<MeshFilter>().sharedMesh;
        deformingCollider.sharedMesh = deformingMesh;
        previousVertices = currentVertices;
        currentVertices = deformingMesh.vertices;

    }

}
