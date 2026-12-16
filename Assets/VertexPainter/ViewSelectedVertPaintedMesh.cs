using UnityEngine;

public class ViewSelectedVertPaintedMesh : MonoBehaviour
{

    private MeshFilter mymeshfilter;
    private Mesh mymesh;
    private Vector3 mymeshvector3;
    private Vector3 raisedmesh;
    private Vector3 myscale;
    private Vector3 outlinescale;
    private Quaternion myrotation;
    [HideInInspector]
    public float AlphaVal = 0.25f;


    void OnDrawGizmosSelected()

    {
        mymeshfilter = this.GetComponent<MeshFilter>();
        mymesh = mymeshfilter.sharedMesh;
        mymeshvector3 = this.transform.position;
        raisedmesh.x = mymeshvector3.x;
        raisedmesh.y = mymeshvector3.y + 0.05f;
        raisedmesh.z = mymeshvector3.z;
        myrotation = Quaternion.Euler(0, 0, 0);
        myscale = this.transform.lossyScale;
        outlinescale.x = myscale.x + 0.1f;
        outlinescale.y = myscale.y + 0.1f;
        outlinescale.z = myscale.z + 0.1f;


        Gizmos.color = new Color(0.5f, 0.5f, 0.5f, AlphaVal);
     
        //Gizmos.DrawMesh(mymesh, raisedmesh, myrotation);
       Gizmos.DrawWireMesh(mymesh, raisedmesh, myrotation);
        Gizmos.DrawIcon(mymesh.bounds.center, "VertPaintedGizmo",true);



    }
}