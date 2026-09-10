using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.VFX;

public class TopDownCharacterController : MonoBehaviour
{
   public float speed; 
   public VisualEffect vfxRenderer;
   
          
   
    private void Update()
     {
                    Vector2 dir = Vector2.zero;
                    if (Keyboard.current.aKey.isPressed)
                    {
                        dir.x = -1;
                    
                    }
                    else if (Keyboard.current.dKey.isPressed)
                    {
                        dir.x = 1;
             
                    }
        
                    if (Keyboard.current.wKey.isPressed)
                    {
                        dir.y = 1;
                
                    }
                    else if (Keyboard.current.sKey.isPressed)
                    {
                        dir.y = -1;
                    }
        
     
        
                    GetComponent<Rigidbody2D>().linearVelocity = speed * dir;
        
                    /*Vector3 colliderPos =
                        vfxRenderer.transform.InverseTransformPoint(transform.position);
     
                    vfxRenderer.SetVector3("ColliderPos", colliderPos);*/
     
     }      
}
