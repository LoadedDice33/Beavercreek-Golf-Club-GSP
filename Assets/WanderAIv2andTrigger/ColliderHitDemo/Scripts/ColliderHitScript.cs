using System.Collections;
using System.Collections.Generic;
using UnityEngine;



    [RequireComponent(typeof(AudioSource))]
    [RequireComponent(typeof(BallCollisionExt))]
    public class ColliderHitScript : MonoBehaviour
    {

    private BallCollisionExt CollisionDetector;
    [SerializeField]  private Animator MyObjectController;
    [SerializeField] private AudioClip MyImpactAudio;
    private string CollisionString;
    [SerializeField] private GameObject CustomCollisionObject;
    [SerializeField] private bool UseGravityOnCollisionObject;
    [SerializeField] private bool GameBallCollision = true;
        [SerializeField] private bool ActiveOnlyOnFirstBounce;
        private int HitCount = 0;

        

    [SerializeField] private string BoolConditionName = "BallHit";
    


    private void Start()

    {
        CollisionDetector = this.gameObject.GetComponent<BallCollisionExt>();
        HitCount = 0;
        GetComponent<AudioSource>().clip = MyImpactAudio;

        if (CustomCollisionObject != null)

        {

            if (CustomCollisionObject.GetComponent<Rigidbody>() == null)

            {
                Rigidbody CollisionRigidBody = CustomCollisionObject.AddComponent<Rigidbody>() as Rigidbody;

                if (UseGravityOnCollisionObject == false)

                {
                    CollisionRigidBody.useGravity = false;

                }



            }
        }
    }

    private IEnumerator WaitForTransition()
    {
        
        yield return null; // wait 1 frame so Animator updates

        
        var currentclip = MyObjectController.GetCurrentAnimatorClipInfo(0);
        

        
        yield return new WaitForSeconds(currentclip[0].clip.length);
        
        GetComponent<AudioSource>().Stop();

        MyObjectController.SetBool(BoolConditionName, false);
        
    }


    private void Update()
    {
        if (GameBallCollision == true)
        {

            if (ActiveOnlyOnFirstBounce == true)
            {

                if (HitCount > 0)
                {
                    Debug.Log("Active Only on First Bounce");
                }
                else
                {
                    if (CollisionDetector.hit == true)
                    {
                        if (MyObjectController == null)
                        {
                            Debug.Log("Animation Triggering Not available, please set Animation Object Controller");

                        }
                        else
                        {
                            
                            MyObjectController.SetBool(BoolConditionName, true);
                            StartCoroutine(WaitForTransition());
                        }


                       


                    }

                }
                }

               else
                {


                    if (CollisionDetector.hit == true)
                    {
                   


                    if (MyObjectController == null)
                        {
                            Debug.Log("Animation Triggering Not available, please set Animation Object Controller");

                        }
                        else
                        {
                            GetComponent<AudioSource>().Play();
                            MyObjectController.SetBool(BoolConditionName, true);
                            StartCoroutine(WaitForTransition());
                        }

                    CollisionDetector.hit = false;
                    HitCount++;
                }


                }


            }

        }

    private void OnCollisionEnter(Collision collision)

    {

        if (GameBallCollision == false)
        {


            if (CustomCollisionObject != null)
            {
                CollisionString = CustomCollisionObject.transform.name;
            }

            else
            {
                Debug.Log("Game Ball Collision is Disabled but Custom Collision Object Not Set - Please set either Game Ball Collision Enabled or assign a Custom Collsion Object ");
            }






            if (ActiveOnlyOnFirstBounce == true)
            {

                if (HitCount > 0)
                {
                    Debug.Log("Active Only on First Bounce");
                }
                else
                {
                    if (collision.gameObject.name == CollisionString)
                    {
                        if (MyObjectController == null)
                        {
                            Debug.Log("Animation Triggering Not available, please set Animation Object Controller");

                        }
                        else
                        {
                            MyObjectController.SetBool(BoolConditionName, true);
                        }

                        GetComponent<AudioSource>().clip = MyImpactAudio;
                        GetComponent<AudioSource>().Play();


                        HitCount++;
                    }

                }
            }

            else
            {


                if (collision.gameObject.name == CollisionString)
                {
                    if (MyObjectController == null)
                    {
                        Debug.Log("Animation Triggering Not available, please set Animation Object Controller");

                    }
                    else
                    {
                        MyObjectController.SetBool(BoolConditionName, true);
                    }

                    GetComponent<AudioSource>().clip = MyImpactAudio;
                    GetComponent<AudioSource>().Play();


                }
            }


        }
    }



    private void OnCollisionExit(Collision collision)

    {
        if (GameBallCollision == false)
        {

            if (CustomCollisionObject != null)
            {
                CollisionString = CustomCollisionObject.transform.name;
            }

            else
            {
                Debug.Log("Game Ball Collision is Disabled but Custom Collision Object Not Set - Please set either Game Ball Collision Enabled or assign a Custom Collsion Object ");
            }


            if (collision.gameObject.name == CollisionString)
            {
                if (MyObjectController == null)
                {
                    Debug.Log("Animation Triggering Not available, please set Animation Object Controller");

                }
                else
                {
                    MyObjectController.SetBool(BoolConditionName, false);
                }





            }
        }




    }
   }
