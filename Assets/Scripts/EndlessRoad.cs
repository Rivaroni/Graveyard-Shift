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
        // Calculate the offset to place this road at the end of the other road segment
        float offset = pivot.position.x - transform.position.x;

        // Set the road's position to be at the end of the other road segment
        transform.position = otherRoad.pivot.position + new Vector3(offset + 5, 0, 0);
    }
}
