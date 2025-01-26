using UnityEngine;

public class EndlessRoad : MonoBehaviour
{
    public float speed = 5f;  // Speed at which the road moves
    public Transform pivot;  // The pivot point at the end of the road
    public Transform target;  // The target object that the pivot needs to reach
    public EndlessRoad otherRoad;  // The other road segment in the pair

    private void Update()
    {
        // Move the road toward the target
        transform.Translate(-Vector3.left * speed * Time.deltaTime);

        // Check if the pivot has reached or passed the target's position
        if (pivot.position.x >= target.position.x)
        {
            ResetPosition();
        }
    }

    void ResetPosition()
    {
        float offset = pivot.position.x - transform.position.x; 
        float newX  = otherRoad.pivot.position.x + (offset + 5);
        float oldY  = transform.position.y;
        float oldZ  = transform.position.z;

        transform.position = new Vector3(newX, oldY, oldZ);
    }

}
