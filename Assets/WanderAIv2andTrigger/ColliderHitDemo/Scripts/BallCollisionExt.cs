using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BallCollisionExt : MonoBehaviour {

	public bool hit = false;
    [HideInInspector]
	public float hitSpeed = 0;
    [HideInInspector]
    public float hitTime = 0;
	
	// force variable represents the ball speed in m / s at the time of collision
	public void BallHit(float force)
    {
		hit = true;
		hitSpeed = force;
		hitTime = Time.realtimeSinceStartup;
    }
	
}
